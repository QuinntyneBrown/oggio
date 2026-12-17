using System.Collections.Concurrent;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Serialization;
using Oggio.Domain;

namespace Oggio.Application.Events;

/// <summary>One event's public answer, ready to send.</summary>
public sealed record EventPageFile(byte[] Bytes, string Tag);

/// <summary>
/// The public facts of one event by its short ID (L2-293, L2-294, L2-298, L2-301). Every visitor to this replica
/// shares the answers, which hold public facts only. A warm event is answered from memory. Do not retain the
/// scoped services.
/// </summary>
public sealed class EventPages(Catalog catalog, EventDetailsCache detailsCache, TimeProvider clock) : IDisposable
{
    /// <summary>How often a request asks the store whether anything changed.</summary>
    public static readonly TimeSpan CheckEvery = TimeSpan.FromSeconds(10);
    /// <summary>A built answer is reused for this long. Its cache header promises the same.</summary>
    public static readonly TimeSpan AnswerFor = TimeSpan.FromSeconds(60);
    private const int MostAnswers = 5000;
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    /// <summary>Every event with a page: upcoming, and still stored after it ended.</summary>
    public sealed record Found(KnownEvent Event, DateTimeOffset? EndedAt);
    private sealed record Index(KnownEvent[] Upcoming, KnownEvent[] Ended, Dictionary<string, KnownEvent> ById, DateTimeOffset ConfirmedAt);
    private sealed record Answer(EventPageFile? File, DateTimeOffset BuiltAt, Index From);

    private readonly SemaphoreSlim gate = new(1);
    private readonly ConcurrentDictionary<string, Answer> answers = new();
    // Many events share a venue, so each position is measured once.
    private readonly ConcurrentDictionary<(double, double), Whereabouts> whereabouts = new();
    private readonly (Area Area, Place[] Places)[] areas = [.. catalog.Areas.Select(area => (area,
        area.Places.Select(name => Place.Find(name, catalog) ??
            throw new InvalidDataException($"{area.Name} names an unknown place, {name}.")).ToArray()))];
    private volatile Index? current;

    /// <summary>Null when no event has this ID, or its page has expired.</summary>
    public async Task<EventPageFile?> Find(string shortId, EventPageSources sources, CancellationToken token)
    {
        var index = await Read(sources.Listings, token);
        var now = clock.GetUtcNow();
        if (answers.TryGetValue(shortId, out var answer) && ReferenceEquals(answer.From, index) && now - answer.BuiltAt < AnswerFor)
            return answer.File;
        var found = await Look(shortId, index, sources.Listings, now, token);
        var file = found == null ? null : await Build(found, index, sources, now, token);
        if (answers.Count >= MostAnswers) answers.Clear();
        answers[shortId] = new(file, now, index);
        return file;
    }

    /// <summary>The event behind a short ID, for the parts of the page that are not public facts.</summary>
    public async Task<Found?> Event(string shortId, IListings listings, CancellationToken token) =>
        await Look(shortId, await Read(listings, token), listings, clock.GetUtcNow(), token);

    /// <summary>Every upcoming event's address and when it was last checked, for the sitemap (L2-299).</summary>
    public async Task<(string Slug, DateTimeOffset CheckedAt)[]> Upcoming(IListings listings, CancellationToken token)
    {
        var now = clock.GetUtcNow();
        return [.. (await Read(listings, token)).Upcoming.Where(known => known.Item.End > now)
            .Select(known => (Slug(known.Item), known.CheckedAt))];
    }

    private static async Task<Found?> Look(string shortId, Index index, IListings listings, DateTimeOffset now, CancellationToken token)
    {
        if (index.ById.TryGetValue(shortId, out var known))
            return known.Item.End > now ? new(known, null) : known.Item.End > now - Verification.KeptFor ? new(known, known.Item.End) : null;
        return await listings.Kept(shortId, token) is var (kept, endedAt) && endedAt > now - Verification.KeptFor
            ? new(kept, endedAt) : null;
    }

    private static string Slug(Listing item) => EventAddress.Slug(item.Title, item.Venue, Verification.EventId(item));
    /// <summary>The path of a photo Oggio hosts. One from anywhere else is never shown.</summary>
    public static string? Hosted(string? path) => path?.StartsWith("/images/", StringComparison.Ordinal) == true ? path : null;

