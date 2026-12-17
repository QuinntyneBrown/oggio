using Oggio.Infrastructure;
using System.Collections.Concurrent;
using Microsoft.EntityFrameworkCore;
using Oggio.Application.Discovery;
using Oggio.Domain;
using Oggio.Infrastructure.Scores;

namespace Oggio.Api;

public sealed record ListedScore(int? Number, bool Overridden, int? Proposed);
public sealed record ScoreFactor(string Label, int Weight, int? Rating, decimal? Contribution, string? Reason);
public sealed record ScorePage(AdminEvent Event, int? Number, int? EngineNumber, bool Overridden, ScoreNote? Note,
    int? Proposed, int Sources, DateTimeOffset? ScoredAt, ScoreFactor[] Factors, ScoreEntry[] History,
    string? Cause, Guid Version);
public sealed record Rescored(string Outcome, ScorePage Page);

// One re-score at a time for each event, and ten a minute for each admin. Model calls cost money.
public sealed class RescoreLimits(TimeProvider clock)
{
    private readonly ConcurrentDictionary<string, bool> running = new();
    private readonly ConcurrentDictionary<string, Queue<DateTimeOffset>> recent = new();

    public IDisposable? Enter(string admin, string eventId)
    {
        var calls = recent.GetOrAdd(admin, _ => new());
        lock (calls)
        {
            var now = clock.GetUtcNow();
            while (calls.TryPeek(out var at) && now - at >= TimeSpan.FromMinutes(1)) calls.Dequeue();
            if (calls.Count >= 10 || !running.TryAdd(eventId, true)) return null;
            calls.Enqueue(now);
        }
        return new Release(() => running.TryRemove(eventId, out _));
    }

    private sealed class Release(Action done) : IDisposable
    {
        public void Dispose() => done();
    }
}

public sealed class AdminScores(ScoreStore store, IFetcher fetcher, IServiceProvider services,
    IConfiguration config, TimeProvider clock, ILoggerFactory loggers)
{
    public static ListedScore Listed(ScoreState state) => new(state.Live, state.Override != null, state.Proposed);

    public async Task<ScorePage> Page(AdminEvent item, CancellationToken token)
    {
        var state = await store.Read(item.Id, token);
        var engine = state?.Engine;
        var factors = EventScore.Factors.Select((factor, i) =>
        {
            var rated = engine?.Factors.Length > i ? engine.Factors[i] : null;
            return new ScoreFactor(factor.Label, factor.Weight, rated?.Rating,
                rated == null ? null : rated.Rating * factor.Weight / 100m, rated?.Reason);
        }).ToArray();
        return new(item, state?.Live, engine?.Number, state?.Override != null, state?.Note, state?.Proposed,
            engine?.Evidence.Length ?? 0, state?.ScoredAt ?? engine?.At, factors,
            [.. (state?.History ?? []).Reverse()], Cause(state), state?.Version ?? Guid.Empty);
    }

    // The held result's reason for the factor that moved the total most.
    private static string? Cause(ScoreState? state) => state?.Held is not { } held ||
        held.Factors.Length != EventScore.Factors.Count || state.Engine.Factors.Length != held.Factors.Length
            ? null
            : held.Factors.Select((factor, i) => (factor.Reason,
                    Weight: Math.Abs(factor.Rating - state.Engine.Factors[i].Rating) * EventScore.Factors[i].Weight))
                .MaxBy(change => change.Weight).Reason;

    // A decision applies to the score the admin saw. Anything newer is a conflict (L2-069).
    public async Task<ScorePage> Decide(AdminEvent item, Guid version,
        Func<ScoreState, DateTimeOffset, ScoreState> change, CancellationToken token)
    {
        var now = clock.GetUtcNow();
        var state = await store.Read(item.Id, token);
        if ((state?.Version ?? Guid.Empty) != version) throw new DbUpdateConcurrencyException();
        state ??= new(new EngineResult(null, [], [], null, null, now));
        await store.Save(item.Id, change(state, now), token);
        return await Page(item, token);
    }

    // Null means nothing was stored: the live score stays as it was.
    public async Task<Rescored?> Rescore(AdminEvent item, CancellationToken token)
    {
        var feeds = config.GetSection("Scoring:Feeds").Get<ScoreFeed[]>() ?? [];
        var rater = services.GetService<FactorRater>();
        if (rater == null || !feeds.Any(f => f.Permitted)) return null;
        var before = await store.Read(item.Id, token);
        using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(30), clock);
        using var budget = CancellationTokenSource.CreateLinkedTokenSource(token, deadline.Token);
        var log = loggers.CreateLogger<ScoreRun>();
        try
        {
            var evidence = await new ScoreEvidence(fetcher, clock).Read(feeds, [item.Id], budget.Token);
            var result = await new ScoreRun(store, rater, clock, log).Run(evidence, budget.Token);
            if (result.Failed > 0) return null;
        }
        catch (Exception error) when (!token.IsCancellationRequested)
        {
            // The publisher's text stays out of the log.
            log.LogWarning("Re-score failed: {Kind}.", error.GetType().Name);
            return null;
        }
        var page = await Page(item, token);
        var outcome = page.Proposed != null && page.Proposed != before?.Proposed ? "held"
            : page.Number == before?.Live ? "unchanged" : "scored";
        return new(outcome, page);
    }
}
