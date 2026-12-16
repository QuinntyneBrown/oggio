using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;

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

    [JsonIgnore] public int? Live => Override ?? Engine.Number;
    [JsonIgnore] public int? Proposed => Held?.Number ??
        (Override is int chosen && Engine.Number is int engine && Moved(chosen, engine) ? engine : null);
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
            History = [.. history]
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

public sealed class ScoreStore(FamilyDb db)
{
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
