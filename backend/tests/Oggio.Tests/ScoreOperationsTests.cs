// Acceptance Test
// Traces to: L2-133, L2-134
// Description: Score changes are audited and private, and runs are bounded, counted and never in a page's path.
using System.Diagnostics;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Oggio.Domain;
using Oggio.Infrastructure;
using Oggio.Infrastructure.Scores;
using static Oggio.Tests.EventScoreRatingTests;

namespace Oggio.Tests;

public class ScoreOperationsTests
{
    [Fact]
    public void EveryChangeKeepsTheEngineNumberReasonAdminAndTime()
    {
        var later = Now.AddDays(1);
        var state = ScoreState.First(Result(71)).Rescored(Result(40))
            .Overridden(88, "We visited the new pool in June.", "Priya Shah", later)
            .Reverted("Sam Lee", later);
        Assert.Equal(
            [("first", 71, null, 71, null, null), ("held", 40, 71, 40, null, null),
                ("override", 88, 71, 40, "Priya Shah", "We visited the new pool in June."),
                ("revert", 40, 88, 40, "Sam Lee", (string?)null)],
            state.History.Select(e => (e.Kind, e.Number!.Value, e.From, e.Engine!.Value, e.Actor, e.Reason))
                .Select(e => (e.Kind, e.Item2, e.From, e.Item4, e.Actor, e.Reason)));
        Assert.Equal(later, state.History[^1].At);
    }

    [Fact]
    public async Task FamiliesGetTheVerdictAndReviewedLabelAndNothingPrivate()
    {
        await using var host = new ScoredHost(new FakeListings());
        using var browser = host.Browser();
        await host.Migrate();
        await host.Save("pool", _ => ScoreState.First(Result(71)).Overridden(88, "<b>Seen in June.</b>", "Priya", Now));
        var body = await browser.GetFromJsonAsync<JsonElement>("/api/scores/pool");
        Assert.Equal(["number", "sources", "updatedAt", "reason", "factors", "verdict", "reviewedBy"],
            body.EnumerateObject().Select(p => p.Name));
        Assert.Equal("Family favourite", body.GetProperty("verdict").GetString());
        Assert.Equal("Reviewed by Oggio", body.GetProperty("reviewedBy").GetString());
        // Markup stays data. The screens render it as text.
        Assert.Equal("<b>Seen in June.</b>", body.GetProperty("reason").GetString());
        var none = await browser.GetFromJsonAsync<JsonElement>("/api/scores/none");
        Assert.Equal("Not enough to score", none.GetProperty("verdict").GetString());
        foreach (var method in new[] { HttpMethod.Post, HttpMethod.Put, HttpMethod.Delete })
            foreach (var path in new[] { "/api/scores/pool", "/api/scores/pool/override" })
                Assert.Contains((await browser.SendAsync(new(method, path))).StatusCode,
                    new[] { HttpStatusCode.NotFound, HttpStatusCode.MethodNotAllowed });
    }

    [Fact]
    public async Task AdminScoreRoutesNeedASessionAndOriginAreNeverStoredAndAreLimited()
    {
        await using var site = new AdminApiTests.Site();
        using var browser = site.Browser();
        const string events = "https://admin.oggio.ca/api/admin/events";
        Assert.Equal(HttpStatusCode.Unauthorized, (await browser.GetAsync(events + "/x/score")).StatusCode);
        await site.SignIn(browser, "owner@example.org");
        var ids = (await browser.GetFromJsonAsync<JsonElement>(events)).GetProperty("events").EnumerateArray()
            .Select(e => e.GetProperty("id").GetString()).ToArray();
        var url = $"{events}/{ids[0]}/score";
        Assert.True((await browser.GetAsync(url)).Headers.CacheControl!.NoStore);

        var foreign = new HttpRequestMessage(HttpMethod.Post, url + "/rescore");
        foreign.Headers.Add("Origin", "https://evil.example.org");
        Assert.Equal(HttpStatusCode.Forbidden, (await browser.SendAsync(foreign)).StatusCode);

        // Scoring is not configured here, so each accepted call ends as a failure.
        for (var i = 0; i < 10; i++)
            Assert.Equal(HttpStatusCode.BadGateway, (await browser.PostAsync(url + "/rescore", null)).StatusCode);
        var limited = await browser.PostAsync(url + "/rescore", null);
        Assert.Equal(HttpStatusCode.TooManyRequests, limited.StatusCode);
        Assert.NotNull(limited.Headers.RetryAfter);

        var limits = new Api.RescoreLimits(new Clock(Now));
        using var first = limits.Enter("a", "event");
        Assert.NotNull(first);
        Assert.Null(limits.Enter("b", "event"));
    }

