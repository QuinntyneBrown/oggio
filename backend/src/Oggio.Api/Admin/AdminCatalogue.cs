using Oggio.Infrastructure.Collections;
using System.Globalization;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Oggio.Application;
using Oggio.Domain;
using Oggio.Infrastructure;

namespace Oggio.Api;

public record EventList(AdminEvent[] Events, string DefaultId)
{
    public IReadOnlyDictionary<string, ListedScore> Scores { get; init; } = new Dictionary<string, ListedScore>();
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
        var expired = state.Deleted.Where(entry => entry.Until <= clock.GetUtcNow()).ToArray();
        var collections = expired.Length == 0 ? null : await new CollectionStore(db).Find(token);
        foreach (var deleted in expired)
        {
            // A collection's hero keeps its photo. It is checked again after each later change.
            if (collections?.Uses(deleted.Image.Id) == true) continue;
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
