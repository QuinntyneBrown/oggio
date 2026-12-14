// Acceptance Test
// Traces to: L2-064, L2-065, L2-011
// Description: Edit a completed household, resume new questions and rank the very next request.
using System.Net;
using System.Net.Http.Json;
using Oggio.Domain;

namespace Oggio.Tests;

public class ChangeAnswerTests
{
    private static async Task<HttpClient> Open(FamilyHost host)
    {
        var browser = host.Browser();
        (await browser.PostAsync("/api/household", null)).EnsureSuccessStatusCode();
        // A household saved before the combined home question and travel slider.
        host.Store.Families[host.Store.Families.Keys.Single()] = new(new()
        {
            ["name"] = ["Maya"], ["partner"] = ["On my own"], ["kids"] = ["No"],
            ["faith"] = ["Catholic"], ["location"] = ["45.42", "-75.7", "America/Toronto"],
            ["cars"] = ["One"], ["drive"] = ["90+ minutes"], ["commitments"] = []
        }, new(45.42, -75.7, "America/Toronto"));
        return browser;
    }

    private static async Task<Journey> Edit(HttpClient browser, string key, params string[] values)
    {
        var save = await browser.PutAsJsonAsync($"/api/steps/{key}?returnToHousehold=true", values);
        return (await save.EnsureSuccessStatusCode().Content.ReadFromJsonAsync<Journey>())!;
    }

    [Fact]
    public async Task UpdatesAndRemovesFaithWithoutReplayingLaterQuestions()
    {
        await using var host = new FamilyHost();
        using var browser = await Open(host);
        var changed = await Edit(browser, "faith", "Hindu");
        Assert.Null(changed.Next);
        Assert.Equal("Hindu", Assert.Single(changed.Steps.Single(s => s.Key == "faith").Values!));
        Assert.Equal("Ottawa", changed.PlaceName);
        Assert.Equal(120, changed.TravelLimit);

        Assert.Null((await Edit(browser, "faith")).Next);
        var reloaded = await browser.GetFromJsonAsync<Journey>("/api/household");
        Assert.Empty(reloaded!.Steps.Single(s => s.Key == "faith").Values!);
        Assert.Null(reloaded.Next);
        var ordinary = await browser.PutAsJsonAsync("/api/steps/faith", new[] { "Christian" });
        Assert.Equal("location", (await ordinary.Content.ReadFromJsonAsync<Journey>())!.Next);
        var bypass = await browser.PutAsJsonAsync("/api/steps/faith?returnToHousehold=true", Array.Empty<string>());
        Assert.Equal(HttpStatusCode.BadRequest, bypass.StatusCode);
    }

    [Fact]
    public async Task AppliesTheSavedTravelLimitToTheNextPick()
    {
        var now = DateTimeOffset.Parse("2026-07-11T12:00:00Z");
        var eventAt25Minutes = new Listing("Music", now.AddHours(3), now.AddHours(4), "Park", 45.507, -75.7,
            "https://example.org/music", 0, 8, 12, ["Music"], now);
        await using var host = new FamilyHost(new FakeListings(eventAt25Minutes));
        using var browser = await Open(host);

        Assert.Null((await Edit(browser, "travel", "25")).Next);
        var today = await browser.GetFromJsonAsync<OutingDay>("/api/today");
        Assert.Equal(25, Assert.Single(today!.Picks).Minutes);
        Assert.Null((await Edit(browser, "travel", "20")).Next);
        Assert.Empty((await browser.GetFromJsonAsync<OutingDay>("/api/today"))!.Picks);
        Assert.Empty((await browser.GetFromJsonAsync<OutingDay[]>("/api/forecast?days=7"))![0].Picks);
        Assert.DoesNotContain("drive", host.Store.Families.Values.Single().Answers.Keys);
    }
}
