// Acceptance Test
// Traces to: L2-127
// Description: A low score limits an event to households that share its interest, and changes no ranking.
using System.Net.Http.Json;
using System.Text.Json;
using Oggio.Domain;
using Oggio.Infrastructure.Scores;

namespace Oggio.Tests;

public class ScoreRecommendationTests
{
    private static readonly DateTimeOffset Now = DateTimeOffset.Parse("2026-07-11T12:00:00Z");

    private static Listing Event(string title, string interest, int hours, int days = 0) => new(title,
        Now.AddDays(days).AddHours(hours), Now.AddDays(days).AddHours(hours + 1), "Pool", 45.42, -75.7,
        "https://example.org/" + title.Replace(' ', '-'), 0, 0, 120, [interest], Now);

    [Theory]
    [InlineData(59, false)]
    [InlineData(60, true)]
    [InlineData(null, true)]
    public async Task RecommendsALowScoreOnlyForASharedInterest(int? number, bool recommended)
    {
        Listing[] events = [Event("Swim", "Swimming", 3), Event("Recital", "Music", 6),
            Event("Swim tomorrow", "Swimming", 3, 1), Event("Recital tomorrow", "Music", 6, 1)];
        await using var host = new ScoredHost(new FakeListings(events));
        using var browser = await Family(host);
        foreach (var item in events)
            await host.Save(Verification.EventId(item), _ => State(number));

        var today = await browser.GetStringAsync("/api/today");
        Assert.Equal(today, await browser.GetStringAsync("/api/today"));
        string[] shown = recommended ? ["Swim", "Recital"] : ["Swim"];
        var picks = JsonSerializer.Deserialize<JsonElement>(today).GetProperty("picks");
        Assert.Equal(shown, picks.EnumerateArray().Select(p => p.GetProperty("title").GetString()));
        // The low score keeps the interest match, so the reason names the person and interest.
        Assert.Contains("Maya loves swimming", picks[0].GetProperty("reason").GetString(), StringComparison.OrdinalIgnoreCase);

        var week = await browser.GetFromJsonAsync<JsonElement>("/api/forecast?days=7");
        Assert.Equal(recommended ? 2 : 1, week[1].GetProperty("picks").GetArrayLength());
        var search = await browser.GetFromJsonAsync<JsonElement>("/api/discovery?days=7");
        Assert.Equal(4, search.GetProperty("events").GetArrayLength());
    }

    [Fact]
    public async Task AHeldChangeLeavesTheEarlierScoreDeciding()
    {
        var recital = Event("Recital", "Music", 6);
        await using var host = new ScoredHost(new FakeListings(recital));
        using var browser = await Family(host);
        await host.Save(Verification.EventId(recital), _ => State(72).Rescored(Result(30)));
        var today = await browser.GetFromJsonAsync<JsonElement>("/api/today");
        Assert.Equal(1, today.GetProperty("picks").GetArrayLength());
        Assert.Equal(72, today.GetProperty("picks")[0].GetProperty("score").GetProperty("number").GetInt32());
    }

    private static ScoreState State(int? number) => ScoreState.First(Result(number));

    private static EngineResult Result(int? number) => new(number,
        [.. Enumerable.Range(1, number == null ? 4 : 5).Select(_ => new Evidence("review: 5/5", "https://venue.example.org", Now))],
        [.. EventScore.Factors.Select(_ => new Factor(number ?? 40, "Reason."))], "fixture-model", "fixture", Now);

    private static async Task<HttpClient> Family(ScoredHost host)
    {
        var browser = host.Browser();
        await host.Migrate();
        (await browser.PostAsync("/api/household", null)).EnsureSuccessStatusCode();
        host.Store.Families[host.Store.Families.Keys.Single()] = new(new()
        {
            ["name"] = ["Maya"], ["home"] = ["Just me"], ["faith"] = ["Catholic"],
            ["location"] = ["45.42", "-75.7", "America/Toronto"], ["cars"] = ["One"],
            ["travel"] = ["25"], ["commitments"] = [], ["adult1-interests"] = ["Swimming"], ["adult1-name"] = ["Maya"]
        }, new(45.42, -75.7, "America/Toronto"));
        return browser;
    }
}
