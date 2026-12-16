namespace Oggio.Application.Discovery;

// A cloud replica has 480 seconds including startup and shutdown. Leave time to
// close the database, flush logs and stop the host, even if a publisher stalls.
public static class CalendarPass
{
    public static readonly TimeSpan Budget = TimeSpan.FromSeconds(440);
    public const int SchemaPageLimit = 8;
    internal const int WindowLimit = 12;
    // With twelve list pages this keeps one host under 330 s of pauses.
    internal const int PatternLimit = 20;

    internal static int DetailLimit(Source source) => source switch
    {
        { Format: "local-season" } => 1,
        { Format: "local-month" } => 4,
        { Format: "local-accordion" } => 2,
        { Series.FeaturedClasses: true } => 2,
        _ => DetailCache.RequestLimit
    };

    // A single index may require many more host pauses than several small
    // feeds. Estimate a first run without network requests or database reads.
    // This orders the queues only. Cursors, due dates and publisher delays
    // still determine which requests are made and when.
    private static int ExpectedRequests(Source source)
    {
        // A cursor feed usually completes on its first page, even though
        // the offline upper bound must allow for all remaining pages.
        if (!source.Approved) return 0;
        return source.Format is "shared-events" or "local-kakiout" ? 1 :
            CalendarEstimate.Pages(source, null).Sum(p => p.Count);
    }

    public static async Task<bool> Run(IEnumerable<Source> sources, TimeProvider clock,
        Func<Source, CancellationToken, Task> refresh, CancellationToken stopping)
    {
        using var limit = new CancellationTokenSource(Budget, clock);
        using var pass = CancellationTokenSource.CreateLinkedTokenSource(stopping, limit.Token);
        var options = new ParallelOptions { MaxDegreeOfParallelism = 4, CancellationToken = pass.Token };
        // Start the longer per-host queues first. Never overlap pages, categories
        // or conditional requests to a single publisher.
        var hosts = sources.GroupBy(s => s.Url.IdnHost, StringComparer.OrdinalIgnoreCase)
            .OrderByDescending(group => group.Sum(ExpectedRequests));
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
