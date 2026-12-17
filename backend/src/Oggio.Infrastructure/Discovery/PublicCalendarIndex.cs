using Oggio.Application;
using Oggio.Application.Discovery;
using Oggio.Domain;

namespace Oggio.Infrastructure.Discovery;

/// <summary>
/// What tells the index that a source changed. At is the publisher's check time when the source holds nothing
/// else, so a source that is wholly stale is not loaded. Without a token the source is loaded on every check.
/// </summary>
public sealed record CatalogueRevision(DateTimeOffset? At, string? Token);

// Only public snapshots are shared. Check small revisions on demand and read the full JSON
// only for changed sources. A removed or unapproved source must disappear on deployment.
public sealed class PublicCalendarIndex(TimeProvider clock, Registry registry, bool refreshingLocally = false) : IDisposable
{
    private readonly SemaphoreSlim gate = new(1);
    private readonly Dictionary<string, string> approved = registry.Sources.Where(s => s.Approved)
        .Select(s => s.Url.AbsoluteUri).ToDictionary(FeedStore.Id, StringComparer.Ordinal);
    // A source whose request changed, by its current key, with the address it was saved under before.
    internal IReadOnlyDictionary<string, (string Url, string Former)> Moved { get; } = registry.Sources
        .Where(s => s.Approved && s.Formerly != null)
        .ToDictionary(s => FeedStore.Id(s.Url.AbsoluteUri), s => (s.Url.AbsoluteUri, s.Formerly!.AbsoluteUri), StringComparer.Ordinal);
    // A source holds its publisher snapshot and one snapshot for each imported observation.
    private Dictionary<string, (string? Token, FeedSnapshot[] Blocks)> snapshots = [];
    private CalendarInventory calendar = new([], []);
    private DateTimeOffset expires;
    private DateTimeOffset nextExpiry;
    private readonly DateTimeOffset startupEnds = clock.GetUtcNow().AddMinutes(2);
    private volatile bool missing;
    private int invalidated;

    private readonly HashSet<string> detailed = registry.Sources.Where(s => s.DetailPath != null)
        .Select(s => FeedStore.Id(s.Url.AbsoluteUri)).ToHashSet(StringComparer.Ordinal);
    // A linked calendar publishes a listing only with evidence from its page.
    internal bool RequiresPageEvidence(string key) => detailed.Contains(key);

    public void Invalidate() => Interlocked.Exchange(ref invalidated, 1);

    public bool AwaitingCalendars => refreshingLocally && missing && clock.GetUtcNow() < startupEnds;

    internal static Listing[] Merge(Registry registry, IEnumerable<FeedSnapshot> feeds, DateTimeOffset now) =>
        LibraryAdapter.AttachNotices(CentreCalendar.JoinDirectory(registry, Verification.Merge(feeds, now)));

    public async Task<Listing[]> Read(
        Func<CancellationToken, Task<Dictionary<string, DateTimeOffset?>>> revisions,
        Func<string[], CancellationToken, Task<FeedSnapshot[]>> load, CancellationToken token) =>
        (await ReadInventory(revisions, load, token)).Listings;

    public Task<CalendarInventory> ReadInventory(
        Func<CancellationToken, Task<Dictionary<string, DateTimeOffset?>>> revisions,
        Func<string[], CancellationToken, Task<FeedSnapshot[]>> load, CancellationToken token,
        Func<CancellationToken, Task<Source[]>>? managed = null) => ReadInventory(
            async cancellation => (await revisions(cancellation))
                .ToDictionary(p => p.Key, p => new CatalogueRevision(p.Value, p.Value?.ToString("O"))),
            load, token, managed);