    [Fact]
    public async Task PagesReadStoredScoresWithoutCallingTheModel()
    {
        var now = DateTimeOffset.Parse("2026-07-11T12:00:00Z");
        var swim = new Listing("Swimming", now.AddHours(3), now.AddHours(4), "Pool", 45.42, -75.7,
            "https://example.org", 0, 0, 120, ["Swimming"], now);
        using var model = new Model(_ => throw new InvalidOperationException("No model call belongs here."));
        using var http = new HttpClient(model);
        await using var host = new ScoredHost(new FakeListings(swim), services => services.AddSingleton(Rater(http)));
        using var browser = host.Browser();
        await host.Migrate();
        (await browser.PostAsync("/api/household", null)).EnsureSuccessStatusCode();
        host.Store.Families[host.Store.Families.Keys.Single()] = new(new()
        {
            ["name"] = ["Maya"], ["location"] = ["45.42", "-75.7", "America/Toronto"], ["cars"] = ["One"],
            ["travel"] = ["25"], ["commitments"] = []
        }, new(45.42, -75.7, "America/Toronto"));
        foreach (var path in new[] { "/api/today", "/api/forecast?days=7", "/api/discovery?days=7",
                     "/api/scores/" + Verification.EventId(swim) })
            (await browser.GetAsync(path)).EnsureSuccessStatusCode();
        Assert.Empty(model.Messages);
    }

    [Fact]
    public async Task ARunIsolatesFailuresCountsOutcomesAndFinishesInTime()
    {
        await using var db = await Database();
        var store = new ScoreStore(db);
        var clock = new Clock(Now);
        var events = Enumerable.Range(0, 300).ToDictionary(i => "event" + i, _ => Inputs);
        using var steady = new Model(_ => Ratings());
        using var one = new HttpClient(steady);
        await new ScoreRun(store, Rater(one), clock, new Recorder()).Run(events, default);

        // A page's read of every one of them is a single query, far inside the response budgets.
        var read = Stopwatch.StartNew();
        Assert.Equal(300, (await store.Read(events.Keys, default)).Count);
        Assert.InRange(read.Elapsed, TimeSpan.Zero, TimeSpan.FromSeconds(2));

        // Next night: one outage, one large swing, and everything else as before.
        using var second = new Model(i => i == 1 ? throw new HttpRequestException("secret")
            : i == 2 ? Ratings().Replace("94", "10").Replace("96", "10").Replace("88", "10") : Ratings("Changed words."));
        using var two = new HttpClient(second);
        var log = new Recorder();
        var watch = Stopwatch.StartNew();
        var summary = await new ScoreRun(store, Rater(two), clock, log).Run(events, default);
        Assert.InRange(watch.Elapsed, TimeSpan.Zero, TimeSpan.FromSeconds(60));
        Assert.Equal(new ScoreSummary(0, 0, 1, 300, 1, 298), summary);
        Assert.Contains("0 scored, 1 held, 298 unchanged, 1 failed, 300 model calls", log.Text);
        Assert.DoesNotContain("Changed words", log.Text);
        Assert.DoesNotContain("secret", log.Text);
        Assert.DoesNotContain("step-free", log.Text);

        // Out of time: nothing new is read, and every stored score stays.
        using var stopped = new CancellationTokenSource();
        await stopped.CancelAsync();
        var late = await new ScoreRun(store, Rater(two), clock, new Recorder()).Run(events, default, stop: stopped.Token);
        Assert.Equal(new ScoreSummary(0, 0, 300, 0), late);
    }

    [Fact]
    public async Task OverTheMonthlyBudgetOnlyNewEvidenceIsScored()
    {
        await using var db = await Database();
        var store = new ScoreStore(db);
        using var model = new Model(_ => Ratings());
        using var http = new HttpClient(model);
        var log = new Recorder();
        var run = new ScoreRun(store, Rater(http), new Clock(Now), log, new ScoreBudget(2));
        await run.Run(new() { ["a"] = Inputs, ["b"] = Inputs }, default);
        var kept = (await store.Read("a", default))!.Version;
        Evidence[] more = [.. Inputs, new("review: 4/5", "https://venue.example.org", Now)];
        // The same facts read again at a later time are not new evidence.
        var again = await run.Run(new()
        {
            ["a"] = [.. Inputs.Select(e => e with { ReadAt = Now.AddDays(1) })], ["b"] = more
        }, default);
        Assert.Equal(1, again.Calls);
        Assert.Equal(kept, (await store.Read("a", default))!.Version);
        Assert.Contains("Monthly model budget reached", log.Text);
        // A new month starts a new allowance, and the count never reads as a score.
        var next = new ScoreRun(store, Rater(http), new Clock(Now.AddMonths(1)), log, new ScoreBudget(2));
        Assert.Equal(2, (await next.Run(new() { ["a"] = Inputs, ["b"] = more }, default)).Calls);
        Assert.Equal(["a", "b"], (await store.ReadAll(default)).Keys.Order());
    }

    private static EngineResult Result(int number) => new(number,
        [.. Enumerable.Range(1, 5).Select(_ => new Evidence("review: 5/5", "https://venue.example.org", Now))],
        [.. EventScore.Factors.Select(_ => new Factor(number, "Reason."))], "fixture-model", "fixture", Now);

    private static async Task<FamilyDb> Database()
    {
        var db = new FamilyDb(new DbContextOptionsBuilder<FamilyDb>().UseSqlite("Data Source=:memory:").Options);
        await db.Database.OpenConnectionAsync();
        await db.Database.MigrateAsync();
        return db;
    }

    private sealed class Recorder : ILogger<ScoreRun>
    {
        public string Text = "";
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;
        public bool IsEnabled(LogLevel level) => true;
        public void Log<TState>(LogLevel level, EventId id, TState state, Exception? error,
            Func<TState, Exception?, string> format) => Text += format(state, error) + "\n";
    }
}
