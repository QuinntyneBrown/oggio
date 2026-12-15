namespace Oggio.Application.Discovery;

// A cloud replica has 480 seconds including startup and shutdown. Leave time to
// close the database, flush logs and stop the host, even if a publisher stalls.
public static class CalendarPass
{
    public static readonly TimeSpan Budget = TimeSpan.FromSeconds(440);
    public const int SchemaPageLimit = 8;

    internal static int DetailLimit(Source source) => source.Format == "local-month" ? 4 : DetailCache.RequestLimit;

    // A single index may require many more host pauses than several small
    // feeds. Estimate a first run without network requests or database reads.
    // This orders the queues only. Cursors, due dates and publisher delays
    // still determine which requests are made and when.
    private static int ExpectedRequests(Source source)
    {
        if (!source.Approved) return 0;
        if (source.DetailPath != null)
            return 1 + DetailLimit(source) + (source.Format == "local-month" ? 1 : 0) +
                (source.DayCards?.AdmissionPages.Length ?? 0) +
                (source.CategoryPath != null ? 1 : 0) + (source.Guide?.Approved == true ? 2 : 0) +
                (source.Series?.Schedule?.Approved == true ? 2 : 0) +
                (source.Series?.Companion?.Approved == true ? CompanionPages.Limit : 0) +
                (source.Notices?.Approved == true ? 2 : 0);
        if (source.AccompaniedTeamGames != null) return 1 + TeamSchedule.SupplementLimit;
        return source.Format switch
        {
            "local-schema" => SchemaPageLimit,
            "local-weekly" => 4,
            "toronto-drop-in" => source.Facilities?.Approved == true ? 4 : 2,
            _ => 1
        };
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