    public async Task<CalendarInventory> ReadInventory(
        Func<CancellationToken, Task<Dictionary<string, CatalogueRevision>>> revisions,
        Func<string[], CancellationToken, Task<FeedSnapshot[]>> load, CancellationToken token,
        Func<CancellationToken, Task<Source[]>>? managed = null,
        Func<CancellationToken, Task<(string Key, string Url)[]>>? granted = null)
    {
        await gate.WaitAsync(token);
        try
        {
            if (Interlocked.Exchange(ref invalidated, 0) == 0 && clock.GetUtcNow() < expires) return calendar;
            var versions = await revisions(token);
            var allowed = managed == null ? approved : approved.Concat((await managed(token))
                .Where(s => !registry.Sources.Any(b => b.Url == s.Url || b.Formerly == s.Url))
                .Select(s => new KeyValuePair<string, string>(FeedStore.Id(s.Url.AbsoluteUri), s.Url.AbsoluteUri)))
                .DistinctBy(p => p.Key).ToDictionary();
            // Local calendars an operator may publish by import. Reading them registers no crawler.
            if (granted != null)
                allowed = allowed.Concat((await granted(token)).Select(g => new KeyValuePair<string, string>(g.Key, g.Url)))
                    .DistinctBy(p => p.Key).ToDictionary();
            // Allowed only once it holds listings, so an empty one is never awaited.
            if (versions.ContainsKey(Verification.AdminSource))
                allowed = allowed.Append(new(Verification.AdminSource, Verification.AdminSource))
                    .DistinctBy(p => p.Key).ToDictionary();
            var now = clock.GetUtcNow();
            var current = new Dictionary<string, (string? Token, FeedSnapshot[] Blocks)>();
            var changed = new HashSet<string>();
            foreach (var (key, version) in versions)
            {
                if (!allowed.ContainsKey(key) || version.At is { } at && !Verification.Fresh(at, now)) continue;
                if (version.Token != null && snapshots.TryGetValue(key, out var saved) && saved.Token == version.Token)
                    current.Add(key, saved);
                else changed.Add(key);
            }
            if (changed.Count > 0 || current.Count != snapshots.Count || nextExpiry <= now)
            {
                if (changed.Count > 0)
                {
                    foreach (var blocks in (await load(changed.ToArray(), token)).GroupBy(s => FeedStore.Id(s.Source)))
                    {
                        var fresh = blocks.Where(s => allowed.GetValueOrDefault(blocks.Key) == s.Source &&
                            Verification.Fresh(s.CheckedAt, now)).ToArray();
                        if (changed.Contains(blocks.Key) && fresh.Length > 0)
                            current[blocks.Key] = (versions[blocks.Key].Token, fresh);
                    }
                }
                now = clock.GetUtcNow();
                var feeds = current.Values.SelectMany(source => source.Blocks).ToArray();
                var listings = Merge(registry, feeds, now);
                var pending = feeds.Where(s => Verification.Fresh(s.CheckedAt, now) &&
                        Verification.Fresh(s.AsOf(), now) && s.Details?.PendingAudience != null)
                    .SelectMany(s => s.Details!.PendingAudience!.Where(p => s.Details.Fresh(new Uri(p.Url), now)))
                    .Distinct().ToArray();
                calendar = new(listings, pending);
                nextExpiry = feeds.Select(s => s.AsOf())
                    .Concat(feeds.Where(s => s.Details != null).SelectMany(s => s.Details!.Attempts.Values))
                    .Select(at => at.Add(Verification.MaxAge))
                    .Concat(feeds.SelectMany(s => s.Details?.Validators?.Values
                        .Select(v => v?.AudienceUntil).OfType<DateTimeOffset>() ?? []))
                    .Concat(feeds.SelectMany(s => s.Listings).SelectMany(x =>
                        new[] { x.DetailCheckedAt?.Add(Verification.MaxAge), x.AudienceUntil }).OfType<DateTimeOffset>())
                    .Concat(feeds.SelectMany(s => s.Listings).Where(x => x.VerifiedAt != null &&
                        x.PublisherUpdatedAt is { } at && Verification.Fresh(at, now))
                        .Select(x => x.PublisherUpdatedAt!.Value.Add(Verification.MaxAge)))
                    .Concat(listings.Select(item => item.RegisterBy).OfType<DateTimeOffset>())
                    .Where(expiry => expiry > now).DefaultIfEmpty(DateTimeOffset.MaxValue).Min();
                snapshots = current;
            }
            missing = current.Count < allowed.Count;
            var refresh = AwaitingCalendars ? now.AddSeconds(10) : now.AddMinutes(2);
            expires = refresh < nextExpiry ? refresh : nextExpiry;
            return calendar;
        }
        finally
        {
            gate.Release();
        }
    }

    public void Dispose() => gate.Dispose();
}
