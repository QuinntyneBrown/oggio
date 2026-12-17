using System.Globalization;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Oggio.Application;
using Oggio.Domain;
using Oggio.Infrastructure;

namespace Oggio.Api;

public sealed record EventImage(string Id, string Src, string Alt, string Size, string Dims,
    string UploadedBy, string UploadedAt);
public sealed record AdminEvent(string Id, string Title, string Venue, string Day, string Date, string IsoDate,
    string Time, string Organiser, string Cost, bool Published, string? CoverId, EventImage[] Images)
{
    // All sources in the server registry use the Toronto time zone. Their
    // imported timestamps may use UTC or an explicit offset.
    private static readonly TimeZoneInfo Zone = TimeZoneInfo.FindSystemTimeZoneById("America/Toronto");
    internal EventImage? Cover => Images.FirstOrDefault(image => image.Id == CoverId && image.Alt.Length > 0);

    internal static readonly DateTimeOffset OriginalStart = new(2026, 12, 19, 14, 0, 0, TimeSpan.FromHours(-5));
    internal static readonly AdminEvent Original = new("charlie-brown-christmas", "Charlie Brown Christmas",
        "Hugh’s Room Live, Toronto", "Sat", "19 Dec", "2026-12-19", "2:00 PM – 3:30 PM",
        "Hugh’s Room Live", "From $16.37", true, "original",
        [new("original", "/images/charlie-brown-christmas.jpg",
            "A jazz trio performing A Charlie Brown Christmas for a multicultural Toronto family audience at Hugh’s Room Live",
            "799 KB", "1344 × 756", "Oggio", "15 Dec")]);

    internal static AdminEvent From(Listing item)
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
            item.Provider ?? new Uri(item.Url).Host, cost, item.VerifiedAt != null && item.StartConflict == null, null, []);
    }
}

public record EventList(AdminEvent[] Events, string DefaultId)
{
    public IReadOnlyDictionary<string, ListedScore> Scores { get; init; } = new Dictionary<string, ListedScore>();
}
internal record DeletedImage(string EventId, EventImage Image, int Index, bool Cover, string Actor, DateTimeOffset Until);

internal sealed class Catalogue
{
    public string DefaultId { get; set; } = AdminEvent.Original.Id;
    public Dictionary<string, AdminEvent> Edits { get; init; } = new();
    public List<DeletedImage> Deleted { get; init; } = [];
}

public sealed class AdminCatalogue(FamilyDb db, IListings listings, TimeProvider clock, IScores scores, Catalog catalog, ITravel travel)
{
    private AdminDocument row = null!;
    private Catalogue state = null!;
    private Dictionary<string, AdminEvent>? inventory;
    internal AdminEvent Home => state.Edits.GetValueOrDefault(state.DefaultId) ?? AdminEvent.Original;

    internal async Task Load(CancellationToken token)
    {
        row = await db.AdminDocuments.SingleAsync(doc => doc.Id == "catalogue", token);
        state = JsonSerializer.Deserialize<Catalogue>(row.Data)!;
    }

    private AdminEvent WithImages(AdminEvent current) =>
        state.Edits.TryGetValue(current.Id, out var edited)
            ? current with { CoverId = edited.CoverId, Images = edited.Images }
            : current;

    // The Home page can keep an expired pick. Only upcoming published events can be chosen for carousels.
    internal async Task<CarouselEvent[]> Upcoming(CancellationToken token, bool checkSample = false,
        Place? origin = null)
    {
        await Load(token);
        var now = clock.GetUtcNow();
        var events = new Dictionary<string, CarouselEvent>();
        void Add(AdminEvent item, DateTimeOffset start, Listing? listing)
        {
            if (!item.Published) return;
            var card = new PickedEvent(item.Id, item.Title, $"{item.Day} {item.Date}", item.Venue,
                item.Cover?.Src, null, item.Time, item.Cost);
            events[item.Id] = new(card, listing, item.Organiser, start);
        }
        if (AdminEvent.OriginalStart >= now) Add(WithImages(AdminEvent.Original), AdminEvent.OriginalStart, null);
        var snapshot = await listings.Read(token);
        foreach (var listing in snapshot)
            if (listing.Start >= now) Add(WithImages(AdminEvent.From(listing)), listing.Start, listing);
        var found = await scores.Read(events.Keys, token);
        CarouselEvent[] upcoming = [.. events.Values
            .Select(e => found.GetValueOrDefault(e.Card.Id)?.Number is int number
                ? e with { Card = e.Card with { Score = number } } : e)
            .OrderBy(e => e.Start).ThenBy(e => e.Card.Id, StringComparer.Ordinal)];
        return checkSample ? SampleCheck.Build(upcoming, snapshot, listings.IsMerged, catalog, travel, now, origin)
            : upcoming;
    }

