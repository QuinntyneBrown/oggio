// Acceptance Test
// Traces to: L2-092
// Description: Allow 120 household reads in 60 seconds, refuse the next with Retry-After, reset in the next window, and keep other households, writes and creation apart.
using System.Net;
using System.Net.Http.Json;
using Microsoft.Extensions.DependencyInjection;
using Oggio.Domain;
namespace Oggio.Tests;

public class ReadLimitTests
{
    private static async Task<HttpClient> Finished(FamilyHost host)
    {
        var browser = host.Browser();
        (await browser.PostAsync("/api/household", null)).EnsureSuccessStatusCode();
        var answers = new Dictionary<string, object>
        {
            ["about"] = new { name = "Ada", home = "kids" },
            ["children"] = new { children = new[] { new { name = "Mia", age = 6, interests = new[] { "Swimming" } } } },
            ["faith"] = new { faith = (string?)null }, ["location"] = new { place = "Toronto" },
            ["driving"] = new { cars = 1, minutes = 30 }, ["commitments"] = new { }
        };
        foreach (var (key, values) in answers) (await browser.PutAsJsonAsync("/api/steps/" + key, values)).EnsureSuccessStatusCode();
        return browser;
    }

    private static string[] Titles(string today) =>
        [.. System.Text.Json.JsonDocument.Parse(today).RootElement.GetProperty("picks").EnumerateArray().Select(pick => pick.GetProperty("title").GetString()!)];

    [Fact]
    public async Task OneHundredTwentyReadsPassTheNextIsRefusedAndTheWindowResets()
    {
        await using var host = new FamilyHost();
        var clock = (Clock)host.Services.GetRequiredService<TimeProvider>();
        using var browser = await Finished(host);
        var expected = await browser.GetStringAsync("/api/today");
        Assert.True(Titles(expected).Length > 0, expected);
        for (var i = 2; i <= 120; i++) Assert.Equal(HttpStatusCode.OK, (await browser.GetAsync(i % 2 == 0 ? "/api/today" : "/api/household")).StatusCode);

        var refused = await browser.GetAsync("/api/today");
        Assert.Equal(HttpStatusCode.TooManyRequests, refused.StatusCode);
        Assert.Equal(60, int.Parse(refused.Headers.GetValues("Retry-After").Single()));
        Assert.Equal("application/problem+json", refused.Content.Headers.ContentType?.MediaType);
        Assert.DoesNotContain("picks", await refused.Content.ReadAsStringAsync());

        // Ordinary writes have their own allowance, and a refused read spends nothing.
        Assert.Equal(HttpStatusCode.Created, (await browser.PostAsJsonAsync("/api/commitments", new { name = "Swim", day = "Monday", start = "10:00", end = "11:00", who = "Everyone", where = "" })).StatusCode);
        for (var i = 0; i < 3; i++) Assert.Equal(HttpStatusCode.TooManyRequests, (await browser.GetAsync("/api/household")).StatusCode);

        // The next window: a successful retry returns the same picks, once.
        clock.Advance(TimeSpan.FromSeconds(60));
        var retry = await browser.GetAsync("/api/today");
        Assert.Equal(HttpStatusCode.OK, retry.StatusCode);
        var picks = Titles(await retry.Content.ReadAsStringAsync());
        Assert.NotEmpty(picks);
        Assert.Equal(Titles(expected), picks);
        Assert.Equal(HttpStatusCode.OK, (await browser.GetAsync("/api/household")).StatusCode);
    }

    [Fact]
    public async Task OtherHouseholdsPublicReadsAndCreationAreUnaffected()
    {
        await using var host = new FamilyHost();
        using var busy = await Finished(host);
        using var other = await Finished(host);
        for (var i = 0; i < 120; i++) Assert.Equal(HttpStatusCode.OK, (await busy.GetAsync("/api/household")).StatusCode);
        Assert.Equal(HttpStatusCode.TooManyRequests, (await busy.GetAsync("/api/household")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await other.GetAsync("/api/household")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await other.GetAsync("/api/today")).StatusCode);
        // A visitor with no household cookie is not counted at all, and creating one is a different limit.
        using var visitor = host.Browser();
        for (var i = 0; i < 150; i++) Assert.NotEqual(HttpStatusCode.TooManyRequests, (await visitor.GetAsync("/api/home-pick")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await visitor.PostAsync("/api/household", null)).StatusCode);
    }

    [Fact]
    public void TheProductionReadAllowanceStaysAt120AndTheOtherLimitsAreUnchanged() =>
        Assert.Equal((120, 60, 10), (Api.ReadLimiter.Default, Api.WriteLimiter.Default, Api.CreationLimiter.Default));
}
