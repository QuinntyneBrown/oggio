using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;

namespace Oggio.Infrastructure.Scores;

public sealed record EngineResult(int? Number, Evidence[] Evidence, Factor[] Factors,
    string? Model, string? Prompt, DateTimeOffset At);

public sealed record ScoreState(EngineResult Engine, int? Override = null)
{
    [JsonIgnore] public int? Live => Override ?? Engine.Number;
    [JsonIgnore] public Guid Version { get; init; }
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

    public async Task Save(string id, ScoreState state, CancellationToken token)
    {
        var row = new ScoreRow { Id = id, Data = JsonSerializer.Serialize(state), Version = Guid.NewGuid() };
        var entry = state.Version == Guid.Empty ? db.EventScores.Add(row) : db.EventScores.Update(row);
        if (state.Version != Guid.Empty) entry.Property(r => r.Version).OriginalValue = state.Version;
        try { await db.SaveChangesAsync(token); }
        finally { entry.State = EntityState.Detached; }
    }
}
