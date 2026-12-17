using System.Text.Json.Serialization;

namespace Oggio.Domain;

/// <summary>One event a household said "Not interested" to (L2-311, L2-313).</summary>
public sealed record HiddenEvent(string Id, string Title, string Reason, string Detail, DateTimeOffset At);

/// <summary>
/// A household's personalisation (L2-305 to L2-315). It decides which events can be suggested and how
/// they rank. It never touches the featured pick on the home page, which is the same for everyone (L2-310).
/// The travel limit is the household's own "travel" answer, so it is not repeated here (L2-307).
/// </summary>
public sealed record Personalisation
{
    public const int HiddenLimit = 200, MutedLimit = 50;

    public static readonly string[] Activities =
        ["films", "nature", "animals", "arts", "books", "museums", "music", "theatre", "sport", "swimming", "festivals"];

    public static readonly string[] Levels = ["love", "like", "neutral", "never"];
    public static readonly string[] Times = ["morning", "afternoon", "evening"];
    public static readonly int?[] Prices = [0, 5, 10, 20, null];
    public static readonly string[] Reasons = ["once", "activity", "far", "price", "age", "organiser"];

    // L2-306: each catalogue interest belongs to one activity.
    public static readonly IReadOnlyDictionary<string, string> FromInterest = new Dictionary<string, string>
    {
        ["Films"] = "films", ["Nature walks"] = "nature", ["Animals"] = "animals",
        ["Painting"] = "arts", ["Lego"] = "arts", ["Cooking"] = "arts", ["Books"] = "books",
        ["Dinosaurs"] = "museums", ["Science"] = "museums", ["Live music"] = "music", ["Dancing"] = "music",
        ["Theatre"] = "theatre", ["Football"] = "sport", ["Cycling"] = "sport", ["Swimming"] = "swimming",
        ["Markets"] = "festivals",
    };

    public static string Label(string activity) => activity switch
    {
        "arts" => "Arts & crafts", "books" => "Books & stories", "music" => "Music & dance",
        _ => char.ToUpperInvariant(activity[0]) + activity[1..]
    };

    private static readonly HashSet<string> Indoor = ["films", "arts", "books", "museums", "theatre"];

    /// <summary>"mix": levels guide the ranking. "only": nothing but the chosen activities.</summary>
    public string Mode { get; init; } = "mix";
    public Dictionary<string, string> Level { get; init; } = [];
    public string[] Only { get; init; } = [];
    /// <summary>Dollars per child. Null means any price.</summary>
    public int? PriceMax { get; init; }
    public string[] TimesOfDay { get; init; } = [.. Times];
    public string Setting { get; init; } = "any";
    public string Discovery { get; init; } = "balanced";
    public string[] MutedOrganisers { get; init; } = [];
    public HiddenEvent[] Hidden { get; init; } = [];

    public static readonly Personalisation Default = new();

    public string LevelOf(string activity) => Level.GetValueOrDefault(activity) ?? "neutral";

    public static string[] ActivitiesOf(Listing item) =>
        [.. item.Interests.Select(i => FromInterest.GetValueOrDefault(i)).OfType<string>().Distinct()];

    public static string OrganiserOf(Listing item) => string.IsNullOrWhiteSpace(item.Provider) ? item.Venue : item.Provider;

    public static bool IsIndoor(Listing item) => item.Facility is { ConfirmedIndoor: true } ||
        item.Facility is null && ActivitiesOf(item) is { Length: > 0 } kinds && kinds.All(Indoor.Contains);

    public static string TimeOfDay(int hour) => hour < 12 ? "morning" : hour < 17 ? "afternoon" : "evening";

    /// <summary>Whether an activity may be suggested at all (L2-306).</summary>
    public bool Wants(string activity) => Mode == "only" ? Only.Contains(activity) : LevelOf(activity) != "never";

    /// <summary>L2-309: whether an event may be suggested. <paramref name="hour"/> is its local start hour.</summary>
    public bool Allows(Listing item, int hour, string id) => Exclusion(item, hour, id) == null;

