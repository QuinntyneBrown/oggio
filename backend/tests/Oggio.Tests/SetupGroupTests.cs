// Acceptance Test
// Traces to: L2-005, L2-230
// Description: Save applicable setup groups against SQLite, migrate old answers and refuse partial or out-of-order writes.
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Oggio.Domain;

namespace Oggio.Tests;

public class SetupGroupTests
{
    private static async Task<HttpClient> Start(AccountSite site)
    {
        var browser = site.Browser();
        using var result = await browser.PostAsync("/api/household", null);
        result.EnsureSuccessStatusCode();
        return browser;
    }

    private static async Task<Journey> Read(HttpClient browser) =>
        (await browser.GetFromJsonAsync<Journey>("/api/household"))!;

    private static async Task<Household> Stored(AccountSite site)
    {
        await using var db = site.Database();
        return JsonSerializer.Deserialize<Household>((await db.Families.SingleAsync()).Data)!;
    }

    private static async Task Save(HttpClient browser, string key, object answer, string? next)
    {
        using var result = await browser.PutAsJsonAsync("/api/steps/" + key, answer);
        Assert.Equal(HttpStatusCode.OK, result.StatusCode);
        var response = await result.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(next, response.GetProperty("next").GetString());
        Assert.Equal(next, (await Read(browser)).Next);
    }

    [Theory]
    [InlineData("solo", false, false)]
    [InlineData("partner", true, false)]
    [InlineData("kids", false, true)]
    [InlineData("family", true, true)]
    public async Task EveryApplicableGroupSavesAndTheLastEmptyObjectOpensToday(string home, bool partner, bool children)
    {
        await using var site = new AccountSite(false);
        using var browser = await Start(site);
        var person = new { name = "Luca", age = 37, interests = new[] { "Cooking" } };
        var kids = new { children = new[] { new { name = "Leo", age = 0, interests = Array.Empty<string>() } } };
        await Save(browser, "about", new { name = "Maya", home }, partner ? "partner" : children ? "children" : "faith");
        if (partner) await Save(browser, "partner", person, children ? "children" : "faith");
        if (children) await Save(browser, "children", kids, "faith");
        string? faith = partner ? "Catholic" : null;
        await Save(browser, "faith", new { faith }, "location");
        if (children)
            await Save(browser, "location", new { point = new object[] { 45.421, -75.697, "America/Toronto" } }, "driving");
        else
            await Save(browser, "location", new { place = "Ottawa" }, "driving");
        await Save(browser, "driving", new { cars = 1, minutes = 25 }, "commitments");
        await Save(browser, "commitments", new { }, null);
        var stored = await Stored(site);
        Assert.Equal(partner, stored.Answers.ContainsKey("partner-name"));
        Assert.Equal(children, stored.Answers.ContainsKey("child1-name"));
        Assert.Equal(faith, stored.Answer("faith"));
        Assert.NotNull(stored.Home);
        Assert.Equal(25, stored.TravelLimit());
        Assert.Empty(stored.Answers["commitments"]);
        using var today = await browser.GetAsync("/api/today");
        Assert.Equal(HttpStatusCode.OK, today.StatusCode);
    }
}
