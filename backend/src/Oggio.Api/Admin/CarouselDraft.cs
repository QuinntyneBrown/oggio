using System.Text.Json;
using System.Text.Json.Serialization;
using Oggio.Domain;

namespace Oggio.Api;

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record CarouselDraft(string Kind, string Size, string Title, string Note,
    DateOnly? ShowFrom, DateOnly? ShowUntil, string? Rule, string? Signal, string[] EventIds, int Version, string? TopUp = null)
{
    public const string ChooseCollections = "Choose 1 to 5 published or scheduled collections.";
    public const string ChooseTags = "Choose 1 to 10 tags.";
    public const string TagsInUse = "Choose tags that are in use.";
    public const string ChooseShows = "Choose at least one of events, films and restaurants.";
    public const string EnterQuery = "Enter a query.";
    public const int MostTags = 10;
    public static readonly string[] Kinds = ["events", "films", "restaurants"];

    // Only a carousel from collections has these three. They are left out of the others, as they were before it existed (L2-331).
    /// <summary>The chosen collections, in order.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public Guid[]? Collections { get; init; }
    /// <summary><c>mix</c> takes one event from each in turn, and <c>sequence</c> all of the first, then the next.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Combine { get; init; }
    /// <summary>The most events to show, or for tags and a query the most items of every kind together.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public int? Limit { get; init; }

    // Only a carousel from tags (L2-412) or from a query (L2-413) has these.
    /// <summary>The chosen tags, in the order chosen.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string[]? Tags { get; init; }
    /// <summary><c>any</c> takes what carries one of the tags, and <c>all</c> what carries every one.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Match { get; init; }
    /// <summary>The query, in the event picker's language.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Query { get; init; }
    /// <summary>Which of events, films and restaurants it shows.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string[]? Shows { get; init; }

    /// <summary>Whether this kind can hold films and restaurants (L2-414).</summary>
    [JsonIgnore]
    public bool Sourced => Kind is "tags" or "query";

    /// <summary>The query this carousel runs: its own, or one made from its tags.</summary>
    internal string SourceRule() => Kind == "query" ? Query ?? "" :
        string.Join(Match == "all" ? " AND " : " OR ", (Tags ?? []).Select(tag => "tag = " + JsonSerializer.Serialize(tag)));

    internal CarouselDraft Normalized() =>
        this with
        {
            Title = Title?.Trim() ?? "", Note = Note ?? "", EventIds = EventIds ?? [],
            // Hand-picked rows ask for approval unless the admin says otherwise (L2-148).
            TopUp = Kind == "editorial" ? TopUp ?? "approve" : TopUp,
            Collections = Kind == "collections" ? Collections ?? [] : Collections,
            Combine = Kind == "collections" ? Combine ?? "mix" : Combine,
            Limit = Kind is "collections" or "tags" or "query" ? Limit ?? 20 : Limit,
            Tags = Kind == "tags" ? (Tags ?? []).Select(TagRules.Clean).ToArray() : Tags,
            Match = Kind == "tags" ? Match ?? "any" : Match,
            Query = Kind == "query" ? Query?.Trim() ?? "" : Query,
            Shows = Kind == "tags" ? Shows ?? Kinds : Kind == "query" ? Shows ?? ["events"] : Shows
        };

    internal void Validate()
    {
        if (Title.Length is < 1 or > 40) throw new ArgumentException("Enter a title of 1 to 40 characters.");
        if (Note.Length > 80) throw new ArgumentException("Use up to 80 characters for the note.");
        if (ShowUntil < ShowFrom) throw new ArgumentException("Show until must be on or after Show from.");
        if (Size is not ("standard" or "wide")) throw new ArgumentException("Choose a size.");
        if (Kind != "editorial" && EventIds.Length > 0 ||
            Kind != "automatic" && Rule != null || Kind != "personal" && Signal != null ||
            Kind != "collections" && (Collections != null || Combine != null) ||
            Kind is not ("collections" or "tags" or "query") && Limit != null ||
            Kind != "tags" && (Tags != null || Match != null) || Kind != "query" && Query != null || !Sourced && Shows != null)
            throw new ArgumentException("Use only the fields for the chosen kind.");
        if (Kind == "editorial" ? TopUp is not ("off" or "approve" or "automatic") : TopUp != null)
            throw new ArgumentException("Choose how to top up this carousel.");

        switch (Kind)
        {
            case "editorial":
                if (EventIds.Length > 30) throw new ArgumentException("A carousel holds up to 30 events.");
                if (EventIds.Distinct().Count() != EventIds.Length)
                    throw new ArgumentException("Choose each event only once.");
                break;
            case "automatic":
                if (Rule is not ("thisMorning" or "thisAfternoon" or "thisEvening" or "free" or "closeToHome"
                    or "newOnOggio" or "familyFavourites" or "thisWeekend"))
                    throw new ArgumentException("Choose a rule.");
                break;
            case "personal":
                break;
            case "collections":
                if (Collections!.Length is < 1 or > 5 || Collections.Distinct().Count() != Collections.Length)
                    throw new ArgumentException(ChooseCollections);
                if (Combine is not ("mix" or "sequence")) throw new ArgumentException("Choose how to combine the collections.");
                if (Limit is < 6 or > 30) throw new ArgumentException("Show from 6 to 30 events.");
                break;
            case "tags":
                if (Tags!.Length is < 1 or > MostTags || Tags.Any(tag => TagRules.Problem(tag) != null) ||
                    Tags.Select(TagRules.Key).Distinct().Count() != Tags.Length)
                    throw new ArgumentException(ChooseTags);
                if (Match is not ("any" or "all")) throw new ArgumentException("Choose how to match the tags.");
                ValidateShows();
                break;
            case "query":
                if (Query!.Length == 0) throw new ArgumentException(EnterQuery);
                try { CollectionRule.Parse(Query); }
                catch (RuleProblemException problem) { throw new ArgumentException(problem.Message); }
                ValidateShows();
                break;
            default:
                throw new ArgumentException("Choose a kind.");
        }
        ValidatePlaceholders();
    }

    private void ValidateShows()
    {
        if (Shows!.Length == 0 || Shows.Distinct().Count() != Shows.Length || Shows.Any(kind => !Kinds.Contains(kind)))
            throw new ArgumentException(ChooseShows);
        if (Limit is < 6 or > 30) throw new ArgumentException("Show from 6 to 30.");
    }

    private void ValidatePlaceholders()
    {
        string[] required = Signal switch
        {
            "personInterest" => ["{name}", "{interest}"],
            "childrenTogether" => ["{children}"],
            "faith" => ["{faith}"],
            "somethingYouSaved" => ["{saved}"],
            "aNightOut" or "goodFits" => [],
            null when Kind != "personal" => [],
            _ => throw new ArgumentException("Choose a signal.")
        };
        foreach (var token in required)
            if (!Title.Contains(token, StringComparison.Ordinal))
                throw new ArgumentException($"Include {token} in the title.");
        if (Signal == "aNightOut" && !Note.Contains("{when}", StringComparison.Ordinal))
            throw new ArgumentException("Include {when} in the note.");

        // A space prevents nested tokens such as {int{name}erest} from forming a new valid one.
        var text = Title + " " + Note;
        foreach (var token in required) text = text.Replace(token, " ");
        if (Signal == "childrenTogether") text = text.Replace("{ages}", " ");
        if (Signal == "aNightOut") text = text.Replace("{when}", " ");
        if (text.Contains('{') || text.Contains('}'))
            throw new ArgumentException("Use only the available placeholders.");
    }
}

