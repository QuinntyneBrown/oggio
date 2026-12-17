using Oggio.Application;
using Oggio.Application.Discovery;
using Oggio.Domain;

namespace Oggio.Infrastructure.Discovery;

// Only public snapshots are shared. Check small revisions on demand and read the full JSON
// only for changed sources. A removed or unapproved source must disappear on deployment.
public sealed class PublicEventIndex(TimeProvider clock, Registry registry, bool refreshingLocally = false) : IDisposable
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
    private EventInventory inventory = new([], []);
    /// <summary>How long the snapshots are used before the next look for a changed revision.</summary>
    public static readonly TimeSpan CheckEvery = TimeSpan.FromSeconds(30);
    private DateTimeOffset expires;
    private DateTimeOffset nextExpiry;
    private readonly DateTimeOffset startupEnds = clock.GetUtcNow().AddMinutes(2);
    private volatile bool missing;
    private int invalidated;

    private readonly HashSet<string> detailed = registry.Sources.Where(s => s.DetailPath != null)
        .Select(s => FeedStore.Id(s.Url.AbsoluteUri)).ToHashSet(StringComparer.Ordinal);
    // A linked source recommends an imported listing only with evidence from its page.
    private FeedSnapshot WithEvidence(FeedSnapshot feed) => feed.Imported && detailed.Contains(FeedStore.Id(feed.Source))
        ? feed with { Listings = feed.Listings.Where(item => item.DetailCheckedAt != null).ToArray() } : feed;

    public void Invalidate() => Interlocked.Exchange(ref invalidated, 1);

    public bool AwaitingSources => refreshingLocally && missing && clock.GetUtcNow() < startupEnds;

    internal static Listing[] Merge(Registry registry, IEnumerable<FeedSnapshot> feeds, DateTimeOffset now) =>
        Join(registry, Verification.Merge(feeds, now));

    private static Listing[] Join(Registry registry, Listing[] listings) =>
        LibraryAdapter.AttachNotices(CentreAdapter.JoinDirectory(registry, listings));

    private static KnownEvent[] Upcoming(Registry registry, FeedSnapshot[] feeds, DateTimeOffset now)
    {
        var known = Verification.Upcoming(feeds, now);
        var checks = known.ToDictionary(e => Verification.Key(e.Item), e => e.CheckedAt);
        return [.. Join(registry, [.. known.Select(e => e.Item)]).Select(item => new KnownEvent(item, checks[Verification.Key(item)]))];
    }

    public async Task<Listing[]> Read(
        Func<CancellationToken, Task<Dictionary<string, DateTimeOffset?>>> revisions,
        Func<string[], CancellationToken, Task<FeedSnapshot[]>> load, CancellationToken token) =>
        (await ReadInventory(revisions, load, token)).Listings;

    public Task<EventInventory> ReadInventory(
        Func<CancellationToken, Task<Dictionary<string, DateTimeOffset?>>> revisions,
        Func<string[], CancellationToken, Task<FeedSnapshot[]>> load, CancellationToken token,
        Func<CancellationToken, Task<Source[]>>? managed = null) => ReadInventory(
            async cancellation => (await revisions(cancellation)).ToDictionary(p => p.Key, p => p.Value?.ToString("O")),
            load, token, managed);

    /// <summary>A revision changes whenever its source does. A source without one is loaded on every check.</summary>
    public async Task<EventInventory> ReadInventory(
        Func<CancellationToken, Task<Dictionary<string, string?>>> revisions,
        Func<string[], CancellationToken, Task<FeedSnapshot[]>> load, CancellationToken token,
        Func<CancellationToken, Task<Source[]>>? managed = null,
        Func<CancellationToken, Task<(string Key, string Url)[]>>? granted = null)
    {
        await gate.WaitAsync(token);
        try
        {
            if (Interlocked.Exchange(ref invalidated, 0) == 0 && clock.GetUtcNow() < expires) return inventory;
            var versions = await revisions(token);
            var allowed = managed == null ? approved : approved.Concat((await managed(token))
                .Where(s => !registry.Sources.Any(b => b.Url == s.Url || b.Formerly == s.Url))
                .Select(s => new KeyValuePair<string, string>(FeedStore.Id(s.Url.AbsoluteUri), s.Url.AbsoluteUri)))
                .DistinctBy(p => p.Key).ToDictionary();
            // Local sources an operator may publish by import. Reading them registers no crawler.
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
                if (!allowed.ContainsKey(key)) continue;
                if (version != null && snapshots.TryGetValue(key, out var saved) && saved.Token == version)
                    current.Add(key, saved);
                else changed.Add(key);
            }
            var different = changed.Count > 0 || current.Count != snapshots.Count;
            if (different || nextExpiry <= now)
            {
                if (changed.Count > 0)
                {
                    foreach (var blocks in (await load(changed.ToArray(), token)).GroupBy(s => FeedStore.Id(s.Source)))
                        if (changed.Contains(blocks.Key))
                            current[blocks.Key] = (versions[blocks.Key], blocks.Where(s => allowed[blocks.Key] == s.Source).ToArray());
                    // Remember an empty or unreadable source too, so that it is not loaded again until it changes.
                    foreach (var key in changed) current.TryAdd(key, (versions[key], []));
                }
                now = clock.GetUtcNow();
                var feeds = current.Values.SelectMany(source => source.Blocks).ToArray();
                var listings = Merge(registry, feeds.Select(WithEvidence), now);
                var pending = feeds.Where(s => Verification.Fresh(s.CheckedAt, now) &&
                        Verification.Fresh(s.AsOf(), now) && s.Details?.PendingAudience != null)
                    .SelectMany(s => s.Details!.PendingAudience!.Where(p => s.Details.Fresh(new Uri(p.Url), now)))
                    .Distinct().ToArray();
                var changedAt = now;
                inventory = new(listings, pending)
                {
                    Pages = different ? new(() => Upcoming(registry, feeds, changedAt.AddDays(-31))
                        .Concat(feeds.SelectMany(feed => feed.Retired ?? []))
                        .DistinctBy(x => Verification.Key(x.Item)).ToArray()) : inventory.Pages,
                    Upcoming = different ? new(() => Upcoming(registry, feeds, changedAt)) : inventory.Upcoming
                };
                nextExpiry = feeds.Select(s => s.AsOf())
                    .Concat(feeds.Where(s => s.Details != null).SelectMany(s => s.Details!.Attempts.Values))
                    .Select(at => at.Add(Verification.MaxAge))
                    // The job's clock can run ahead of this one. Its check counts once that time arrives.
                    .Concat(feeds.Select(s => s.CheckedAt))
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
            missing = current.Values.Count(s => s.Blocks.Any(b => Verification.Fresh(b.CheckedAt, now))) < allowed.Count;
            var refresh = AwaitingSources ? now.AddSeconds(10) : now.Add(CheckEvery);
            expires = refresh < nextExpiry ? refresh : nextExpiry;
            return inventory;
        }
        finally
        {
            gate.Release();
        }
    }

    public void Dispose() => gate.Dispose();
}
