using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using Oggio.Application;
using Oggio.Domain;

namespace Oggio.Infrastructure.Scores;

public sealed record EngineResult(int? Number, Evidence[] Evidence, Factor[] Factors,
    string? Model, string? Prompt, DateTimeOffset At);

public sealed record ScoreNote(string Name, DateTimeOffset At, string Reason);
public sealed record ScoreEntry(string Kind, int? Number, int? From, string? Actor, DateTimeOffset At);

// Engine is the result behind the live engine score. Held is a newer result waiting for an admin.
public sealed record ScoreState(EngineResult Engine, int? Override = null)
{
    public const int Swing = 15;
    public EngineResult? Held { get; init; }
    public ScoreNote? Note { get; init; }
    public DateTimeOffset? ScoredAt { get; init; }
    public ScoreEntry[] History { get; init; } = [];
    // A run found the engine far from the override. A decision clears it.
    public bool Flagged { get; init; }

    [JsonIgnore] public int? Live => Override ?? Engine.Number;
    [JsonIgnore] public int? Proposed => Held?.Number ?? (Flagged ? Engine.Number : null);
    [JsonIgnore] public Guid Version { get; init; }

    public static ScoreState First(EngineResult engine) => new(engine)
    {
        ScoredAt = engine.At,
        History = [new(engine.Number == null ? "scored" : "first", engine.Number, null, null, engine.At)]
    };

    public ScoreState Rescored(EngineResult next)
    {
        // A first number, and anything beneath an override, needs no decision before it is stored.
        var hold = Override == null && Engine.Number is int live && next.Number is int number && Moved(live, number);
        List<ScoreEntry> history = [.. History];
        if (hold) history.Add(new("held", next.Number, Engine.Number, null, next.At));
        else
        {
            if (Held != null) history.Add(new("cleared", next.Number, Held.Number, null, next.At));
            history.Add(new("scored", next.Number, null, null, next.At));
        }
        return this with
        {
            Engine = hold ? Engine : next,
            Held = hold ? next : null,
            ScoredAt = next.At,
            History = [.. history],
            Flagged = Override is int chosen && next.Number is int result && Moved(chosen, result)
        };
    }

    // The engine's newest result goes beneath the override, so a revert returns to it.
    public ScoreState Overridden(int number, string reason, string admin, DateTimeOffset at) => this with
    {
        Override = number,
        Note = new(admin, at, reason),
        Engine = Held ?? Engine,
        Held = null,
        Flagged = false,
        History = [.. History, new("override", number, Live, admin, at)]
    };

    public ScoreState Reverted(string admin, DateTimeOffset at) => Override == null
        ? throw new ArgumentException("This score has no override.")
        : this with
        {
            Override = null,
            Note = null,
            Held = null,
            Flagged = false,
            History = [.. History, new("revert", Engine.Number, Override, admin, at)]
        };

    public ScoreState Accepted(string admin, DateTimeOffset at)
    {
        if (Proposed == null) throw new ArgumentException("There is no change to accept.");
        return this with
        {
            Engine = Held ?? Engine,
            Override = null,
            Note = null,
            Held = null,
            Flagged = false,
            History = [.. History, new("accepted", Proposed, Live, admin, at)]
        };
    }

    private static bool Moved(int from, int to) => Math.Abs(to - from) >= Swing;
}

public sealed class ScoreRow
{
    public required string Id { get; set; }
    public required string Data { get; set; }
    public Guid Version { get; set; }
}

public sealed class ScoreStore(FamilyDb db) : IScores
{
    public async Task<IReadOnlyDictionary<string, PublicScore>> Read(IEnumerable<string> eventIds, CancellationToken token)
    {
        var ids = eventIds.Distinct().ToArray();
        var rows = await db.EventScores.AsNoTracking().Where(r => ids.Contains(r.Id)).ToListAsync(token);
        return rows.ToDictionary(r => r.Id, r =>
        {
            var state = JsonSerializer.Deserialize<ScoreState>(r.Data)!;
            return new PublicScore(state.Live, state.Override == null ? null : state.Note?.Reason);
        });
    }

    public async Task<ScoreBreakdown> Breakdown(string eventId, CancellationToken token)
    {
        if (await Read(eventId, token) is not { } state) return new(null, 0, null, null, []);
        var factors = state.Live == null ? [] : state.Engine.Factors.Select((factor, i) =>
            new BreakdownFactor(EventScore.Factors[i].Label, EventScore.Factors[i].Weight, factor.Rating, factor.Reason));
        return new(state.Live, state.Engine.Evidence.Length, state.ScoredAt ?? state.Engine.At,
            state.Override == null ? null : state.Note?.Reason, [.. factors]);
    }

    public async Task<ScoreState?> Read(string id, CancellationToken token)
    {
        var row = await db.EventScores.AsNoTracking().SingleOrDefaultAsync(r => r.Id == id, token);
        return row == null ? null : JsonSerializer.Deserialize<ScoreState>(row.Data)! with { Version = row.Version };
    }

    public async Task<Dictionary<string, ScoreState>> ReadAll(CancellationToken token) =>
        (await db.EventScores.AsNoTracking().ToListAsync(token))
            .ToDictionary(r => r.Id, r => JsonSerializer.Deserialize<ScoreState>(r.Data)! with { Version = r.Version });

    public async Task Save(string id, ScoreState state, CancellationToken token)
    {
        var row = new ScoreRow { Id = id, Data = JsonSerializer.Serialize(state), Version = Guid.NewGuid() };
        var entry = state.Version == Guid.Empty ? db.EventScores.Add(row) : db.EventScores.Update(row);
        if (state.Version != Guid.Empty) entry.Property(r => r.Version).OriginalValue = state.Version;
        try { await db.SaveChangesAsync(token); }
        finally { entry.State = EntityState.Detached; }
    }
}