    // The private preview counts the first matching reason once per occurrence.
    public string? Exclusion(Listing item, int hour, string id)
    {
        if (Hidden.Any(h => string.Equals(h.Id, id, StringComparison.OrdinalIgnoreCase))) return "Hidden";
        var kinds = ActivitiesOf(item);
        if (Mode == "only" && !kinds.Any(Only.Contains)) return "Outside your chosen activities";
        if (Mode == "mix" && kinds.Length > 0 && kinds.All(k => LevelOf(k) == "never"))
            return Label(kinds[0]) + " set to Never";
        if (MutedOrganisers.Contains(OrganiserOf(item))) return "Muted organiser";
        if (PriceMax is { } max && item.Price is { } price && price > max) return "Over your price";
        if (!TimesOfDay.Contains(TimeOfDay(hour))) return "Outside your times";
        return Setting switch
        {
            "indoor" when !IsIndoor(item) => "Outdoors",
            "outdoor" when IsIndoor(item) => "Indoors",
            _ => null
        };
    }

    public string? FilmExclusion(int id) => HidesFilm(id) ? "Hidden"
        : !WantsFilms ? Mode == "only" ? "Outside your chosen activities" : "Films set to Never"
        : Setting == "outdoor" ? "Indoors" : null;

    /// <summary>L2-306, L2-308: points added to an event's score.</summary>
    public double Boost(Listing item)
    {
        var kinds = ActivitiesOf(item);
        if (Mode == "only" || kinds.Length == 0) return 0;
        if (kinds.Any(k => LevelOf(k) == "love")) return 22;
        if (kinds.Any(k => LevelOf(k) == "like")) return 10;
        return Discovery switch { "adventurous" => 8, "familiar" => -12, _ => 0 };
    }

    /// <summary>L2-311: the household's next personalisation after "Not interested".</summary>
    public (Personalisation Next, int? Travel) NotInterested(string id, Listing item, int minutes, int travel,
        string reason, DateTimeOffset now)
    {
        var kinds = ActivitiesOf(item);
        var organiser = OrganiserOf(item);
        id = id.ToLowerInvariant();
        var entry = new HiddenEvent(id, item.Title, reason, Detail(item, minutes, reason), now);
        var next = this with { Hidden = [entry, .. Hidden.Where(h => h.Id != id).Take(HiddenLimit - 1)] };
        int? newTravel = null;
        switch (reason)
        {
            case "activity" when kinds.Length > 0:
                next = next.Without(kinds);
                break;
            case "far":
                newTravel = Math.Min(travel, Math.Max(5, minutes - 5));
                break;
            case "price" when item.Price is > 0 and var price:
                next = next with { PriceMax = LowerPrice(price) };
                break;
            case "organiser":
                next = next with { MutedOrganisers = [.. MutedOrganisers.Append(organiser).Distinct().TakeLast(MutedLimit)] };
                break;
        }
        return (next, newTravel);
    }

    /// <summary>Never for these activities in the mix, or out of the chosen activities under "Only".</summary>
    private Personalisation Without(string[] kinds) => Mode == "only"
        ? this with { Only = [.. Only.Where(a => !kinds.Contains(a))] }
        : this with { Level = new(Level.Concat(kinds.Select(k => KeyValuePair.Create(k, "never")))
            .GroupBy(x => x.Key).Select(g => g.Last())) };

    /// <summary>A film's key in the hidden list. Films are not listings, so they have their own (L2-311).</summary>
    public static string FilmKey(int id) => "film-" + id.ToString(System.Globalization.CultureInfo.InvariantCulture);

    public static int? FilmIdOf(string key) =>
        key.StartsWith("film-", StringComparison.OrdinalIgnoreCase) && int.TryParse(key.AsSpan(5),
            System.Globalization.NumberStyles.AllowLeadingSign, System.Globalization.CultureInfo.InvariantCulture, out var id) ? id : null;

    public bool HidesFilm(int id) => Hidden.Any(h => string.Equals(h.Id, FilmKey(id), StringComparison.OrdinalIgnoreCase));

    /// <summary>L2-311: a film can be hidden alone, or with every film.</summary>
    public ReasonChoice[] ReasonsForFilm() =>
    [
        new("once", "Just not this one", "Hides this only"),
        new("activity", "Not into films", Mode == "only" ? "Takes films out of your activities" : "Stops suggesting films"),
    ];

