namespace Oggio.Application.Discovery;

// A cloud replica has 480 seconds including startup and shutdown. Leave time to
// close the database, flush logs and stop the host, even if a publisher stalls.
public static class CalendarPass
{
    public static readonly TimeSpan Budget = TimeSpan.FromSeconds(440);

    public static async Task<bool> Run(IEnumerable<Source> sources, TimeProvider clock,
        Func<Source, CancellationToken, Task> refresh, CancellationToken stopping)
    {
        using var limit = new CancellationTokenSource(Budget, clock);
        using var pass = CancellationTokenSource.CreateLinkedTokenSource(stopping, limit.Token);
        var options = new ParallelOptions { MaxDegreeOfParallelism = 4, CancellationToken = pass.Token };
        // Start the longer per-host queues first. Never overlap pages, categories
        // or conditional requests to a single publisher.
        var hosts = sources.GroupBy(s => s.Url.Host).OrderByDescending(group => group.Count());
        try
        {
            await Parallel.ForEachAsync(hosts, options, async (group, cancellation) =>
            {
                foreach (var source in group)
                {
                    cancellation.ThrowIfCancellationRequested();
                    await refresh(source, cancellation);
                }
            });
            return !limit.IsCancellationRequested;
        }
        catch (OperationCanceledException) when (limit.IsCancellationRequested && !stopping.IsCancellationRequested)
        {
            return false;
        }
    }
}
