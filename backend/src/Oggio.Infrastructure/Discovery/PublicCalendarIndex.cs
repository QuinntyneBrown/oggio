using Oggio.Domain;

namespace Oggio.Infrastructure.Discovery;

// The web process reads multi-megabyte public snapshots at most once per refresh interval.
// No household identifier, answer, query, plan or computed recommendation enters this cache.
public sealed class PublicCalendarIndex(TimeProvider clock) : IDisposable
{
    private readonly SemaphoreSlim gate = new(1);
    private Listing[] listings = [];
    private DateTimeOffset expires;

    public async Task<Listing[]> Read(Func<CancellationToken, Task<FeedSnapshot[]>> load, CancellationToken token)
    {
        await gate.WaitAsync(token);
        try
        {
            if (clock.GetUtcNow() < expires) return listings;
            var snapshots = await load(token);
            var now = clock.GetUtcNow();
            listings = Verification.Merge(snapshots, now);
            var refresh = listings.Length == 0 ? now.AddSeconds(10) : now.AddMinutes(2);
            expires = snapshots.Select(s => s.CheckedAt.AddHours(48))
                .Where(at => at > now).Append(refresh).Min();
            return listings;
        }
        finally
        {
            gate.Release();
        }
    }

    public void Dispose() => gate.Dispose();
}