public sealed record PickedEvent(string Id, string Title, string Day, string Venue, string? Photo, int? Score,
    string Time, string Cost, EventFacts? Facts = null);
internal sealed record CarouselEvent(PickedEvent Card, Listing? Listing, string Organiser, DateTimeOffset Start);
public sealed record CarouselChange(string Summary, string Actor, DateTimeOffset At);
public sealed record CarouselMatch(PickedEvent Event, string Reason);
public sealed record CarouselDetail(Guid Id, string Slug, CarouselDraft Draft, PickedEvent[] Events,
    CarouselChange[] History, string Status)
{
    public CarouselMatch[] Waiting { get; init; } = [];
    public IReadOnlyDictionary<string, string> AddedByAi { get; init; } = new Dictionary<string, string>();
}
public sealed record CarouselRow(Guid Id, string Title, string Kind, string Size, string Status, string? Rule,
    string? Signal, int EventCount, string? Issue, int ToReview = 0, SampleCheck? Sample = null)
{
    /// <summary>How many collections fill it, for that kind only.</summary>
    public int? Collections { get; init; }
    /// <summary>The tags that fill it, for that kind only (L2-412 criterion 9).</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string[]? Tags { get; init; }
}
// Version names the order and statuses an admin saw. An action on anything older is refused.
public sealed record CarouselList(CarouselRow[] Rows, int Version);
