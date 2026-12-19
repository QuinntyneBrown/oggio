using System.Globalization;
using Oggio.Domain;

namespace Oggio.Infrastructure;

public sealed record EventImage(string Id, string Src, string Alt, string Size, string Dims,
    string UploadedBy, string UploadedAt)
{
    // Where og found or made the image (L2-350). Admin uploads leave these empty.
    public string? Origin { get; init; }
    public string? SourceUrl { get; init; }
    public string? Model { get; init; }
    public string? Prompt { get; init; }
    public string? Hash { get; init; }
}
public sealed record AdminEvent(string Id, string Title, string Venue, string Day, string Date, string IsoDate,
    string Time, string Organiser, string Cost, bool Published, string? CoverId, EventImage[] Images)
{
    // All sources in the server registry use the Toronto time zone. Their
    // imported timestamps may use UTC or an explicit offset.
    private static readonly TimeZoneInfo Zone = TimeZoneInfo.FindSystemTimeZoneById("America/Toronto");
    public EventImage? Cover => Images.FirstOrDefault(image => image.Id == CoverId && image.Alt.Length > 0);
    /// <summary>The organiser's listing, from the source that listed the event (L2-407 criterion 11). None for the sample event.</summary>
    public string? Url { get; init; }

    public static readonly DateTimeOffset OriginalStart = new(2026, 12, 19, 14, 0, 0, TimeSpan.FromHours(-5));
    public static readonly AdminEvent Original = new("charlie-brown-christmas", "Charlie Brown Christmas",
        "Hugh’s Room Live, Toronto", "Sat", "19 Dec", "2026-12-19", "2:00 PM – 3:30 PM",
        "Hugh’s Room Live", "From $16.37", true, "original",
        [new("original", "/images/charlie-brown-christmas.jpg",
            "A jazz trio performing A Charlie Brown Christmas for a multicultural Toronto family audience at Hugh’s Room Live",
            "799 KB", "1344 × 756", "Oggio", "15 Dec")]);

    public static AdminEvent From(Listing item)
    {
        // Keep the discovery identity stable across feed refreshes and ordering changes.
        var id = Verification.EventId(item);
        var format = CultureInfo.InvariantCulture;
        var local = TimeZoneInfo.ConvertTime(item.Start, Zone);
        var clock = local.ToString("h:mm tt", format);
        if (!item.UnknownEnd) clock += " – " + TimeZoneInfo.ConvertTime(item.End, Zone).ToString("h:mm tt", format);
        var cost = item.Price switch
        {
            null => "Check price",
            0 => "Free",
            _ => "From $" + item.Price.Value.ToString("0.00", format)
        };
        return new(id, item.Title, item.Venue, local.ToString("ddd", format),
            local.ToString("d MMM", format), local.ToString("yyyy-MM-dd", format), clock,
            item.Provider ?? new Uri(item.Url).Host, cost, item.VerifiedAt != null && item.StartConflict == null, null, [])
        {
            Url = item.Url
        };
    }
}

public sealed record DeletedImage(string EventId, EventImage Image, int Index, bool Cover, string Actor, DateTimeOffset Until);

/// <summary>The "catalogue" admin document: edited events with their photos, and photos waiting to be purged.</summary>
public sealed class Catalogue
{
    public string DefaultId { get; set; } = AdminEvent.Original.Id;
    public Dictionary<string, AdminEvent> Edits { get; init; } = new();
    public List<DeletedImage> Deleted { get; init; } = [];
}
