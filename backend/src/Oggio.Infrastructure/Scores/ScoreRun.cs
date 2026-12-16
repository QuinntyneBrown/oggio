using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Oggio.Domain;

namespace Oggio.Infrastructure.Scores;

public sealed record ScoreSummary(int Scored, int New, int Failed, int Calls);

public sealed class ScoreRun(ScoreStore store, FactorRater rater, TimeProvider clock, ILogger<ScoreRun> logger)
{
    public async Task<ScoreSummary> Run(Dictionary<string, Evidence[]> events, CancellationToken token)
    {
        var calls = rater.Calls;
        int scored = 0, pending = 0, failed = 0;
        foreach (var (id, evidence) in events)
        {
            token.ThrowIfCancellationRequested();
            var prior = await store.Read(id, token);
            var enough = evidence.Length >= EventScore.MinimumSources;
            var factors = enough ? await rater.Rate(evidence, token) : [];
            if (factors == null)
            {
                logger.LogWarning("Event rating unavailable or invalid. Previous score retained.");
                failed++;
                continue;
            }

            var number = enough ? EventScore.Compute(evidence.Length, factors.Select(f => f.Rating).ToArray()) : null;
            var engine = new EngineResult(number, evidence, factors, enough ? rater.Model : null,
                enough ? FactorRater.PromptVersion : null, clock.GetUtcNow());
            try
            {
                await store.Save(id, prior == null ? ScoreState.First(engine) : prior.Rescored(engine), token);
                if (enough) scored++;
                else pending++;
            }
            catch (DbUpdateConcurrencyException)
            {
                logger.LogWarning("Concurrent score update retained.");
                failed++;
            }
        }
        return new(scored, pending, failed, rater.Calls - calls);
    }
}
