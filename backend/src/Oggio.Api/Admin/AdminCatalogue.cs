using Oggio.Infrastructure.Collections;
using Oggio.Infrastructure.Discovery;
using System.Globalization;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Oggio.Application;
using Oggio.Domain;
using Oggio.Infrastructure;

namespace Oggio.Api;

/// <param name="LastChecked">The Toronto day any source last listed the event (L2-390). Null when it comes from no source.</param>
public sealed record SearchFacts(string StartTime, string City, int? MinAge, int? MaxAge, string[] Activity,
    string? Category, decimal? Price, bool Verified, string? LastChecked = null)
{
    /// <summary>The tags staff gave the event (L2-392 criterion 5). Admin only.</summary>
    public string[] Tags { get; init; } = [];
}

public record EventList(AdminEvent[] Events, string DefaultId)
{
    public string Today { get; init; } = "";
    public string[] Activities { get; init; } = [];
    public IReadOnlyDictionary<string, SearchFacts> Facts { get; init; } = new Dictionary<string, SearchFacts>();
    public IReadOnlyDictionary<string, ListedScore> Scores { get; init; } = new Dictionary<string, ListedScore>();
    /// <summary>Each area with the cities that rows of this list are in (L2-405). An area with none is left out.</summary>
    public ListedArea[] Areas { get; init; } = [];
}

/// <summary>An area as Ask reads it: its name, the other names people use and the cities its listed events are in.</summary>
public sealed record ListedArea(string Name, string[] Also, string[] Cities);
public sealed class AdminCatalogue(FamilyDb db, IListings listings, TimeProvider clock, IScores scores, Catalog catalog, ITravel travel)
{
    private AdminDocument row = null!;
    private Catalogue state = null!;
    private Dictionary<string, AdminEvent>? inventory;
    private Listing[] snapshot = [];
    private readonly Dictionary<string, Listing> byId = new();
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

    // Every event stays until it ends, whenever its source was read (L2-390). An editor's listing does too.
    private async Task<Listing[]> EditorialListings(CancellationToken token)
    {
        var fresh = await listings.Read(token);
        var data = await db.AdminDocuments.AsNoTracking().Where(d => d.Id == FeedStore.ManualEvents)
            .Select(d => d.Data).SingleOrDefaultAsync(token);
        if (data == null) return fresh;
        var manual = JsonSerializer.Deserialize<Listing[]>(data)!;
        return [.. manual.Concat(fresh).DistinctBy(Verification.Key)];
    }

