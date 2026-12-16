using Oggio.Application;
using Oggio.Application.Discovery;
using Oggio.Domain;

namespace Oggio.Infrastructure.Discovery;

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
    private Dictionary<string, FeedSnapshot> snapshots = [];
    private CalendarInventory calendar = new([], []);
    private DateTimeOffset expires;
    private DateTimeOffset nextExpiry;
    private readonly DateTimeOffset startupEnds = clock.GetUtcNow().AddMinutes(2);
    private volatile bool missing;
    private int invalidated;

    public void Invalidate() => Interlocked.Exchange(ref invalidated, 1);

    public bool AwaitingCalendars => refreshingLocally && missing && clock.GetUtcNow() < startupEnds;

    internal static Listing[] Merge(Registry registry, IEnumerable<FeedSnapshot> feeds, DateTimeOffset now) =>
        LibraryAdapter.AttachNotices(CentreCalendar.JoinDirectory(registry, Verification.Merge(feeds, now)));

    public async Task<Listing[]> Read(
        Func<CancellationToken, Task<Dictionary<string, DateTimeOffset?>>> revisions,
        Func<string[], CancellationToken, Task<FeedSnapshot[]>> load, CancellationToken token) =>
        (await ReadInventory(revisions, load, token)).Listings;

    public async Task<CalendarInventory> ReadInventory(
        Func<CancellationToken, Task<Dictionary<string, DateTimeOffset?>>> revisions,
        Func<string[], CancellationToken, Task<FeedSnapshot[]>> load, CancellationToken token,
        Func<CancellationToken, Task<Source[]>>? managed = null)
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
            var now = clock.GetUtcNow();
            var current = new Dictionary<string, FeedSnapshot>();
            var changed = new HashSet<string>();
            foreach (var (key, time) in versions)
            {
                if (!allowed.ContainsKey(key) || time is { } at && !Verification.Fresh(at, now)) continue;
                if (snapshots.TryGetValue(key, out var saved) && saved.CheckedAt == time) current.Add(key, saved);
                else changed.Add(key);
            }
            if (changed.Count > 0 || current.Count != snapshots.Count || nextExpiry <= now)
            {
                if (changed.Count > 0)
                {
                    foreach (var snapshot in await load(changed.ToArray(), token))
                    {
                        var key = FeedStore.Id(snapshot.Source);
                        if (changed.Contains(key) && allowed[key] == snapshot.Source && Verification.Fresh(snapshot.CheckedAt, now))
                            current[key] = snapshot;
                    }
                }
                now = clock.GetUtcNow();
                var listings = Merge(registry, current.Values, now);
                var pending = current.Values.Where(s => Verification.Fresh(s.CheckedAt, now) &&
                        Verification.Fresh(s.AsOf(), now) && s.Details?.PendingAudience != null)
                    .SelectMany(s => s.Details!.PendingAudience!.Where(p => s.Details.Fresh(new Uri(p.Url), now)))
                    .Distinct().ToArray();
                calendar = new(listings, pending);
                nextExpiry = current.Values.Select(s => s.AsOf())
                    .Concat(current.Values.Where(s => s.Details != null).SelectMany(s => s.Details!.Attempts.Values))
                    .Select(at => at.Add(Verification.MaxAge))
                    .Concat(current.Values.SelectMany(s => s.Details?.Validators?.Values
                        .Select(v => v?.AudienceUntil).OfType<DateTimeOffset>() ?? []))
                    .Concat(current.Values.SelectMany(s => s.Listings).Where(x => x.VerifiedAt != null &&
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
