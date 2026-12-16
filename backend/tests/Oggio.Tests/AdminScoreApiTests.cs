// Acceptance Test
// Traces to: L2-128, L2-129
// Description: Admins read each event's live score, its breakdown and history, and re-score it without losing the live number.
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Oggio.Application.Discovery;
using Oggio.Domain;
using Oggio.Infrastructure.Scores;

namespace Oggio.Tests;

public class AdminScoreApiTests
{
    private const string Events = "/api/admin/events";

    [Fact]
    public async Task ReadsScoresAndRescoresOneEventWithoutChangingTheLiveNumberOnFailure()
    {
        var reply = 80;
        string? eventId = null;
        using var model = new EventScoreRatingTests.Model(_ =>
            reply < 0 ? throw new HttpRequestException("down") : EventScoreReviewTests.All(reply));
        using var rater = new HttpClient(model);
        var feed = new Feed(() => eventId!);
        await using var site = new AdminApiTests.Site(extend: builder => builder
            .UseSetting("Scoring:Feeds:0:Url", "https://facts.example.org/feed.json")
            .UseSetting("Scoring:Feeds:0:Terms", "https://facts.example.org/terms")
            .UseSetting("Scoring:Feeds:0:Approved", "true")
            .UseSetting("Scoring:Feeds:0:AutomaticReading", "true")
            .UseSetting("Scoring:Feeds:0:Reuse", "true")
            .ConfigureServices(services =>
            {
                services.AddSingleton<IFetcher>(feed);
                services.AddScoped(_ => EventScoreRatingTests.Rater(rater));
            }));
        using var browser = site.Browser();
        Assert.Equal(HttpStatusCode.Unauthorized, (await browser.GetAsync(Events + "/x/score")).StatusCode);
        await site.SignIn(browser, "owner@example.org");

        var list = await browser.GetFromJsonAsync<JsonElement>(Events);
        eventId = list.GetProperty("events").EnumerateArray()
            .First(e => e.GetProperty("title").GetString() == "Swimming").GetProperty("id").GetString()!;
        Assert.False(list.GetProperty("scores").TryGetProperty(eventId, out _));
        var url = $"{Events}/{eventId}/score";
        var page = await browser.GetFromJsonAsync<JsonElement>(url);
        Assert.Equal(JsonValueKind.Null, page.GetProperty("number").ValueKind);
        Assert.Equal(0, page.GetProperty("sources").GetInt32());
        Assert.Equal(5, page.GetProperty("factors").GetArrayLength());
        Assert.Empty(page.GetProperty("history").EnumerateArray());
        Assert.Equal(HttpStatusCode.NotFound, (await browser.GetAsync(Events + "/missing/score")).StatusCode);

        var first = await Rescore(browser, url);
        Assert.Equal("scored", first.GetProperty("outcome").GetString());
        page = first.GetProperty("page");
        Assert.Equal(80, page.GetProperty("number").GetInt32());
        Assert.Equal(5, page.GetProperty("sources").GetInt32());
        var factor = page.GetProperty("factors")[0];
        Assert.Equal("What families say", factor.GetProperty("label").GetString());
        Assert.Equal(35, factor.GetProperty("weight").GetInt32());
        Assert.Equal(80, factor.GetProperty("rating").GetInt32());
        Assert.Equal(28.0m, factor.GetProperty("contribution").GetDecimal());
        Assert.Equal("Strong for families.", factor.GetProperty("reason").GetString());

        Assert.Equal("unchanged", (await Rescore(browser, url)).GetProperty("outcome").GetString());

        reply = 60;
        site.Clock.Advance(TimeSpan.FromMinutes(1));
        var held = await Rescore(browser, url);
        Assert.Equal("held", held.GetProperty("outcome").GetString());
        Assert.Equal(80, held.GetProperty("page").GetProperty("number").GetInt32());
        Assert.Equal(60, held.GetProperty("page").GetProperty("proposed").GetInt32());
        var history = held.GetProperty("page").GetProperty("history").EnumerateArray().ToArray();
        Assert.Equal(["held", "scored", "first"], history.Select(e => e.GetProperty("kind").GetString()));
        var listed = (await browser.GetFromJsonAsync<JsonElement>(Events)).GetProperty("scores").GetProperty(eventId);
        Assert.Equal(80, listed.GetProperty("number").GetInt32());
        Assert.Equal(60, listed.GetProperty("proposed").GetInt32());
        Assert.False(listed.GetProperty("overridden").GetBoolean());

        reply = -1;
        var failed = await browser.PostAsync(url + "/rescore", null);
        Assert.Equal(HttpStatusCode.BadGateway, failed.StatusCode);
        Assert.Contains("re-score", await failed.Content.ReadAsStringAsync());
        Assert.Equal(80, (await browser.GetFromJsonAsync<JsonElement>(url)).GetProperty("number").GetInt32());

        browser.DefaultRequestHeaders.Remove("X-Oggio-Admin");
        Assert.Equal(HttpStatusCode.Forbidden, (await browser.PostAsync(url + "/rescore", null)).StatusCode);
    }

