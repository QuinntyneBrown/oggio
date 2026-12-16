using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Oggio.Domain;

namespace Oggio.Infrastructure.Scores;

// Scored means a published number changed or first appeared. New has too few sources for one.
public sealed record ScoreSummary(int Scored, int New, int Failed, int Calls, int Held = 0, int Unchanged = 0);

// The model calls a month may make before a run only reads events with new evidence (L2-134).
public sealed record ScoreBudget(int MonthlyCalls);

public sealed class ScoreRun(ScoreStore store, FactorRater rater, TimeProvider clock, ILogger<ScoreRun> logger,
    ScoreBudget? budget = null)
{
    private const int AtOnce = 4;

    // `stop` ends the model calls when the job's time is up. What was already rated is still saved.
    public async Task<ScoreSummary> Run(Dictionary<string, Evidence[]> events, CancellationToken token,
        CancellationToken stop = default)
    {
        var calls = rater.Calls;
        var month = clock.GetUtcNow().ToString("yyyy-MM", System.Globalization.CultureInfo.InvariantCulture);
        var capped = budget != null && await store.Calls(month, token) >= budget.MonthlyCalls;
        if (capped) logger.LogWarning("Monthly model budget reached. Scoring only events with new evidence.");

        int scored = 0, pending = 0, failed = 0, held = 0, unchanged = 0;
        var queue = new List<(string Id, Evidence[] Evidence, ScoreState? Prior)>();
        foreach (var (id, evidence) in events)
        {
            var prior = await store.Read(id, token);
            if (capped && prior != null && SameFacts(prior.Held ?? prior.Engine, evidence)) unchanged++;
            else queue.Add((id, evidence, prior));
        }

        using var ended = CancellationTokenSource.CreateLinkedTokenSource(token, stop);
        using var turns = new SemaphoreSlim(AtOnce);
        // The longest unread go first, so a run that runs out of time does not starve them next time.
        var rated = queue.OrderBy(x => x.Prior?.ScoredAt ?? DateTimeOffset.MinValue)
            .Select(async item => (item.Id, item.Evidence, item.Prior, Factors: await Rate(item.Evidence)))
            .ToArray();

        foreach (var waiting in rated)
        {
            var (id, evidence, prior, factors) = await waiting;
            token.ThrowIfCancellationRequested();
            if (factors == null)
            {
                logger.LogWarning("Event rating unavailable or invalid. Previous score retained.");
                failed++;
                continue;
            }

            var enough = factors.Length > 0;
            var number = enough ? EventScore.Compute(evidence.Length, factors.Select(f => f.Rating).ToArray()) : null;
            var engine = new EngineResult(number, evidence, factors, enough ? rater.Model : null,
                enough ? FactorRater.PromptVersion : null, clock.GetUtcNow());
            var next = prior == null ? ScoreState.First(engine) : prior.Rescored(engine);
            try
            {
                await store.Save(id, next, token);
                if (!enough) pending++;
                else if (next.Held != null) held++;
                else if (prior != null && prior.Live == next.Live) unchanged++;
                else scored++;
            }
            catch (DbUpdateConcurrencyException)
            {
                logger.LogWarning("Concurrent score update retained.");
                failed++;
            }
        }

        var made = rater.Calls - calls;
        await store.AddCalls(month, made, token);
        // Counts alone: no source text or reasons (L2-103).
        logger.LogInformation("Score run: {Scored} scored, {Held} held, {Unchanged} unchanged, {Failed} failed, " +
            "{Calls} model calls.", scored, held, unchanged, failed, made);
        return new(scored, pending, failed, made, held, unchanged);

        // Too few sources need no model. Null means the rating failed or time ran out.
        async Task<Factor[]?> Rate(Evidence[] evidence)
        {
            if (evidence.Length < EventScore.MinimumSources) return [];
            try
            {
                await turns.WaitAsync(ended.Token);
                try { return await rater.Rate(evidence, ended.Token); }
                finally { turns.Release(); }
            }
            catch (OperationCanceledException) when (!token.IsCancellationRequested) { return null; }
        }
    }

    // Reading the same facts again, at a later time, is not new evidence.
    private static bool SameFacts(EngineResult engine, Evidence[] evidence) =>
        engine.Evidence.Select(e => e.Fact).Order(StringComparer.Ordinal)
            .SequenceEqual(evidence.Select(e => e.Fact).Order(StringComparer.Ordinal));
}