    private async Task<Dictionary<string, AdminEvent>> Events(CancellationToken token)
    {
        if (inventory != null) return inventory;
        var now = clock.GetUtcNow();
        var all = new Dictionary<string, AdminEvent>
        {
            [AdminEvent.Original.Id] = state.Edits.GetValueOrDefault(AdminEvent.Original.Id) ?? AdminEvent.Original
        };
        foreach (var item in (await listings.Read(token)).Where(item => item.End > now).OrderBy(item => item.Start))
        {
            var current = WithImages(AdminEvent.From(item));
            all[current.Id] = current;
        }
        // Preserve edits after a listing leaves the feed. A previous event is
        // a draft unless it is the explicitly pinned public selection.
        foreach (var edited in state.Edits.Values) all.TryAdd(edited.Id, edited with { Published = false });
        all[state.DefaultId] = Home;
        return inventory = all;
    }

    internal async Task<AdminEvent> Require(string id, CancellationToken token)
    {
        if (id == state.DefaultId) return Home;
        return (await Events(token)).GetValueOrDefault(id) ?? throw new KeyNotFoundException();
    }

    internal async Task<EventList> List(CancellationToken token) => new([.. (await Events(token)).Values], state.DefaultId);

    internal async Task<AdminEvent> Save(AdminEvent item, CancellationToken token)
    {
        if (item.Id == state.DefaultId && item.Cover == null)
            throw new ArgumentException("Choose another home event or add a cover with alt text first.");
        state.Edits[item.Id] = item;
        foreach (var deleted in state.Deleted.Where(entry => entry.Until <= clock.GetUtcNow()).ToArray())
        {
            if (Guid.TryParse(deleted.Image.Id, out var id))
                db.AdminPhotos.Remove(new AdminPhoto { Id = id, Bytes = [], ContentType = "" });
            state.Deleted.Remove(deleted);
        }
        row.Data = JsonSerializer.Serialize(state);
        row.Version = Guid.NewGuid();
        await db.SaveChangesAsync(token);
        return item;
    }

    internal async Task<EventList> Publish(string id, CancellationToken token)
    {
        var item = await Require(id, token);
        if (!item.Published || item.Cover == null)
            throw new ArgumentException("Choose a published event with a cover and alt text.");
        state.DefaultId = id;
        await Save(item, token);
        // Once unpinned, the previous pick should reflect its current feed status.
        inventory = null;
        return await List(token);
    }

    /// <summary>The photos of one event that have alt text, cover first. Only these are public (L2-294).</summary>
    internal EventImage[] Described(string eventId) => state.Edits.GetValueOrDefault(eventId) is not { } item ? []
        : [.. item.Images.Where(image => image.Alt.Length > 0).OrderByDescending(image => image.Id == item.CoverId)];

    internal Task<AdminPhoto?> Photo(Guid id, bool homeOnly, CancellationToken token)
    {
        var key = id.ToString("N");
        var permitted = homeOnly ? Home.Cover?.Id == key :
            state.Edits.Values.Any(item => item.Images.Any(image => image.Id == key));
        return permitted ? db.AdminPhotos.AsNoTracking().SingleOrDefaultAsync(photo => photo.Id == id, token)
            : Task.FromResult<AdminPhoto?>(null);
    }

    internal Task<AdminEvent> Add(AdminEvent item, AdminPhoto photo, EventImage image, CancellationToken token)
    {
        db.AdminPhotos.Add(photo);
        return Save(item with { Images = [.. item.Images, image] }, token);
    }

    internal Task<AdminEvent> Delete(AdminEvent item, EventImage image, string actor, CancellationToken token)
    {
        var remaining = item.Images.Where(other => other.Id != image.Id).ToArray();
        var wasCover = image.Id == item.CoverId;
        var cover = wasCover ? remaining.FirstOrDefault(other => other.Alt.Length > 0)?.Id : item.CoverId;
        state.Deleted.Add(new(item.Id, image, Array.IndexOf(item.Images, image), wasCover, actor,
            clock.GetUtcNow().AddMinutes(1)));
        return Save(item with { Images = remaining, CoverId = cover }, token);
    }

    internal Task<AdminEvent> Restore(AdminEvent item, string imageId, string actor, CancellationToken token)
    {
        var entry = state.Deleted.FirstOrDefault(e => e.Image.Id == imageId && e.EventId == item.Id &&
            e.Actor == actor && e.Until > clock.GetUtcNow()) ?? throw new KeyNotFoundException();
        state.Deleted.Remove(entry);
        var images = item.Images.ToList();
        images.Insert(Math.Min(entry.Index, images.Count), entry.Image);
        return Save(item with { Images = [.. images], CoverId = entry.Cover ? imageId : item.CoverId }, token);
    }
}