    /// <summary>Where an event is: the nearest place of its area, and the zone its day is counted in.</summary>
    public readonly record struct Whereabouts(string? Place, TimeZoneInfo Zone)
    {
        public DateOnly Day(DateTimeOffset instant) => DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(instant, Zone).DateTime);
    }

    public Whereabouts Near(Listing item) => whereabouts.GetOrAdd((item.Latitude, item.Longitude), _ =>
    {
        var area = AreaOf(item);
        var at = Array.FindIndex(areas, a => a.Area == area);
        var place = area == null ? null : area.Places.Zip(areas[at].Places)
            .MinBy(pair => pair.Second.KilometresTo(item.Latitude, item.Longitude)).First;
        return new(place, TimeZoneInfo.FindSystemTimeZoneById(area?.Zone ?? "America/Toronto"));
    });

    /// <summary>Every event that had not ended when it was read. The same array until something changes.</summary>
    public async Task<KnownEvent[]> Stored(IListings listings, CancellationToken token) => (await Read(listings, token)).Upcoming;

    private Area? AreaOf(Listing item) => areas.FirstOrDefault(a => a.Places.Any(place =>
        place.KilometresTo(item.Latitude, item.Longitude) <= Area.Kilometres)).Area;

    private async Task<EventPageFile> Build(Found found, Index index, EventPageSources sources, DateTimeOffset now, CancellationToken token)
    {
        var item = found.Event.Item;
        var id = Verification.EventId(item);
        var details = await detailsCache.For(id, sources.Details, token);
        var area = AreaOf(item);
        var zone = TimeZoneInfo.FindSystemTimeZoneById(area?.Zone ?? "America/Toronto");
        DateTimeOffset Local(DateTimeOffset instant) => TimeZoneInfo.ConvertTime(instant, zone);

        // Photos and the score are optional. A failure to read either leaves it off the page.
        EventPhoto[] photos = [];
        ScoreBreakdown? score = null;
        try
        {
            photos = [.. (await sources.Photos.For(id, token)).Select(photo => photo with
            {
                Src = $"/api/events/{EventAddress.Short(id)}/photos/{photo.Src}"
            })];
            score = await sources.Scores.Breakdown(id, token);
        }
        catch (Exception) when (!token.IsCancellationRequested) { }
        if (photos.Length == 0 && Hosted(item.ImagePath) is { } bundled) photos = [new(bundled, "")];

        var key = Verification.Key(item);
        var open = index.Upcoming.Where(other => other.Item.End > now && Verification.Key(other.Item) != key).ToArray();
        // L2-294 criterion 8: the same activity at the same place on other days.
        var dates = open.Where(other => Verification.Key(other.Item) is var (title, _, venue) && title == key.Item1 && venue == key.Item3)
            .OrderBy(other => other.Item.Start).Take(6)
            .Select(other => new { Slug = Slug(other.Item), Start = Local(other.Item.Start) }).ToArray();
        // L2-294 criterion 10: something of the same kind, close by, that is not just another date of this.
        var here = new Place(item.Latitude, item.Longitude, zone.Id);
        var related = open.Where(other => (other.Item.Title, other.Item.Venue) != (item.Title, item.Venue) &&
                (other.Item.Category != null && other.Item.Category == item.Category || other.Item.Interests.Intersect(item.Interests).Any()) &&
                here.KilometresTo(other.Item.Latitude, other.Item.Longitude) <= Area.Kilometres)
            .OrderBy(other => other.Item.Start).ThenBy(other => other.Item.Title, StringComparer.Ordinal)
            .DistinctBy(other => (other.Item.Title, other.Item.Venue)).Take(3)
            .Select(other => new
            {
                Slug = Slug(other.Item), other.Item.Title, Start = Local(other.Item.Start), Area = AreaOf(other.Item)?.Name,
                other.Item.Price, Photo = Hosted(other.Item.ImagePath)
            }).ToArray();

        var bytes = JsonSerializer.SerializeToUtf8Bytes(new
        {
            Id = EventAddress.Short(id),
            Slug = EventAddress.Slug(item.Title, item.Venue, id),
            item.Title,
            Start = Local(item.Start),
            End = item.UnknownEnd ? (DateTimeOffset?)null : Local(item.End),
            TimeZone = zone.Id,
            item.Venue,
            item.Price,
            Url = Uri.TryCreate(item.Url, UriKind.Absolute, out var link) && link.Scheme is "https" or "http" ? item.Url : null,
            item.Category,
            Area = area?.Name,
            item.Provider,
            Position = new { item.Latitude, item.Longitude },
            Ages = item.MinAge > 0 || item.MaxAge < 99 ? new { Min = item.MinAge, Max = item.MaxAge } : null,
            // L2-298: finished wins, then what staff recorded, then a registration that has closed.
            Status = found.EndedAt != null ? "past" : details?.Status ?? (item.RegistrationClosed(now) ? "sold-out" : null),
            CheckedAt = Local(found.Event.CheckedAt),
            Photos = photos.Length == 0 ? null : photos,
            Score = score?.Number is { } number ? new { Number = number, score.Sources } : null,
            Details = details is null || details with { Status = null } is { Empty: true } ? null : details,
            OtherDates = dates.Length == 0 ? null : dates,
            Related = related.Length == 0 ? null : related
        }, Json);
        return new(bytes, Convert.ToHexString(SHA256.HashData(bytes)));
    }

    private async Task<Index> Read(IListings listings, CancellationToken token)
    {
        if (current is { } ready && clock.GetUtcNow() - ready.ConfirmedAt < CheckEvery) return ready;
        await gate.WaitAsync(token);
        try
        {
            var now = clock.GetUtcNow();
            var saved = current;
            if (saved != null && now - saved.ConfirmedAt < CheckEvery) return saved;
            try
            {
                // The store returns the same arrays until something changes.
                var inventory = await listings.ReadInventory(token);
                var (upcoming, ended) = (inventory.Upcoming.Value, inventory.Ended.Value);
                if (saved != null && ReferenceEquals(saved.Upcoming, upcoming) && ReferenceEquals(saved.Ended, ended))
                    return current = saved with { ConfirmedAt = now };
                var byId = new Dictionary<string, KnownEvent>(upcoming.Length + ended.Length);
                foreach (var known in ended) byId[EventAddress.Short(Verification.EventId(known.Item))] = known;
                foreach (var known in upcoming) byId[EventAddress.Short(Verification.EventId(known.Item))] = known;
                return current = new(upcoming, ended, byId, now);
            }
            catch (Exception) when (saved != null && !token.IsCancellationRequested)
            {
                // A database failure leaves the last events in use. The next check tries again.
                return current = saved with { ConfirmedAt = now };
            }
        }
        finally
        {
            gate.Release();
        }
    }

    public void Dispose() => gate.Dispose();
}
