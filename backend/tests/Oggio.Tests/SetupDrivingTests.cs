// Acceptance Test
// Traces to: L2-022, L2-023, L2-228, L2-230
// Description: Set cars and minutes in one write, reopen them, then change the same answer from Household.
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Oggio.Domain;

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
}
