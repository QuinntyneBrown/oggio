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
        return await response.ReadSaved(browser);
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
            await Reject(browser, "about", new { name, home = "family" }, "Enter just a first name.", "name");
        foreach (var home in new string?[] { null, "", "other", "Just me", "family " })
            await Reject(browser, "about", new { name = "Maya", home }, "Choose an option.", "home");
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
            "Dinosaurs", "Lego", "Football", "Cooking", "Cycling", "Theatre", "Science", "Books", "Markets", "Films"];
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

    private static object Child(string name, object? age, params string[] interests) => new { name, age, interests };

    [Fact]
    public async Task NamesAgesAndLabelsForEveryChildAreCheckedBeforeReplacingTheList()
    {
        await using var site = new AccountSite(false);
        using var browser = await Open(site);
        await Save(browser, "about", new { name = "Maya", home = "kids" });
        var leo = Child("Leo", 8, "Swimming");
        Task Invalid(object child, string field, string error) =>
            Reject(browser, "children", new { children = new[] { leo, child } }, error, "children[1]." + field);
        foreach (var name in new[] { "Maya Rose", "1234", new string('a', 41) })
            await Invalid(Child(name, 5), "name", "Enter just a first name.");
        await Invalid(Child("   ", 5), "name", "Add a name so we know what to call them.");
        foreach (var age in new object?[] { -1, 18, "", null, "abc" })
            await Invalid(Child("Ada", age), "age", "Enter an age from 0 to 17.");
        await Invalid(Child("Ada", 5, "Invented"), "interests", "Choose an option.");
        await Reject(browser, "children", new { children = Array.Empty<object>() },
            "Add at least one child.", "children");
        Assert.Equal(2, (await Stored(site)).Answers.Count);
        var children = new[] { leo, Child(" Ada ", 0), Child("Rae", 17, "Books", "Science") };
        Assert.Equal("faith", (await Save(browser, "children", new { children })).Next);
        var read = (await browser.GetFromJsonAsync<Journey>("/api/household"))!;
        Assert.Equal("faith", read.Next);
        Assert.Equal(["Leo", "Ada", "Rae"], read.Steps
            .Where(s => s.Key.StartsWith("child") && s.Key.EndsWith("-name")).Select(s => s.Values!.Single()));
        Assert.Equal(["8", "0", "17"], read.Steps.Where(s => s.Key.EndsWith("-age")).Select(s => s.Values!.Single()));
        Assert.Empty(read.Steps.Single(s => s.Key == "child2-interests").Values!);
        Assert.Equal(["Books", "Science"], read.Steps.Single(s => s.Key == "child3-interests").Values!);
    }

    [Fact]
    public async Task TenFitAndAnEleventhCannotReplaceAnyAnswer()
    {
        await using var site = new AccountSite(false);
        using var browser = await Open(site);
        var children = Enumerable.Range(1, 10).Select(i => Child($"Kid{i}", i)).ToArray();
        await Save(browser, "about", new { name = "Maya", home = "family" });
        await Reject(browser, "children", new { children }, "Return to your current question.");
        await Save(browser, "partner", Child("Luca", 38, "Cooking"));
        Assert.Equal("faith", (await Save(browser, "children", new { children })).Next);
        var before = await Stored(site);
        for (var i = 1; i <= 10; i++)
        {
            Assert.Equal($"Kid{i}", before.Answer($"child{i}-name"));
            Assert.Equal(i < 10 ? "Yes" : "No", before.Answer($"child{i}-more"));
        }
        await Reject(browser, "children", new { children = children.Prepend(Child("Extra", 5)) },
            "You can add up to 10 children.", "children");
        Assert.Equal(JsonSerializer.Serialize(before), JsonSerializer.Serialize(await Stored(site)));
        await Save(browser, "children", new { children = new[] { children[3], children[9] } });
        var after = await Stored(site);
        Assert.Equal("Luca", after.Answer("partner-name"));
        Assert.Equal("Kid4", after.Answer("child1-name"));
        Assert.Equal("Kid10", after.Answer("child2-name"));
        Assert.Null(after.Answer("child3-name"));
        Assert.Equal("No", after.Answer("child2-more"));
    }

    [Fact]
    public async Task APartiallySavedSiblingAndRetiredInterestsSurviveAnOldCursor()
    {
        await using var site = new AccountSite();
        using var browser = await Open(site);
        await Seed(site, new Household(new()
        {
            ["name"] = ["Maya"], ["home"] = ["Me and my kids"],
            ["child1-name"] = ["Leo"], ["child1-age"] = ["8"], ["child1-interests"] = ["Retired"], ["child1-more"] = ["Yes"],
            ["child2-name"] = ["Ada"], ["child2-age"] = ["5"]
        }) { ResumeKey = "child1-name" });
        var read = (await browser.GetFromJsonAsync<Journey>("/api/household"))!;
        Assert.Equal("children", read.Next);
        Assert.Equal(["Ada"], read.Steps.Single(s => s.Key == "child2-name").Values!);
        Assert.Equal(["5"], read.Steps.Single(s => s.Key == "child2-age").Values!);
        Assert.Null(read.Steps.Single(s => s.Key == "child2-interests").Values);
        await Reject(browser, "children", new { children = new[] { Child("Leo", 8), Child("Ada", 5, "Retired") } },
            "Choose an option.", "children[1].interests");
        await Save(browser, "children", new { children = new[] { Child("Leo", 8, "Retired"), Child("Ada", 5) } });
        Assert.Equal("Retired", (await Stored(site)).Answer("child1-interests"));
    }
}
