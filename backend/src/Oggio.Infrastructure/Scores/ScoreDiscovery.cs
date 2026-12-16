using Oggio.Application;
using Oggio.Domain;

namespace Oggio.Infrastructure.Scores;

public sealed class ScoreDiscovery(IListings listings, ScoreEvidence reader, ScoreRun run, TimeProvider clock)
{
    public async Task<ScoreSummary> Refresh(ScoreFeed[] feeds, CancellationToken token,
        CancellationToken stop = default)
    {
        if (!feeds.Any(f => f.Permitted))
            throw new InvalidOperationException("No licensed score feeds configured.");
        var now = clock.GetUtcNow();
        var ids = (await listings.Read(token)).Where(e => e.End > now).Select(Verification.EventId).Distinct().ToArray();
        if (ids.Length == 0) return new(0, 0, 0, 0);
        var evidence = await reader.Read(feeds, ids, token);
        return await run.Run(evidence, token, stop);
    }
}
