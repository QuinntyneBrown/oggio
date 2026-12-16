// Acceptance Test
// Traces to: L2-005, L2-006, L2-007, L2-010, L2-224, L2-230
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
        Assert.Equal("next", Assert.Single(response.EnumerateObject()).Name);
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

    [Fact]
    public async Task IndividualKeysAndOldArraysCannotModifyAnExistingHousehold()
    {
        await using var site = new AccountSite(false);
        using var browser = await Start(site);
        var old = Legacy();
        await Seed(site, old);
        foreach (var key in new[] { "name", "home", "partner-name", "partner-age", "partner-interests",
            "child1-name", "child2-age", "child10-interests", "child1-more", "cars", "travel", "drive", "kids" })
        {
            using var response = await browser.PutAsJsonAsync("/api/steps/" + key, new[] { "Ava" });
            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
            Assert.Equal("Return to your current question.", (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("detail").GetString());
        }
        foreach (var key in new[] { "about", "partner", "children", "faith", "location", "driving", "commitments" })
        {
            using var response = await browser.PutAsJsonAsync("/api/steps/" + key, Array.Empty<string>());
            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        }
        Assert.Equal(JsonSerializer.Serialize(old), JsonSerializer.Serialize(await Stored(site)));
    }

    [Fact]
    public async Task ARejectedGroupReturnsFieldErrorsAndLeavesEverySavedAnswerAlone()
    {
        await using var site = new AccountSite(false);
        using var browser = await Start(site);
        var old = Legacy();
        await Seed(site, old);
        async Task Invalid(string key, object body, params string[] fields)
        {
            using var response = await browser.PutAsJsonAsync("/api/steps/" + key, body);
            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
            Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
            var problem = await response.Content.ReadFromJsonAsync<JsonElement>();
            Assert.Equal("Some answers need another look.", problem.GetProperty("detail").GetString());
            var errors = problem.GetProperty("errors");
            Assert.Equal(fields.Order(), errors.EnumerateObject().Select(p => p.Name).Order());
            Assert.All(fields, field => Assert.False(string.IsNullOrWhiteSpace(errors.GetProperty(field)[0].GetString())));
            Assert.Equal(JsonSerializer.Serialize(old), JsonSerializer.Serialize(await Stored(site)));
        }

        var first = new { name = "Leo", age = 8, interests = new[] { "Swimming" } };
        await Invalid("about", new { name = "Changed", home = "other" }, "home");
        await Invalid("about", new { name = " ", home = "solo" }, "name");
        await Invalid("partner", new { name = "", age = 17, interests = new[] { "?" } },
            "partner.name", "partner.age", "partner.interests");
        await Invalid("children", new { children = new[] { first, new { name = "Kai", age = 18, interests = new[] { "?" } } } },
            "children[1].age", "children[1].interests");
        await Invalid("children", new { children = Enumerable.Repeat(first, 11) }, "children");
        await Invalid("faith", new { faith = "Other" }, "faith");
        await Invalid("location", new { place = "Springfield" }, "location");
        await Invalid("location", new { }, "location");
        await Invalid("driving", new { cars = 3, minutes = 61 }, "cars", "minutes");
        using var extra = await browser.PutAsJsonAsync("/api/steps/commitments", new { name = "changed" });
        Assert.Equal(HttpStatusCode.BadRequest, extra.StatusCode);
        Assert.Equal(JsonSerializer.Serialize(old), JsonSerializer.Serialize(await Stored(site)));
    }

    [Fact]
    public async Task OutOfOrderAndExcludedGroupsCannotSkipAQuestion()
    {
        await using var site = new AccountSite(false);
        using var browser = await Start(site);
        await Save(browser, "about", new { name = "Maya", home = "solo" }, "faith");
        var before = JsonSerializer.Serialize(await Stored(site));
        foreach (var key in new[] { "partner", "children", "location", "driving", "commitments" })
        {
            using var response = await browser.PutAsJsonAsync("/api/steps/" + key, new { });
            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
            Assert.Equal("Return to your current question.", (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("detail").GetString());
            Assert.Equal(before, JsonSerializer.Serialize(await Stored(site)));
        }
    }

    [Theory]
    [InlineData("kids", "children", false, true)]
    [InlineData("partner", "partner", true, false)]
    [InlineData("solo", "faith", false, false)]
    public async Task RevisitingAboutKeepsOnlyThePeopleStillAtHome(string home, string next, bool partner, bool children)
    {
        await using var site = new AccountSite(false);
        using var browser = await Start(site);
        var complete = Legacy();
        await Seed(site, complete);
        await Save(browser, "about", new { name = "Mia", home }, next);
        var saved = await Stored(site);
        Assert.Equal("Mia", saved.Answer("name"));
        Assert.Equal(partner, saved.Answers.Keys.Any(key => key.StartsWith("partner-", StringComparison.Ordinal)));
        Assert.Equal(children, saved.Answers.Keys.Any(key => key.StartsWith("child", StringComparison.Ordinal)));
        foreach (var (key, value) in complete.Answers)
        {
            if (key is "name" or "partner" or "kids") continue;
            if (!partner && key.StartsWith("partner-", StringComparison.Ordinal)) continue;
            if (!children && key.StartsWith("child", StringComparison.Ordinal)) continue;
            Assert.Equal(value, saved.Answers[key]);
        }
        Assert.Equal(complete.Home, saved.Home);
        var reopened = await Read(browser);
        Assert.Equal(next, reopened.Next);
        Assert.Equal("Mia", reopened.Steps.Single(step => step.Key == "name").Values!.Single());
    }

    [Theory]
    [InlineData(1, "Ada", "0", null)]
    [InlineData(2, "Leo", "8", "Swimming")]
    public async Task RemovingEitherCardLeavesOnlyItsSibling(int removed, string name, string age, string? interest)
    {
        await using var site = new AccountSite(false);
        using var browser = await Start(site);
        await Seed(site, Legacy());
        string[] interests = interest is null ? [] : [interest];
        var kept = new { name, age = int.Parse(age, System.Globalization.CultureInfo.InvariantCulture), interests, previousIndex = 3 - removed };
        await Save(browser, "children", new { children = new[] { kept } }, "faith");
        var saved = await Stored(site);
        Assert.Equal(name, saved.Answer("child1-name"));
        Assert.Equal(age, saved.Answer("child1-age"));
        Assert.Equal(interests, saved.Answers["child1-interests"]);
        Assert.Equal("No", saved.Answer("child1-more"));
        Assert.DoesNotContain(saved.Answers.Keys, key => key.StartsWith("child2-", StringComparison.Ordinal));
        Assert.Equal("Luca", saved.Answer("partner-name"));
        Assert.Equal(120, saved.TravelLimit());
    }

    [Fact]
    public async Task MultipleFieldErrorsUseTheirOwnCopyAndAValidRetryReplacesOnlyThatGroup()
    {
        await using var site = new AccountSite(false);
        using var browser = await Start(site);
        var old = Legacy();
        await Seed(site, old);
        async Task Reject(string key, object answer, params (string Field, string Message)[] expected)
        {
            using var response = await browser.PutAsJsonAsync("/api/steps/" + key, answer);
            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
            var problem = await response.Content.ReadFromJsonAsync<JsonElement>();
            Assert.Equal("Some answers need another look.", problem.GetProperty("detail").GetString());
            var fields = problem.GetProperty("errors");
            Assert.Equal(expected.Length, fields.EnumerateObject().Count());
            foreach (var (field, message) in expected)
                Assert.Equal(message, Assert.Single(fields.GetProperty(field).EnumerateArray()).GetString());
            Assert.Equal(JsonSerializer.Serialize(old), JsonSerializer.Serialize(await Stored(site)));
        }

        await Reject("about", new { name = " ", home = "invalid" },
            ("name", "Add your first name so we know what to call you."), ("home", "Choose an option."));
        await Reject("partner", new { name = " ", age = 17, interests = new[] { "Unknown" } },
            ("partner.name", "Add a name so we know what to call them."),
            ("partner.age", "Enter an age from 18 to 120."), ("partner.interests", "Choose an option."));
        var first = new { name = "Leo", age = 9, interests = new[] { "Science" } };
        var second = new { name = "", age = 18, interests = new[] { "Swimming" } };
        await Reject("children", new { children = new[] { first, second } },
            ("children[1].name", "Add a name so we know what to call them."),
            ("children[1].age", "Enter an age from 0 to 17."));
        await Reject("location", new { place = "Springfield" },
            ("location", "Try a supported city, postal code or device location."));
        await Reject("faith", new { faith = "Invalid" }, ("faith", "Choose an option."));
        await Reject("driving", new { cars = -1, minutes = 61 },
            ("cars", "Choose an option."), ("minutes", "Choose an option."));

        var fixedCard = new { name = "Ada", age = 1, interests = second.interests };
        await Save(browser, "children", new { children = new[] { first, fixedCard } }, "faith");
        var saved = await Stored(site);
        Assert.Equal("Maya", saved.Answer("name"));
        Assert.Equal("Luca", saved.Answer("partner-name"));
        Assert.Equal("9", saved.Answer("child1-age"));
        Assert.Equal("Science", saved.Answer("child1-interests"));
        Assert.Equal("Ada", saved.Answer("child2-name"));
        Assert.Equal("1", saved.Answer("child2-age"));
        Assert.Equal("Swimming", saved.Answer("child2-interests"));
    }
}
