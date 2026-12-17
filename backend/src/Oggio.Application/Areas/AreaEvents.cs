using System.IO.Compression;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Serialization;
using Oggio.Domain;

namespace Oggio.Application.Areas;

// Compress once per change. Doing it for every response can use a whole container's CPU.
public sealed record EventFile(byte[] Bytes, byte[] Gzip, string Tag);

/// <summary>
/// The list of areas, and every upcoming event in each one, ready to send (L2-281, L2-282, L2-284). Every visitor to this
/// replica shares them. They hold public facts only. Do not retain the scoped services.
/// </summary>
public sealed class AreaEvents(Catalog catalog, TimeProvider clock) : IDisposable
{
    /// <summary>How often a request asks the store whether anything changed.</summary>
    public static readonly TimeSpan CheckEvery = TimeSpan.FromSeconds(10);
    /// <summary>Events end and scores change without a new revision, so a file is never used for longer than this.</summary>
    public static readonly TimeSpan RebuildEvery = TimeSpan.FromMinutes(5);
    // While one request looks for changes the others keep the current file, unless it is older than this.
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(20);
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    private sealed record Saved(EventFile File, KnownEvent[] Events, DateTimeOffset BuiltAt, DateTimeOffset ConfirmedAt);
    private sealed class Entry
    {
        public readonly SemaphoreSlim Gate = new(1);
        public volatile Saved? Current;
    }

    private readonly Entry list = new();
    private readonly Dictionary<string, (Area Area, Place[] Places, Entry Entry)> areas = catalog.Areas.ToDictionary(
        area => area.Key, area => (area, area.Places.Select(name => Place.Find(name, catalog) ??
            throw new InvalidDataException($"{area.Name} names an unknown place, {name}.")).ToArray(), new Entry()));

    public Task<EventFile> Areas(IListings listings, CancellationToken token) =>
        Read(list, listings, (events, now) =>
        {
            var open = events.Where(e => e.Open(now)).CountBy(e => (e.Item.Latitude, e.Item.Longitude)).ToArray();
            return Task.FromResult<object>(catalog.Areas.Select(area =>
            {
                var near = Near(areas[area.Key].Places);
                return new { area.Key, area.Name, Count = open.Where(p => near(p.Key)).Sum(p => p.Value) };
            }).Where(area => area.Count > 0).ToArray());
        }, token);

    /// <summary>Null when no area has this key.</summary>
    public async Task<EventFile?> Find(string key, IListings listings, IScores scores, CancellationToken token)
    {
        if (!areas.TryGetValue(key, out var found)) return null;
        return await Read(found.Entry, listings, async (events, now) =>
        {
            var near = Near(found.Places);
            var here = events.Where(e => e.Open(now) && near((e.Item.Latitude, e.Item.Longitude)))
                .OrderBy(e => e.Item.Start).ThenBy(e => e.Item.Title, StringComparer.Ordinal)
                .Select(e => (e.Item, e.CheckedAt, Id: Verification.EventId(e.Item))).ToArray();
            var known = await scores.Read(here.Select(e => e.Id), token);
            var zone = TimeZoneInfo.FindSystemTimeZoneById(found.Area.Zone);
            DateTimeOffset Local(DateTimeOffset instant) => TimeZoneInfo.ConvertTime(instant, zone);
            // Every session links to its event page. Keep the ID short for large area downloads.
            object?[] Session(Listing item, string id) => known.GetValueOrDefault(id)?.Number is { } number
                ? [Local(item.Start), item.UnknownEnd ? null : Local(item.End), id[..Verification.ShortId], number]
                : [Local(item.Start), item.UnknownEnd ? null : Local(item.End), id[..Verification.ShortId]];
            return new
            {
                found.Area.Key, found.Area.Name, TimeZone = found.Area.Zone, AsOf = Local(now), Count = here.Length,
                // Sessions of one activity share its title, link, venue and audience.
                Events = here.GroupBy(e => (e.Item.Title, e.Item.Venue, e.Item.Url, e.Item.Price, e.Item.Category, e.Item.Audience,
                    e.Item.Provider, e.Item.MinAge, e.Item.MaxAge, e.CheckedAt, Interests: string.Join('\n', e.Item.Interests),
                    Check: Doubtful(e.Item)))
                    .Select(group => new
                    {
                        group.Key.Title, group.Key.Venue, group.Key.Url, group.Key.Price, group.Key.Category, group.First().Item.Interests,
                        group.Key.Audience, group.Key.Provider, group.Key.MinAge, group.Key.MaxAge, CheckedAt = Local(group.Key.CheckedAt),
                        group.Key.Check,
                        Times = group.Select(e => Session(e.Item, e.Id))
                    })
            };
        }, token);
    }

    // What a visitor should check before going (L2-062): the sources disagree, or a holiday may close the venue.
    private static string? Doubtful(Listing item) =>
        item.StartConflict != null ? "start time" : item.HoursUncertain ? "opening hours" : null;

    // Many events share a venue, so measure each position once.
    private static Func<(double Latitude, double Longitude), bool> Near(Place[] places)
    {
        var measured = new Dictionary<(double, double), bool>();
        return at =>
        {
            if (!measured.TryGetValue(at, out var near))
                measured[at] = near = places.Any(place => place.KilometresTo(at.Latitude, at.Longitude) <= Area.Kilometres);
            return near;
        };
    }

    private async Task<EventFile> Read(Entry entry, IListings listings, Func<KnownEvent[], DateTimeOffset, Task<object>> build,
        CancellationToken token)
    {
        if (entry.Current is { } ready)
        {
            var age = clock.GetUtcNow() - ready.ConfirmedAt;
            if (age < CheckEvery) return ready.File;
            if (!await entry.Gate.WaitAsync(0, token))
            {
                if (age < Patience) return ready.File;
                await entry.Gate.WaitAsync(token);
            }
        }
        else await entry.Gate.WaitAsync(token);
        try
        {
            var now = clock.GetUtcNow();
            var saved = entry.Current;
            if (saved != null && now - saved.ConfirmedAt < CheckEvery) return saved.File;
            try
            {
                // The store returns the same array until something changes.
                var events = await listings.Upcoming(token);
                if (saved != null && ReferenceEquals(saved.Events, events) && now - saved.BuiltAt < RebuildEvery)
                {
                    entry.Current = saved with { ConfirmedAt = now };
                    return saved.File;
                }
                var bytes = JsonSerializer.SerializeToUtf8Bytes(await build(events, now), Json);
                var file = new EventFile(bytes, Compress(bytes), Convert.ToHexString(SHA256.HashData(bytes)));
                entry.Current = new(file, events, now, now);
                return file;
            }
            catch (Exception) when (saved != null && !token.IsCancellationRequested)
            {
                // A database failure leaves the last events in use. The next check tries again.
                entry.Current = saved with { ConfirmedAt = now };
                return saved.File;
            }
        }
        finally
        {
            entry.Gate.Release();
        }
    }

    private static byte[] Compress(byte[] bytes)
    {
        using var result = new MemoryStream();
        using (var gzip = new GZipStream(result, CompressionLevel.Optimal)) gzip.Write(bytes);
        return result.ToArray();
    }

    public void Dispose()
    {
        list.Gate.Dispose();
        foreach (var (_, _, entry) in areas.Values) entry.Gate.Dispose();
    }
}
