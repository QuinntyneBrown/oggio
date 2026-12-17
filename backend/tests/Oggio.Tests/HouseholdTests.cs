// Acceptance Test
// Traces to: L2-001, L2-005, L2-006, L2-007, L2-010, L2-012, L2-013, L2-014, L2-015, L2-016, L2-017, L2-022, L2-030, L2-071, L2-230
// Description: Validate each setup answer, revisit the saved path and reject a deleted household's cookie.
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Oggio.Application.Households;
using Oggio.Domain;
using Oggio.Infrastructure;
namespace Oggio.Tests;

public class HouseholdTests
{
    [Theory]
    [InlineData("solo", "Just me", "faith")]
    [InlineData("partner", "Me and a partner", "partner")]
    [InlineData("kids", "Me and my kids", "children")]
    [InlineData("family", "Me, a partner and kids", "partner")]
    public async Task AboutSavesBothAnswersTogetherAndResumesOnTheRightPath(string home, string label, string next)
    {
        await using var host = new FamilyHost();
        using var browser = host.Browser();
        const string path = "/api/steps/about";
        (await browser.PostAsync("/api/household", null)).EnsureSuccessStatusCode();
        foreach (var invalid in new[] { new { name = "Maya Rose", home }, new { name = "Maya", home = "unknown" } })
        {
            Assert.Equal(HttpStatusCode.BadRequest, (await browser.PutAsJsonAsync(path, invalid)).StatusCode);
            Assert.Empty(host.Store.Families.Values.Single().Answers);
        }
        Assert.Equal(next, await Next(await browser.PutAsJsonAsync(path, new { name = " Maya ", home })));
        var resumed = await browser.GetFromJsonAsync<Journey>("/api/household");
        Assert.Equal(next, resumed!.Next);
        Assert.Equal(["Maya"], resumed.Steps[0].Values!);
        Assert.Equal([label], resumed.Steps[1].Values!);
    }

