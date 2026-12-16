using System.Text.Json;
using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Oggio.Application;
using Oggio.Application.Discovery;
using Oggio.Domain;
namespace Oggio.Infrastructure.Discovery;

public sealed class FeedStore(FamilyDb db, PublicCalendarIndex index) : IFeedStore, IListings
{
    private static readonly JsonSerializerOptions ReadOptions = new()
    {
        RespectNullableAnnotations = true,
        RespectRequiredConstructorParameters = true
    };

    private static FeedSnapshot? Decode(FeedRow row)
    {
        try
        {
            var snapshot = JsonSerializer.Deserialize<FeedSnapshot>(row.Data, ReadOptions);
            return snapshot is { Source.Length: > 0, Listings: not null } && Id(snapshot.Source) == row.Id &&
                (snapshot.Details?.PendingAudience is not { } pending ||
                    pending.Length <= DetailChecks.MaxPending && snapshot.Details.MissingAudiences > 0 &&
                    Uri.TryCreate(snapshot.Source, UriKind.Absolute, out var source) &&
                    pending.All(p => p is { Title.Length: > 0 and <= 240, Venue.Length: > 0 and <= 240 } &&
                        p.Start >= snapshot.CheckedAt && p.Start - snapshot.CheckedAt < TimeSpan.FromDays(30) &&
                        p.End > p.Start && p.End - p.Start <= TimeSpan.FromDays(1) && Facts.PublicLink(p.Url) &&
                        source.IdnHost == new Uri(p.Url).IdnHost)) &&
                (snapshot.Details?.Hours is not { } hours || hours.CheckedAt <= snapshot.CheckedAt &&
                    hours.Closures.All(c => c is { Venue.Length: > 0 and <= 240 } &&
                        (c.Until == null || c.From < c.Until))) &&
                snapshot.Listings.All(item => item is { Title.Length: > 0 and <= 240, Venue.Length: > 0 and <= 240 } &&
                    item.PublisherVenue is null or { Length: > 0 and <= 240 } &&
                    (item.RegisterBy == null || item.RegisterBy <= item.Start) &&
                    (item.OrganizerUrl == null || Facts.PublicLink(item.OrganizerUrl)) &&
                    (item.Corroboration == null || item.Corroboration.PublisherTitle.Length is > 0 and <= 240 &&
                        Facts.PublicLink(item.Corroboration.Page)) &&
                    (item.TicketQuote is not { } cost || cost.Minimum > 0 &&
                        (cost.Maximum == null || cost.Maximum >= cost.Minimum) &&
                        cost.Extras is null or { Length: > 0 and <= 160 }) &&
                    item.End > item.Start && item.End - item.Start <= TimeSpan.FromDays(1) &&
                    item.Latitude is >= -90 and <= 90 && item.Longitude is >= -180 and <= 180 &&
                    item.MinAge >= 0 && item.MaxAge >= item.MinAge && item.MaxAge <= 120 && item.Price is not < 0 &&
                    Facts.PublicLink(item.Url) && item.Interests.All(term => term != null)) &&
                (row.CheckedAt == null || row.CheckedAt == snapshot.CheckedAt) ? snapshot : null;
        }
        catch (JsonException)
        {
            // Isolate an unreadable snapshot. The job will re-fetch it without conditional headers.
            return null;
        }
    }
    // SQL Server's indexed key is limited to 450 characters. Retain the full approved URL in the snapshot.
    public static string Id(string url) => url.Length <= 450 ? url : "sha256:" + Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(url)));
    // Snapshots can be many megabytes. SqlClient's asynchronous reader repeats work for every packet of
    // a large text value, which took 41 seconds on a quarter CPU in Azure. Read these rows synchronously.
    private FeedRow? Row(string id, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        return db.Feeds.Find(id);
    }
    public Task<FeedSnapshot?> Find(string url, CancellationToken token)
    {
        if (Row(Id(url), token) is { } row) return Task.FromResult(Decode(row));
        // The refresh job moves to a new release only after the site does. Until it saves this
        // calendar at its new address, the one at the former address is the current one.
        return Task.FromResult(index.Moved.TryGetValue(Id(url), out var moved) &&
            Row(Id(moved.Former), token) is { } former ? Decode(former) is { } saved ? saved with { Source = url } : null : null);
    }
    public async Task<DateTimeOffset?[]> Revisions(string[] urls, CancellationToken token)
    {
        var keys = urls.Select(Id).ToArray();
        var wanted = keys.Concat(keys.Where(index.Moved.ContainsKey).Select(key => Id(index.Moved[key].Former))).ToArray();
        var found = Current(await db.Feeds.AsNoTracking().Where(row => wanted.Contains(row.Id))
            .Select(row => new { row.Id, row.CheckedAt }).ToDictionaryAsync(row => row.Id, row => row.CheckedAt, token));
        return keys.Select(key => found.GetValueOrDefault(key)).ToArray();
    }
    // List a calendar still saved at its former address under its current one.
    private Dictionary<string, DateTimeOffset?> Current(Dictionary<string, DateTimeOffset?> revisions)
    {
        foreach (var (key, moved) in index.Moved)
            if (!revisions.ContainsKey(key) && revisions.TryGetValue(Id(moved.Former), out var time)) revisions[key] = time;
        return revisions;
    }
    public async Task Put(FeedSnapshot snapshot, CancellationToken token)
    {
        var data = JsonSerializer.Serialize(snapshot);
        var id = Id(snapshot.Source);
        var row = Row(id, token);
        if (row == null)
        {
            row = new FeedRow { Id = id, Data = data };
            db.Add(row);
        }
        row.Data = data;
        row.CheckedAt = snapshot.CheckedAt;
        row.Health = JsonSerializer.Serialize(FeedHealth.Success(snapshot, CalendarMonitor.Decode(row.Health)));
        await db.SaveChangesAsync(token);
    }
    public bool IsMerged => true; // PublicCalendarIndex uses Verification.Merge once per revision.
    public bool AwaitingCalendars => index.AwaitingCalendars;
    public async Task<Listing[]> Read(CancellationToken token) => (await ReadInventory(token)).Listings;
    public Task<CalendarInventory> ReadInventory(CancellationToken token) => index.ReadInventory(
        async cancellation => Current(await db.Feeds.AsNoTracking().Select(row => new { row.Id, row.CheckedAt })
            .ToDictionaryAsync(row => row.Id, row => row.CheckedAt, cancellation)),
        (keys, cancellation) =>
        {
            cancellation.ThrowIfCancellationRequested();
            // Decode each row as it arrives instead of holding all the JSON at once.
            var feeds = db.Feeds.AsNoTracking().Where(row => keys.Contains(row.Id)).AsEnumerable()
                .Select(row => (row.Id, Feed: Decode(row))).ToList();
            foreach (var key in keys.Where(key => index.Moved.ContainsKey(key) && feeds.All(row => row.Id != key)))
            {
                var (url, former) = index.Moved[key];
                if (Row(Id(former), cancellation) is { } row && Decode(row) is { } saved)
                    feeds.Add((key, saved with { Source = url }));
            }
            return Task.FromResult(feeds.Select(row => row.Feed).OfType<FeedSnapshot>().ToArray());
        }, token, cancellation => ManagedSources.Active(db, cancellation));
}
