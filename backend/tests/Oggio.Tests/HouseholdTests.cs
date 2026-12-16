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
    public async Task ValidatesEachQuestionBeforeMovingToTheNext()
    {
        await using var host = new FamilyHost();
        using var browser = host.Browser();
        await browser.PostAsync("/api/household", null);
        const string choose = "Choose an option.";
        await Reject("home", "Return to your current question.", "Just me");
        foreach (var name in new[] { " ", "Maya Rose", "1234", new string('a', 41) })
            await Reject("name", "Enter just a first name.", name);
        var home = await Save("name", "home", "  Maya  ");
        Assert.Equal("Maya", host.Store.Families.Values.Single().Answer("name"));
        Assert.Equal(["Just me", "Me and a partner", "Me and my kids", "Me, a partner and kids"], home.Steps.Last().Options!);
        await Reject("home", choose);
        await Reject("home", choose, "With a partner");
        await Reject("home", choose, "Just me", "Me and my kids");
        await Save("home", "partner-name", "Me and a partner");
        await Save("partner-name", "partner-age", "Luca");
        foreach (var age in new[] { "17", "121", "abc", "" })
            await Reject("partner-age", "Enter an age from 18 to 120.", age);
        var interests = await Save("partner-age", "partner-interests", "38");
        Assert.Equal(15, interests.Steps.Last().Options!.Length);
        await Reject("partner-interests", choose);
        await Reject("partner-interests", choose, "Music");
        await Reject("partner-interests", choose, "Swimming", "");
        var faith = await Save("partner-interests", "faith", "Cycling", "Live music");
        Assert.Equal(["Christian", "Catholic", "Jewish", "Muslim", "Hindu", "Sikh", "Buddhist", "Something else", "No faith"],
            faith.Steps.Last().Options!);
        await Reject("faith", choose, "Other");
        await Reject("faith", choose, "");
        await Save("home", "child1-name", "Me and my kids");
        await Save("child1-name", "child1-age", "Leo");
        foreach (var age in new[] { "-1", "18", "abc", "" })
            await Reject("child1-age", "Enter an age from 0 to 17.", age);
        await Save("child1-age", "child1-interests", "0");
        await Reject("child1-interests", choose);
        await Save("child1-interests", "child1-more", "Books");
        await Save("child1-more", "faith", "No");
        await Save("faith", "location");
        await Save("location", "driving", "Toronto");
        await Reject("cars", choose, "Three");
        await Save("cars", "travel", "None");
        await Save("travel", "commitments", "25");
        await Save("commitments", null);
        var revisit = await Save("name", "home", "Mia");
        Assert.Equal(["Me and my kids"], revisit.Steps.Last().Values!);

        async Task<Journey> Save(string key, string? next, params string[] values)
        {
            var response = await browser.PutAsJsonAsync("/api/steps/" + key, values);
            var journey = (await response.EnsureSuccessStatusCode().Content.ReadFromJsonAsync<Journey>())!;
            Assert.Equal(next, journey.Next);
            return journey;
        }

        async Task Reject(string key, string detail, params string[] values)
        {
            var result = await browser.PutAsJsonAsync("/api/steps/" + key, values);
            Assert.Equal(HttpStatusCode.BadRequest, result.StatusCode);
            Assert.Equal("application/problem+json", result.Content.Headers.ContentType?.MediaType);
            Assert.Equal(detail, (await result.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("detail").GetString());
        }
    }
    private static async Task<string?> Next(HttpResponseMessage response) =>
        (await response.EnsureSuccessStatusCode().Content.ReadFromJsonAsync<JsonElement>()).GetProperty("next").GetString();
}
