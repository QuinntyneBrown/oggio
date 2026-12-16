// Acceptance Test
// Traces to: L2-124
// Description: Nightly scores publish small changes, hold large swings for review and keep a history.
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Oggio.Infrastructure;
using Oggio.Infrastructure.Scores;
using static Oggio.Tests.EventScoreRatingTests;

namespace Oggio.Tests;

public class EventScoreReviewTests
{
    [Fact]
    public async Task PublishesSmallChangesAndHoldsSwingsOfFifteenOrMoreUntilTheyReturn()
    {
        await using var fixture = await Fixture.Open();
        var state = await fixture.Night(70);
        Assert.Equal((70, (int?)null), (state.Live, state.Proposed));

        state = await fixture.Night(84);
        Assert.Equal((84, (int?)null), (state.Live, state.Proposed));

        state = await fixture.Night(70);
        Assert.Equal((70, (int?)null), (state.Live, state.Proposed));

        state = await fixture.Night(85);
        Assert.Equal((70, (int?)85), (state.Live, state.Proposed));
        Assert.Equal(70, state.Engine.Number);
        Assert.Equal(fixture.Clock.GetUtcNow(), state.ScoredAt);

        state = await fixture.Night(55);
        Assert.Equal((70, (int?)55), (state.Live, state.Proposed));

        state = await fixture.Night(60);
        Assert.Equal((60, (int?)null), (state.Live, state.Proposed));
        Assert.Null(state.Held);
        Assert.Equal(["first", "scored", "scored", "held", "held", "cleared", "scored"],
            state.History.Select(e => e.Kind));
        var held = state.History[3];
        Assert.Equal((85, (int?)70), (held.Number, held.From));
    }

    [Fact]
    public async Task FirstNumberPublishesWithoutReview()
    {
        await using var fixture = await Fixture.Open();
        var state = await fixture.Night(90, sources: 4);
        Assert.Null(state.Live);
        state = await fixture.Night(90);
        Assert.Equal((90, (int?)null), (state.Live, state.Proposed));
    }

    [Fact]
    public async Task OverrideStaysLiveAndAsksForReviewWhenTheEngineMovesAway()
    {
        await using var fixture = await Fixture.Open();
        var state = await fixture.Night(70);
        await fixture.Store.Save("show", state with { Override = 80 }, default);
        state = await fixture.Night(66);
        Assert.Equal((80, (int?)null), (state.Live, state.Proposed));
        state = await fixture.Night(65);
        Assert.Equal((80, (int?)65), (state.Live, state.Proposed));
        Assert.Equal(65, state.Engine.Number);
        state = await fixture.Night(95);
        Assert.Equal((80, (int?)95), (state.Live, state.Proposed));
        state = await fixture.Night(94);
        Assert.Equal((80, (int?)null), (state.Live, state.Proposed));
    }

    private sealed class Fixture : IAsyncDisposable
    {
        private int rating;
        private readonly Model model;
        private readonly HttpClient http;
        private readonly ScoreRun run;
        public FamilyDb Db { get; }
        public ScoreStore Store { get; }
        public Clock Clock { get; } = new(Now);

        private Fixture()
        {
            Db = new(new DbContextOptionsBuilder<FamilyDb>().UseSqlite("Data Source=:memory:").Options);
            Store = new(Db);
            model = new(_ => All(rating));
            http = new(model);
            run = new(Store, Rater(http), Clock, NullLogger<ScoreRun>.Instance);
        }

        public static async Task<Fixture> Open()
        {
            var fixture = new Fixture();
            await fixture.Db.Database.OpenConnectionAsync();
            await fixture.Db.Database.MigrateAsync();
            return fixture;
        }

        public async Task<ScoreState> Night(int score, int sources = 5)
        {
            rating = score;
            Clock.Advance(TimeSpan.FromDays(1));
            await run.Run(new() { ["show"] = Inputs[..sources] }, default);
            return (await Store.Read("show", default))!;
        }

        public async ValueTask DisposeAsync()
        {
            http.Dispose();
            await Db.DisposeAsync();
        }
    }

    internal static string All(int rating) => System.Text.Json.JsonSerializer.Serialize(
        Domain.EventScore.Factors.ToDictionary(f => f.Label, _ => new { rating, reason = "Strong for families." }));
}
