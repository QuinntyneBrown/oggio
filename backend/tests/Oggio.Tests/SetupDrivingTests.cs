// Acceptance Test
// Traces to: L2-022, L2-023, L2-024, L2-228, L2-230
// Description: Set cars and minutes in one write, reopen them, then change the same answer from Household.
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Oggio.Domain;
using Oggio.Infrastructure;

namespace Oggio.Tests;

public class SetupDrivingTests
{
    private static async Task<Journey> Save(HttpClient browser, string key, object body)
    {
        using var response = await browser.PutAsJsonAsync("/api/steps/" + key, body);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<Journey>())!;
    }

    private static async Task<HttpClient> Open(AccountSite site)
    {
        var browser = site.Browser();
        using var creation = await browser.PostAsync("/api/household", null);
        creation.EnsureSuccessStatusCode();
        await Save(browser, "about", new { name = "Maya", home = "solo" });
        await Save(browser, "faith", Array.Empty<string>());
        var next = await Save(browser, "location", new[] { "Ottawa" });
        Assert.Equal("driving", next.Next);
        return browser;
    }

    private static async Task<Household> Stored(AccountSite site)
    {
        await using var db = site.Database();
        return JsonSerializer.Deserialize<Household>((await db.Families.SingleAsync()).Data)!;
    }

    [Theory]
    [InlineData(0, "None", 5)]
    [InlineData(1, "One", 25)]
    [InlineData(2, "Two or more", 60)]
    public async Task SetupAndHouseholdWriteAndRestoreTheSameAnswer(int cars, string label, int minutes)
    {
        await using var site = new AccountSite(false);
        using var browser = await Open(site);
        var before = await browser.GetFromJsonAsync<Journey>("/api/household");
        Assert.Equal("driving", before!.Next);
        Assert.Null((await Stored(site)).Answer("cars"));
        var saved = await Save(browser, "driving", new { cars, minutes });
        Assert.Equal("commitments", saved.Next);
        var row = await Stored(site);
        Assert.Equal(label, row.Answer("cars"));
        Assert.Equal(minutes, row.TravelLimit());
        var read = await browser.GetFromJsonAsync<Journey>("/api/household");
        Assert.Equal("commitments", read!.Next);
        Assert.Equal(label, read.Steps.Single(step => step.Key == "cars").Values!.Single());
        Assert.Equal(minutes.ToString(), read.Steps.Single(step => step.Key == "travel").Values!.Single());

        Assert.Null((await Save(browser, "commitments", Array.Empty<string>())).Next);
        var edit = await Save(browser, "driving?returnToHousehold=true", new { cars = 0, minutes = 45 });
        Assert.Null(edit.Next);
        var restored = await browser.GetFromJsonAsync<Journey>("/api/household");
        Assert.Null(restored!.Next);
        Assert.Equal("None", restored.Steps.Single(step => step.Key == "cars").Values!.Single());
        Assert.Equal(45, restored.TravelLimit);
        Assert.Equal(45, (await Stored(site)).TravelLimit());
    }

    [Fact]
    public async Task NeitherFieldChangesWhenEitherValueIsRejected()
    {
        await using var site = new AccountSite(false);
        using var browser = await Open(site);
        await Save(browser, "driving", new { cars = 2, minutes = 30 });
        var original = JsonSerializer.Serialize(await Stored(site));

        async Task Reject(object body, string key)
        {
            using var response = await browser.PutAsJsonAsync("/api/steps/driving", body);
            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
            var problem = await response.Content.ReadFromJsonAsync<JsonElement>();
            Assert.Equal("Some answers need another look.", problem.GetProperty("detail").GetString());
            Assert.Equal("Choose an option.", problem.GetProperty("errors").GetProperty(key)[0].GetString());
            Assert.Equal(original, JsonSerializer.Serialize(await Stored(site)));
        }

        foreach (var cars in new object?[] { null, -1, 3, 1.5, "1", "None", true })
            await Reject(new { cars, minutes = 10 }, "cars");
        foreach (var minutes in new object?[] { null, -5, 0, 3, 17, 25.5, 59, 65, 120, "25", false })
            await Reject(new { cars = 0, minutes }, "minutes");
        await Reject(new { minutes = 5 }, "cars");
        await Reject(new { cars = 1 }, "minutes");
    }

    [Fact]
    public void EveryBrowserDistanceRoundsTheLimitOfTheRealTravelModel()
    {
        using var examples = typeof(SetupDrivingTests).Assembly.GetManifestResourceStream(
            "Oggio.Tests.Fixtures.travel-reach.json")!;
        var rows = JsonSerializer.Deserialize<Dictionary<string, int>[]>(examples)!;
        Assert.Equal(Enumerable.Range(1, 12).Select(i => i * 5), rows.Select(row => row["minutes"]));
        var travel = new StraightLine(LocalData.Load());
        var origin = new Place(45, -75, "America/Toronto");
        var venue = new Listing("Show", default, default, "Park", 45, -75,
            "https://example.org/event", null, 0, 12, [], null);
        foreach (var row in rows)
        foreach (var walk in new[] { false, true })
        {
            // Find the furthest reachable venue without copying the client formula.
            var near = origin.Latitude;
            var far = near + 1;
            for (var i = 0; i < 32; i++)
            {
                var latitude = (near + far) / 2;
                if (travel.Minutes(origin, venue with { Latitude = latitude }, walk) <= row["minutes"])
                    near = latitude;
                else
                    far = latitude;
            }
            var reach = origin.KilometresTo(near, origin.Longitude);
            Assert.Equal(Math.Max(1, (int)Math.Round(reach, MidpointRounding.AwayFromZero)), row[walk ? "walking" : "driving"]);
        }
    }

    [Theory]
    [InlineData("None", null, 20)]
    [InlineData("One", "15 minutes", 15)]
    [InlineData("Two or more", "30 minutes", 30)]
    [InlineData("One", "60 minutes", 60)]
    [InlineData("Two or more", "90+ minutes", 120)]
    public async Task AnOlderLimitSurvivesRevisitingTheCarsQuestion(string cars, string? band, int minutes)
    {
        await using var site = new AccountSite(false);
        using var browser = await Open(site);
        var original = await Stored(site);
        original.Answers["cars"] = [cars];
        if (band != null) original.Answers["drive"] = [band];
        await using (var db = site.Database())
        {
            var row = await db.Families.SingleAsync();
            row.Data = JsonSerializer.Serialize(original with { ResumeKey = "cars" });
            await db.SaveChangesAsync();
        }
        var read = await browser.GetFromJsonAsync<Journey>("/api/household");
        Assert.Equal("driving", read!.Next);
        Assert.Equal(cars, read.Steps.Single(step => step.Key == "cars").Values!.Single());
        Assert.Equal(minutes, read.TravelLimit);
        Assert.Null((await Stored(site)).Answer("travel"));

        var count = cars == "None" ? 0 : cars == "One" ? 1 : 2;
        await Save(browser, "driving", new { cars = count, minutes });
        var saved = await Stored(site);
        Assert.Equal(minutes, saved.TravelLimit());
        Assert.Equal(cars, saved.Answer("cars"));
        Assert.Null(saved.Answer("drive"));
        await Save(browser, "driving", new { cars = count, minutes = 35 });
        Assert.Equal(35, (await Stored(site)).TravelLimit());
    }
}
