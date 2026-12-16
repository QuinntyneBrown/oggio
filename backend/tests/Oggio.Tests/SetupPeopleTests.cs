// Acceptance Test
// Traces to: L2-012, L2-013, L2-014, L2-015, L2-016, L2-227, L2-230
// Description: First-time setup saves each person group atomically and resumes the right household path.
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Oggio.Domain;

namespace Oggio.Tests;

public class SetupPeopleTests
{
    private static async Task<HttpClient> Open(AccountSite site)
    {
        var browser = site.Browser();
        using var opened = await browser.PostAsync("/api/household", null);
        opened.EnsureSuccessStatusCode();
        return browser;
    }

    private static async Task<Household> Stored(AccountSite site)
    {
        await using var db = site.Database();
        return JsonSerializer.Deserialize<Household>((await db.Families.SingleAsync()).Data)!;
    }

    private static async Task<Journey> Save(HttpClient browser, string key, object body)
    {
        using var response = await browser.PutAsJsonAsync("/api/steps/" + key, body);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<Journey>())!;
    }

    private static async Task Reject(HttpClient browser, string key, object body, string message, string? field = null)
    {
        using var response = await browser.PutAsJsonAsync("/api/steps/" + key, body);
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>();
        if (field is null) Assert.Equal(message, problem.GetProperty("detail").GetString());
        else
        {
            Assert.Equal("Some answers need another look.", problem.GetProperty("detail").GetString());
            Assert.Equal(message, problem.GetProperty("errors").GetProperty(field)[0].GetString());
        }
    }

    [Theory]
    [InlineData("solo", "Just me", "faith")]
    [InlineData("partner", "Me and a partner", "partner")]
    [InlineData("kids", "Me and my kids", "children")]
    [InlineData("family", "Me, a partner and kids", "partner")]
    public async Task AboutSelectsOnlyTheApplicableGroupAcrossNewRequests(string home, string label, string next)
    {
        await using var site = new AccountSite(false);
        using var browser = await Open(site);
        var saved = await Save(browser, "about", new { name = "  Maya  ", home });
        Assert.Equal(next, saved.Next);
        var read = await browser.GetFromJsonAsync<Journey>("/api/household");
        Assert.Equal(next, read!.Next);
        var row = await Stored(site);
        Assert.Equal("Maya", row.Answer("name"));
        Assert.Equal(label, row.Answer("home"));
        Assert.Equal(2, row.Answers.Count);
        Assert.False(read.ReturnToHousehold);
    }

    [Fact]
    public async Task InvalidNamesOrUnknownHomesNeverSaveHalfAnAnswer()
    {
        await using var site = new AccountSite(false);
        using var browser = await Open(site);
        foreach (var name in new[] { "Maya Rose", "1234", new string('x', 41) })
            await Reject(browser, "about", new { name, home = "family" }, "Enter just a first name.");
        foreach (var home in new string?[] { null, "", "other", "Just me", "family " })
            await Reject(browser, "about", new { name = "Maya", home }, "Choose an option.");
        Assert.Empty((await Stored(site)).Answers);
    }
}
