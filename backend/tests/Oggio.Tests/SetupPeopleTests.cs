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

    private static async Task Seed(AccountSite site, Household value)
    {
        await using var db = site.Database();
        var row = await db.Families.SingleAsync();
        row.Data = JsonSerializer.Serialize(value);
        await db.SaveChangesAsync();
    }

    [Theory]
    [InlineData("family", "children")]
    [InlineData("partner", "faith")]
    public async Task PartnerSavesAsOneAnswerWithOptionalInterests(string home, string next)
    {
        await using var site = new AccountSite(false);
        using var browser = await Open(site);
        await Save(browser, "about", new { name = "Maya", home });
        const string path = "partner";
        foreach (var name in new[] { "Maya Rose", "1234", new string('x', 41) })
            await Reject(browser, path, new { name, age = 38, interests = new[] { "Books" } },
                "Enter just a first name.", "partner.name");
        foreach (var age in new object?[] { 17, 121, "abc", "", null })
            await Reject(browser, path, new { name = "Luca", age, interests = Array.Empty<string>() },
                "Enter an age from 18 to 120.", "partner.age");
        await Reject(browser, path, new { name = "Luca", age = 38, interests = new[] { "Invented" } },
            "Choose an option.", "partner.interests");
        Assert.Equal(2, (await Stored(site)).Answers.Count);
        var saved = await Save(browser, path, new { name = " Luca ", age = 18, interests = Array.Empty<string>() });
        Assert.Equal(next, saved.Next);
        var row = await Stored(site);
        Assert.Equal("Luca", row.Answer("partner-name"));
        Assert.Equal("18", row.Answer("partner-age"));
        Assert.Empty(row.Answers["partner-interests"]);
        string[] interests = ["Animals", "Nature walks", "Painting", "Dancing", "Live music", "Swimming",
            "Dinosaurs", "Lego", "Football", "Cooking", "Cycling", "Theatre", "Science", "Books", "Markets"];
        await Save(browser, path, new { name = "Luca", age = 120, interests });
        var read = await browser.GetFromJsonAsync<Journey>("/api/household");
        Assert.Equal(next, read!.Next);
        Assert.Equal(["120"], read.Steps.Single(s => s.Key == "partner-age").Values!);
        Assert.Equal(interests, read.Steps.Single(s => s.Key == "partner-interests").Values);
        Assert.Equal(interests, read.Steps.Single(s => s.Key == "partner-interests").Options);
        Assert.False(read.ReturnToHousehold);
    }

    [Fact]
    public async Task OlderPartnerFieldsSurviveAnEarlyCursorAndARetiredChoiceCanBeRemoved()
    {
        await using var site = new AccountSite();
        using var browser = await Open(site);
        await Seed(site, new Household(new()
        {
            ["name"] = ["Maya"], ["partner"] = ["With a partner"], ["kids"] = ["No"],
            ["partner-name"] = ["Luca"], ["partner-interests"] = ["Retired", "Books"]
        }) { ResumeKey = "partner-name" });
        var state = (await browser.GetFromJsonAsync<Journey>("/api/household"))!;
        Assert.Equal("partner", state.Next);
        Assert.Null(state.Steps.Single(s => s.Key == "partner-age").Values);
        Assert.Equal(["Retired", "Books"], state.Steps.Single(s => s.Key == "partner-interests").Values!);
        Assert.Equal("With a partner", (await Stored(site)).Answer("partner"));
        await Save(browser, "partner", new { name = "Luca", age = 38, interests = new[] { "Retired" } });
        Assert.Equal("Retired", (await Stored(site)).Answer("partner-interests"));
        await Save(browser, "partner", new { name = "Luca", age = 38, interests = Array.Empty<string>() });
        await Reject(browser, "partner", new { name = "Luca", age = 38, interests = new[] { "Retired" } },
            "Choose an option.", "partner.interests");
        Assert.Empty((await Stored(site)).Answers["partner-interests"]);
    }
}