    // The Home page can keep an expired pick. Only upcoming published events can be chosen for carousels.
    internal async Task<CarouselEvent[]> Upcoming(CancellationToken token, bool checkSample = false,
        Place? origin = null, bool includeUnderway = false)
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
        var snapshot = await EditorialListings(token);
        foreach (var listing in snapshot)
            if (listing.Start >= now || includeUnderway && listing.End > now) Add(WithImages(AdminEvent.From(listing)), listing.Start, listing);
        var found = await scores.Read(events.Keys, token);
        CarouselEvent[] upcoming = [.. events.Values
            .Select(e => found.GetValueOrDefault(e.Card.Id)?.Number is int number
                ? e with { Card = e.Card with { Score = number } } : e)
            .OrderBy(e => e.Start).ThenBy(e => e.Card.Id, StringComparer.Ordinal)];
        if (!checkSample) return upcoming;
        var built = SampleCheck.Build(upcoming, snapshot, listings.IsMerged, catalog, travel, now, origin);
        // A picker's query can read staff's tags (L2-396).
        var tags = await new ItemTagStore(db, clock).Of(TagRules.Event, token);
        return tags.Count == 0 ? built : [.. built.Select(e => e.Card.Facts is { } facts && tags.TryGetValue(e.Card.Id, out var carried)
            ? e with { Card = e.Card with { Facts = facts with { Tags = carried } } } : e)];
    }

    private async Task<Dictionary<string, AdminEvent>> Events(CancellationToken token)
    {
        if (inventory != null) return inventory;
        var now = clock.GetUtcNow();
        var all = new Dictionary<string, AdminEvent>
        {
            [AdminEvent.Original.Id] = state.Edits.GetValueOrDefault(AdminEvent.Original.Id) ?? AdminEvent.Original
        };
        snapshot = await EditorialListings(token);
        foreach (var item in snapshot.Where(item => item.End > now).OrderBy(item => item.Start))
        {
            var current = WithImages(AdminEvent.From(item));
            all[current.Id] = current;
            byId[current.Id] = item;
        }
        // Preserve edits after a listing leaves the feed. A previous event is
        // a draft unless it is the explicitly pinned public selection.
        foreach (var edited in state.Edits.Values) all.TryAdd(edited.Id, edited with { Published = false });
        all[state.DefaultId] = Home;
        return inventory = all;
    }

    /// <summary>Every event a source or an editor lists that has not ended. One that left every source is not among them.</summary>
    internal async Task<AdminEvent[]> Listed(CancellationToken token)
    {
        await Load(token);
        var all = await Events(token);
        return [.. all.Values.Where(item => byId.ContainsKey(item.Id))];
    }

    internal async Task<AdminEvent> Require(string id, CancellationToken token)
    {
        if (id == state.DefaultId) return Home;
        return (await Events(token)).GetValueOrDefault(id) ?? throw new KeyNotFoundException();
    }

    // The picker only has published candidates. Events also needs drafts and the pinned pick.
    internal async Task<EventList> List(CancellationToken token, HashSet<string>? selected = null)
    {
        var all = await Events(token);
        var rows = all.Values.Where(e => selected == null || selected.Contains(e.Id)).ToArray();
        var zone = TimeZoneInfo.FindSystemTimeZoneById("America/Toronto");
        var now = clock.GetUtcNow();
        DateTime Local(DateTimeOffset time) => TimeZoneInfo.ConvertTime(time, zone).DateTime;
        var today = Local(now).Date;
        var cities = new Dictionary<(double, double), string>();
        var checks = (await listings.Upcoming(token)).GroupBy(e => Verification.Key(e.Item))
            .ToDictionary(group => group.Key, group => group.Max(e => e.CheckedAt));
        var tags = await new ItemTagStore(db, clock).Of(TagRules.Event, token);
        SearchFacts Facts(AdminEvent row)
        {
            var item = byId.GetValueOrDefault(row.Id);
            var city = "";
            if (item != null)
            {
                var location = (item.Latitude, item.Longitude);
                if (!cities.TryGetValue(location, out city))
                    cities[location] = city = new Place(item.Latitude, item.Longitude, zone.Id).NearestCity(catalog) ?? "";
            }
            var original = row.Id == AdminEvent.Original.Id;
            var verified = item?.VerifiedAt is { } at && at <= now && Local(at).Date == today &&
                !item.NeedsAvailabilityCheck(now);
            var start = item != null ? Local(item.Start) : original ? Local(AdminEvent.OriginalStart) :
                DateTime.TryParseExact(row.Time.Split(" – ")[0], "h:mm tt", CultureInfo.InvariantCulture,
                    DateTimeStyles.None, out var saved) ? saved : (DateTime?)null;
            var time = start?.ToString("HH:mm", CultureInfo.InvariantCulture) ?? "";
            return new(time, original ? "Toronto" : city, item?.MinAge, item?.MaxAge, item?.Interests ?? [],
                item?.Category, original ? 16.37m : item?.Price, verified,
                item != null && checks.TryGetValue(Verification.Key(item), out var read)
                    ? Local(read).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) : null)
            {
                Tags = tags.GetValueOrDefault(row.Id) ?? []
            };
        }

        var facts = rows.ToDictionary(row => row.Id, Facts);
        var present = facts.Values.Select(fact => fact.City).Where(city => city.Length > 0).ToHashSet(StringComparer.OrdinalIgnoreCase);
        return new(rows, state.DefaultId)
        {
            Areas = [.. catalog.Areas.Select(area => new ListedArea(area.Name, area.Also, [.. area.Places.Where(present.Contains)]))
                .Where(area => area.Cities.Length > 0)],
            Today = today.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
            Activities = [.. catalog.Interests.Concat(catalog.ActivityKeywords.Keys).Concat(catalog.SearchKeywords.Keys)
                .Concat(snapshot.SelectMany(item => item.Interests)).Where(name => !string.IsNullOrWhiteSpace(name))
                .Distinct(StringComparer.OrdinalIgnoreCase).Order(StringComparer.OrdinalIgnoreCase)],
            Facts = facts
        };
    }

    internal async Task<AdminEvent> Save(AdminEvent item, CancellationToken token)
    {
        if (item.Id == state.DefaultId && item.Cover == null)
            throw new ArgumentException("Choose another home event or add a cover with alt text first.");
        state.Edits[item.Id] = item;
        var expired = state.Deleted.Where(entry => entry.Until <= clock.GetUtcNow()).ToArray();
        var collections = expired.Length == 0 ? null : await new CollectionStore(db).Find(token);
        foreach (var deleted in expired)
        {
            // A collection's hero keeps its photo. It is checked again after each later change.
            if (collections?.Uses(deleted.Image.Id) == true) continue;
            // Weekly occurrences share the original bytes.
            if (state.Edits.Values.Any(e => e.Images.Any(i => i.Id == deleted.Image.Id)) ||
                state.Deleted.Any(d => d.Image.Id == deleted.Image.Id && d != deleted))
            {
                state.Deleted.Remove(deleted);
                continue;
            }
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

    /// <summary>The described covers of events, newest first. Days are all that is kept, so the later event leads within one.</summary>
    internal EventImage[] Covers()
    {
        var today = TimeZoneInfo.ConvertTime(clock.GetUtcNow(), TimeZoneInfo.FindSystemTimeZoneById("America/Toronto")).Date;
        DateTime Day(EventImage image)
        {
            // An upload keeps its day and month. The year is the latest one that is not ahead.
            foreach (var year in new[] { today.Year, today.Year - 1 })
                if (DateTime.TryParseExact($"{image.UploadedAt} {year}", "d MMM yyyy", CultureInfo.InvariantCulture,
                    DateTimeStyles.None, out var day) && day <= today) return day;
            return DateTime.MinValue;
        }
        return [.. state.Edits.Values.Reverse().Select(item => item.Cover).OfType<EventImage>()
            .Where(image => Guid.TryParse(image.Id, out _)).OrderByDescending(Day)];
    }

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