    [Fact]
    public async Task ReportsFailureWhenScoringIsNotConfigured()
    {
        await using var site = new AdminApiTests.Site();
        using var browser = site.Browser();
        await site.SignIn(browser, "owner@example.org");
        var list = await browser.GetFromJsonAsync<JsonElement>(Events);
        var id = list.GetProperty("events")[0].GetProperty("id").GetString();
        Assert.Equal(HttpStatusCode.BadGateway,
            (await browser.PostAsync($"{Events}/{id}/score/rescore", null)).StatusCode);
    }

    [Fact]
    public async Task EndsAReScoreThatTakesLongerThanThirtySecondsAndKeepsTheLiveScore()
    {
        var hang = false;
        string? eventId = null;
        using var model = new Stalling(() => hang);
        using var rater = new HttpClient(model);
        var feed = new Feed(() => eventId!);
        await using var site = new AdminApiTests.Site(extend: builder => builder
            .UseSetting("Scoring:Feeds:0:Url", "https://facts.example.org/feed.json")
            .UseSetting("Scoring:Feeds:0:Terms", "https://facts.example.org/terms")
            .UseSetting("Scoring:Feeds:0:Approved", "true")
            .UseSetting("Scoring:Feeds:0:AutomaticReading", "true")
            .UseSetting("Scoring:Feeds:0:Reuse", "true")
            .ConfigureServices(services =>
            {
                services.AddSingleton<IFetcher>(feed);
                services.AddScoped(_ => EventScoreRatingTests.Rater(rater));
            }));
        using var browser = site.Browser();
        await site.SignIn(browser, "owner@example.org");
        eventId = (await browser.GetFromJsonAsync<JsonElement>(Events)).GetProperty("events")[0]
            .GetProperty("id").GetString();
        var url = $"{Events}/{eventId}/score";
        await Rescore(browser, url);

        hang = true;
        site.Clock.Hasten = TimeSpan.FromMilliseconds(200);
        Assert.Equal(HttpStatusCode.BadGateway, (await browser.PostAsync(url + "/rescore", null)).StatusCode);
        Assert.Equal(80, (await browser.GetFromJsonAsync<JsonElement>(url)).GetProperty("number").GetInt32());
    }

    private sealed class Stalling(Func<bool> hang) : HttpMessageHandler
    {
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken token)
        {
            if (hang()) await Task.Delay(Timeout.Infinite, token);
            var content = JsonSerializer.Serialize(new
            {
                choices = new[] { new { message = new { content = EventScoreReviewTests.All(80) } } }
            });
            return new(HttpStatusCode.OK) { Content = new StringContent(content) };
        }
    }

    private static async Task<JsonElement> Rescore(HttpClient browser, string url)
    {
        var response = await browser.PostAsync(url + "/rescore", null);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<JsonElement>();
    }

    private sealed class Feed(Func<string> eventId) : IFetcher
    {
        public Task<Download?> Read(Source source, FeedSnapshot? previous, CancellationToken token)
        {
            var id = eventId();
            var body = JsonSerializer.Serialize(Enumerable.Range(1, 5).Select(i =>
                new { kind = "review", @event = id, stars = 5, id = "r" + i }));
            return Task.FromResult<Download?>(new(body));
        }
    }
}