    [Fact]
    public async Task ResumesAndErasesAnAnonymousFamily()
    {
        await using var host = new FamilyHost();
        using var browser = host.Browser();
        var open = await browser.PostAsync("/api/household", null);
        open.EnsureSuccessStatusCode();
        var cookie = open.Headers.GetValues("Set-Cookie").Single();
        foreach (var attribute in new[] { "secure", "httponly", "samesite=lax", "max-age" })
            Assert.Contains(attribute, cookie, StringComparison.OrdinalIgnoreCase);
        Assert.Equal("about", await Next(open));
        Assert.Equal("faith", await Next(await browser.PutAsJsonAsync("/api/steps/about", new { name = "Ada", home = "solo" })));
        Assert.Equal("faith", await Next(await browser.GetAsync("/api/household")));
        Assert.Equal("faith", await Next(await browser.PostAsync("/api/household", null)));
        using var other = host.Browser();
        Assert.Equal(HttpStatusCode.Unauthorized, (await other.GetAsync("/api/household")).StatusCode);
        other.DefaultRequestHeaders.Add("Cookie", cookie.Split(';')[0]);
        Assert.Equal("faith", await Next(await other.GetAsync("/api/household")));
        Assert.Single(host.Store.Families);
        var deleted = await browser.DeleteAsync("/api/household");
        Assert.Equal(HttpStatusCode.NoContent, deleted.StatusCode);
        Assert.Contains("expires=Thu, 01 Jan 1970", deleted.Headers.GetValues("Set-Cookie").Single(), StringComparison.OrdinalIgnoreCase);
        Assert.Empty(host.Store.Families);
        foreach (var path in new[] { "/api/household", "/api/today", "/api/forecast?days=7", "/api/commitments" })
            Assert.Equal(HttpStatusCode.Unauthorized, (await other.GetAsync(path)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await other.PutAsJsonAsync("/api/steps/about", new { name = "Ada", home = "solo" })).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await other.DeleteAsync("/api/household")).StatusCode);
    }

    [Fact]
    public async Task ErasesTheEntireHouseholdRowAndLeavesOtherHouseholdsIntact()
    {
        await using var db = new FamilyDb(new DbContextOptionsBuilder<FamilyDb>().UseSqlite("Data Source=:memory:").Options);
        await db.Database.OpenConnectionAsync();
        await db.Database.EnsureCreatedAsync();
        var store = new Households(db);
        var home = LocalData.Load().Places["Toronto"];
        var family = new Household(new() { ["name"] = ["Maya"], ["location"] = home.Coordinates(), ["faith"] = ["Catholic"] }, home)
        {
            Plans = [new(Guid.NewGuid(), "Swimming", "Monday", "10:00", "11:00", "Maya")]
        };
        await store.Save("first", family, default);
        await store.Save("other", new(new() { ["name"] = ["Leo"] }), default);
        db.ChangeTracker.Clear();
        var saved = (await store.Find("first", default))!;
        Assert.Equal(family.Home, saved.Home);
        Assert.Equal(family.Plans, saved.Plans);
        Assert.Equal("Catholic", saved.Answer("faith"));
        db.ChangeTracker.Clear();
        var delete = new DeleteHouseholdHandler(store);
        await delete.Handle(new("first"), default);
        Assert.Equal("other", (await db.Families.SingleAsync()).Id);
        Assert.Equal("Leo", (await store.Find("other", default))!.Answer("name"));
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => delete.Handle(new("first"), default));
    }

    [Fact]
    public async Task ValidatesEachGroupBeforeMovingToTheNext()
    {
        await using var host = new FamilyHost();
        using var browser = host.Browser();
        var start = await (await browser.PostAsync("/api/household", null)).Content.ReadFromJsonAsync<Journey>();
        Assert.Equal(["Just me", "Me and a partner", "Me and my kids", "Me, a partner and kids"], start!.Steps.Last().Options!);
        const string choose = "Choose an option.";
        await Reject("about", new { name = " ", home = "solo" }, "name", "Add your first name so we know what to call you.");
        foreach (var name in new[] { "Maya Rose", "1234", new string('a', 41) })
            await Reject("about", new { name, home = "solo" }, "name", "Enter just a first name.");
        await Reject("about", new { name = "Maya" }, "home", choose);
        await Reject("about", new { name = "Maya", home = "With a partner" }, "home", choose);
        await Reject("about", new { name = "Maya", home = new[] { "solo", "kids" } }, "home", choose);
        var partner = await Save("about", "partner", new { name = "  Maya  ", home = "partner" });
        Assert.Equal("Maya", host.Store.Families.Values.Single().Answer("name"));
        Assert.Equal(16, partner.Steps.Last().Options!.Length);
        object Person(object age, params string[] interests) => new { name = "Luca", age, interests };
        foreach (var age in new object[] { 17, 121, "abc", "" })
            await Reject("partner", Person(age), "partner.age", "Enter an age from 18 to 120.");
        await Reject("partner", new { name = "Luca", age = 38 }, "partner.interests", choose);
        await Reject("partner", Person(38, "Music"), "partner.interests", choose);
        await Reject("partner", Person(38, "Swimming", ""), "partner.interests", choose);
        var faith = await Save("partner", "faith", Person(38, "Cycling", "Live music"));
        Assert.Equal(["Christian", "Catholic", "Jewish", "Muslim", "Hindu", "Sikh", "Buddhist", "Something else", "No faith"],
            faith.Steps.Last().Options!);
        await Reject("faith", new { faith = "Other" }, "faith", choose);
        await Reject("faith", new { faith = "" }, "faith", choose);
        await Save("about", "children", new { name = "Maya", home = "kids" });
        foreach (var age in new object[] { -1, 18, "abc", "" })
            await Reject("children", new { children = new[] { Person(age) } }, "children[0].age", "Enter an age from 0 to 17.");
        await Reject("children", new { children = new[] { new { name = "Leo", age = 0 } } }, "children[0].interests", choose);
        await Save("children", "faith", new { children = new[] { Person(0, "Books") } });
        await Save("faith", "location", new { faith = (string?)null });
        await Save("location", "driving", new { place = "Toronto" });
        await Reject("driving", new { cars = 3, minutes = 25 }, "cars", choose);
        await Save("driving", "commitments", new { cars = 0, minutes = 25 });
        await Save("commitments", null, new { });
        var revisit = await Save("about", "children", new { name = "Mia", home = "kids" });
        Assert.Equal(["Me and my kids"], revisit.Steps.Single(s => s.Key == "home").Values!);
        Assert.Equal(["Luca"], revisit.Steps.Single(s => s.Key == "child1-name").Values!);

        async Task<Journey> Save(string key, string? next, object values)
        {
            using var response = await browser.PutAsJsonAsync("/api/steps/" + key, values);
            var journey = await response.ReadSaved(browser);
            Assert.Equal(next, journey.Next);
            return journey;
        }

        async Task Reject(string key, object values, string field, string detail)
        {
            using var result = await browser.PutAsJsonAsync("/api/steps/" + key, values);
            Assert.Equal(HttpStatusCode.BadRequest, result.StatusCode);
            Assert.Equal("application/problem+json", result.Content.Headers.ContentType?.MediaType);
            var problem = await result.Content.ReadFromJsonAsync<JsonElement>();
            Assert.Equal("Some answers need another look.", problem.GetProperty("detail").GetString());
            Assert.Equal(detail, problem.GetProperty("errors").GetProperty(field)[0].GetString());
        }
    }
    private static async Task<string?> Next(HttpResponseMessage response) =>
        (await response.EnsureSuccessStatusCode().Content.ReadFromJsonAsync<JsonElement>()).GetProperty("next").GetString();
}