    /// <summary>L2-311: hide one film, and with "activity" every film.</summary>
    public Personalisation NotInterestedInFilm(int id, string title, string reason, DateTimeOffset now)
    {
        var key = FilmKey(id);
        var entry = new HiddenEvent(key, title, reason, reason == "activity" ? "Not into films" : "Just not this one", now);
        var next = this with { Hidden = [entry, .. Hidden.Where(h => h.Id != key).Take(HiddenLimit - 1)] };
        return reason == "activity" ? next.Without(["films"]) : next;
    }

    private int LowerPrice(decimal price) =>
        (int)Math.Clamp(decimal.Floor(price - 1), 0, PriceMax ?? int.MaxValue);

    public sealed record ReasonChoice(string Id, string Label, string Effect);

    /// <summary>L2-311: the reasons the sheet offers for one event, in order.</summary>
    public ReasonChoice[] ReasonsFor(Listing item, int minutes)
    {
        var kinds = ActivitiesOf(item).Select(k => Label(k).ToLowerInvariant()).ToArray();
        var activity = string.Join(" or ", kinds);
        var organiser = OrganiserOf(item);
        var list = new List<ReasonChoice> { new("once", "Just not this one", "Hides this only") };
        if (kinds.Length > 0)
            list.Add(new("activity", "Not into " + activity,
                Mode == "only" ? $"Takes {activity} out of your activities" : $"Stops suggesting {activity}"));
        if (minutes > 5)
            list.Add(new("far", $"Too far ({minutes} min)", $"Keeps trips to {Math.Max(5, minutes - 5)} min or less"));
        if (item.Price is > 0 and var price)
        {
            var below = LowerPrice(price);
            list.Add(new("price", Detail(item, minutes, "price"),
                below == 0 ? "Free events only" : $"Keeps suggestions at ${below} or less"));
        }
        list.Add(new("age", $"Not right for our ages ({Ages(item)})", "Hides this and learns from it"));
        list.Add(new("organiser", "Not " + organiser, $"Mutes everything from {organiser}"));
        return [.. list];
    }

    private static string Ages(Listing item) => item.MaxAge >= 99 ? $"{item.MinAge}+" : $"{item.MinAge}–{item.MaxAge}";

    public static string Detail(Listing item, int minutes, string reason) => reason switch
    {
        "activity" => "Not into " + string.Join(" or ", ActivitiesOf(item).Select(a => Label(a).ToLowerInvariant())),
        "far" => $"Too far ({minutes} min)",
        "price" => FormattableString.Invariant($"Too expensive (${item.Price:0.##})"),
        "age" => "Not the right ages",
        "organiser" => "Not " + OrganiserOf(item),
        _ => "Just not this one"
    };

    /// <summary>L2-305: the reason a stored choice is invalid, or null when it is valid.</summary>
    public string? Problem(int? savedPrice = null)
    {
        if (Mode is not ("mix" or "only")) return "Choose a mix or only some activities.";
        if (Level.Any(x => !Activities.Contains(x.Key) || !Levels.Contains(x.Value))) return "Choose an option.";
        if (Only.Any(a => !Activities.Contains(a)) || Only.Distinct().Count() != Only.Length) return "Choose an option.";
        if (!Prices.Contains(PriceMax) && PriceMax != savedPrice) return "Choose a price.";
        if (TimesOfDay.Any(t => !Times.Contains(t)) || TimesOfDay.Distinct().Count() != TimesOfDay.Length)
            return "Choose a time of day.";
        if (Setting is not ("any" or "indoor" or "outdoor")) return "Choose indoors, outdoors or either.";
        if (Discovery is not ("familiar" or "balanced" or "adventurous")) return "Choose how adventurous.";
        if (MutedOrganisers.Length > MutedLimit || Hidden.Length > HiddenLimit) return "Too many hidden items.";
        return null;
    }

    [JsonIgnore]
    public bool WantsFilms => Wants("films");

    [JsonIgnore]
    public bool AsksForFilms => Mode == "only" ? Only.Contains("films") : LevelOf("films") is "love" or "like";
}
