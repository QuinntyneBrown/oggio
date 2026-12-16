using System.Text.Json.Serialization;
using Oggio.Domain;

namespace Oggio.Api;

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record CarouselDraft(string Kind, string Size, string Title, string Note,
    DateOnly? ShowFrom, DateOnly? ShowUntil, string? Rule, string? Signal, string[] EventIds, int Version, string? TopUp = null)
{
    internal CarouselDraft Normalized() =>
        this with
        {
            Title = Title?.Trim() ?? "", Note = Note ?? "", EventIds = EventIds ?? [],
            // Hand-picked rows ask for approval unless the admin says otherwise (L2-148).
            TopUp = Kind == "editorial" ? TopUp ?? "approve" : TopUp
        };

    internal void Validate()
    {
        if (Title.Length is < 1 or > 40) throw new ArgumentException("Enter a title of 1 to 40 characters.");
        if (Note.Length > 80) throw new ArgumentException("Use up to 80 characters for the note.");
        if (ShowUntil < ShowFrom) throw new ArgumentException("Show until must be on or after Show from.");
        if (Size is not ("standard" or "wide")) throw new ArgumentException("Choose a size.");
        if (Kind != "editorial" && EventIds.Length > 0 ||
            Kind != "automatic" && Rule != null || Kind != "personal" && Signal != null)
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
            default:
                throw new ArgumentException("Choose a kind.");
        }
        ValidatePlaceholders();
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
    string? Signal, int EventCount, string? Issue, int ToReview = 0, SampleCheck? Sample = null);
// Version names the order and statuses an admin saw. An action on anything older is refused.
public sealed record CarouselList(CarouselRow[] Rows, int Version);
