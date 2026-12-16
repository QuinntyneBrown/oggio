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

    private static async Task Seed(AccountSite site, Household household)
    {
        await using var db = site.Database();
        (await db.Families.SingleAsync()).Data = JsonSerializer.Serialize(household);
        await db.SaveChangesAsync();
    }

    private static Household Legacy() => new(new()
    {
        ["name"] = ["Maya"], ["partner"] = ["With a partner"], ["kids"] = ["Yes"],
        ["partner-name"] = ["Luca"], ["partner-age"] = ["37"], ["partner-interests"] = [],
        ["child1-name"] = ["Leo"], ["child1-age"] = ["8"], ["child1-interests"] = ["Swimming"],
        ["child2-name"] = ["Ada"], ["child2-age"] = ["0"], ["child2-interests"] = [],
        ["faith"] = [], ["location"] = ["45.42", "-75.70", "America/Toronto"],
        ["cars"] = ["One"], ["drive"] = ["90+ minutes"], ["commitments"] = []
    }, new Place(45.42, -75.70, "America/Toronto"));

    [Fact]
    public async Task NewAndOlderFamiliesOpenAtTheGroupWithoutWritingDuringRestore()
    {
        await using var site = new AccountSite(false);
        using var browser = await Start(site);
        var fresh = await Read(browser);
        Assert.Equal("about", fresh.Next);
        Assert.Equal(["name", "home"], fresh.Steps.Select(step => step.Key));
        var old = Legacy();
        await Seed(site, old);
        var complete = await Read(browser);
        Assert.Null(complete.Next);
        Assert.Equal(120, complete.TravelLimit);
        Assert.Equal("Me, a partner and kids", complete.Steps.Single(s => s.Key == "home").Values!.Single());
        Assert.Equal("Ada", complete.Steps.Single(s => s.Key == "child2-name").Values!.Single());
        Assert.Empty(complete.Steps.Single(s => s.Key == "child2-interests").Values!);
        Assert.Equal(JsonSerializer.Serialize(old), JsonSerializer.Serialize(await Stored(site)));
        await Save(browser, "faith", new { faith = "Hindu" }, "location");
        var saved = await Stored(site);
        Assert.Equal("Yes", saved.Answer("child1-more"));
        Assert.Equal("No", saved.Answer("child2-more"));
        Assert.Equal("Ada", saved.Answer("child2-name"));
        Assert.Equal(120, saved.TravelLimit());
    }

    [Theory]
    [InlineData("name", "about", "home", "Me, a partner and kids")]
    [InlineData("partner-age", "partner", "partner-name", "Luca")]
    [InlineData("partner-interests", "partner", "partner-age", "37")]
    [InlineData("child1-age", "children", "child2-name", "Ada")]
    [InlineData("child2-interests", "children", "child2-age", "0")]
    [InlineData("drive", "driving", "cars", "One")]
    [InlineData("cars", "driving", "travel", "60")]
    public async Task APartialGroupOffersAllAnswersInThatGroup(string missing, string next, string field, string value)
    {
        await using var site = new AccountSite(false);
        using var browser = await Start(site);
        var old = Legacy();
        old.Answers.Remove(missing);
        await Seed(site, old);
        var restored = await Read(browser);
        Assert.Equal(next, restored.Next);
        Assert.Equal(value, restored.Steps.Single(step => step.Key == field).Values!.Single());
        Assert.DoesNotContain(restored.Steps, step => step.Key == "commitments");
        Assert.Equal(JsonSerializer.Serialize(old), JsonSerializer.Serialize(await Stored(site)));
    }

    [Fact]
    public async Task ANameAloneAndAnUnfinishedWalkingQuestionKeepTheirRespectiveCursors()
    {
        await using var site = new AccountSite(false);
        using var browser = await Start(site);
        await Seed(site, new Household(new() { ["name"] = ["Maya"] }) { ResumeKey = "home" });
        var about = await Read(browser);
        Assert.Equal("about", about.Next);
        Assert.Equal("Maya", about.Steps.First().Values!.Single());

        var old = Legacy();
        old.Answers["cars"] = ["None"];
        old.Answers.Remove("drive");
        await Seed(site, old with { ResumeKey = "travel" });
        var driving = await Read(browser);
        Assert.Equal("driving", driving.Next);
        Assert.Null(driving.Steps.Single(s => s.Key == "travel").Values);
        await Seed(site, old);
        var complete = await Read(browser);
        Assert.Null(complete.Next);
        Assert.Equal(20, complete.TravelLimit);
    }
}
