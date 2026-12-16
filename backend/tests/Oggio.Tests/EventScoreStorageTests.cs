// Acceptance Test
// Traces to: L2-121, L2-122, L2-123, L2-104
// Description: Store distinct evidence and last-good ratings independently of the live override in a migrated database.
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Oggio.Infrastructure;
using Oggio.Infrastructure.Scores;
using static Oggio.Tests.EventScoreRatingTests;

namespace Oggio.Tests;

public class EventScoreStorageTests
{
    [Fact]
    public async Task NewAtFourThenEngineRunsBeneathOverrideAndPreservesProvenance()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<FamilyDb>().UseSqlite(connection).Options;
        await using var db = new FamilyDb(options);
        await db.Database.MigrateAsync();
        var store = new ScoreStore(db);
        using var model = new Model(_ => Ratings());
        using var http = new HttpClient(model);
        var run = new ScoreRun(store, Rater(http), new Clock(Now), NullLogger<ScoreRun>.Instance);
        await run.Run(new() { ["show"] = Inputs[..4] }, default);
        var first = (await store.Read("show", default))!;
        Assert.Null(first.Live);
        Assert.Empty(first.Engine.Factors);
        Assert.Empty(model.Messages);
        await store.Save("show", first with { Override = 84 }, default);
        Assert.Equal(84, (await store.Read("show", default))!.Live);
        await run.Run(new() { ["show"] = Inputs }, default);

        await using var reopened = new FamilyDb(options);
        var reader = new ScoreStore(reopened);
        var state = (await reader.Read("show", default))!;
        Assert.Equal(84, state.Live);
        Assert.Equal(91, state.Engine.Number);
        Assert.Equal(Inputs, state.Engine.Evidence);
        Assert.Equal("fixture-model", state.Engine.Model);
        Assert.Equal(FactorRater.PromptVersion, state.Engine.Prompt);
        Assert.Equal(Now, state.Engine.At);
        Assert.Equal([94, 96, 88, 90, 70], state.Engine.Factors.Select(f => f.Rating));
        Assert.All(state.Engine.Factors, f => Assert.Equal("Strong for families.", f.Reason));
        Assert.Single(model.Messages);
        await Assert.ThrowsAsync<DbUpdateConcurrencyException>(() => store.Save("show", first, default));
        Assert.Equal(84, (await reader.Read("show", default))!.Live);
    }

    [Fact]
    public async Task TimeoutRejectionAndOutageKeepLastGoodAndDoNotBlockNextEvent()
    {
        await using var db = new FamilyDb(new DbContextOptionsBuilder<FamilyDb>().UseSqlite("Data Source=:memory:").Options);
        await db.Database.OpenConnectionAsync();
        await db.Database.MigrateAsync();
        var store = new ScoreStore(db);
        using var model = new Model(i => i switch
        {
            1 => Ratings(),
            2 => throw new TaskCanceledException(),
            3 => throw new HttpRequestException("secret"),
            <= 6 => Ratings().Replace("94", "150"),
            _ => Ratings()
        });
        using var http = new HttpClient(model);
        var clock = new Clock(Now);
        var run = new ScoreRun(store, Rater(http), clock, NullLogger<ScoreRun>.Instance);
        await run.Run(new() { ["show"] = Inputs }, default);
        var saved = await db.EventScores.AsNoTracking().SingleAsync();
        clock.Advance(TimeSpan.FromDays(1));
        for (var i = 0; i < 3; i++)
        {
            var result = await run.Run(new() { ["show"] = Inputs }, default);
            Assert.Equal(1, result.Failed);
            var after = await db.EventScores.AsNoTracking().SingleAsync();
            Assert.Equal(saved.Version, after.Version);
            Assert.Equal(saved.Data, after.Data);
        }
        using var retry = new Model(i => i == 1 ? throw new TaskCanceledException() : Ratings());
        using var client = new HttpClient(retry);
        var next = new ScoreRun(store, Rater(client), clock, NullLogger<ScoreRun>.Instance);
        var batch = await next.Run(new() { ["show"] = Inputs, ["other"] = Inputs }, default);
        // The never-scored event goes first. Its failure does not block the one after it.
        Assert.Equal(1, batch.Failed);
        Assert.Null(await store.Read("other", default));
        Assert.Equal(clock.GetUtcNow(), (await store.Read("show", default))!.Engine.At);
    }
}
