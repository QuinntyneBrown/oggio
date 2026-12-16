// Acceptance Test
// Traces to: L2-035
// Description: Check the household's local date, one-way travel boundary and first forecast pick.
using System.Net.Http.Json;
using System.Text.Json;
using Oggio.Domain;

namespace Oggio.Tests;

public class NothingTodayTests
{
    [Theory]
    [InlineData("One", "drive", 45.507, 45.51)]
    [InlineData("None", "walk", 45.4325, 45.433)]
    public async Task CountsNearbySessionsBeforeAgeExclusions(string cars, string mode, double at25, double at26)
    {
        var now = DateTimeOffset.Parse("2026-07-11T12:00:00Z");
        var session = new Listing("Art workshop", now.AddHours(3), now.AddHours(4), "Vanier branch", 45.42, -75.70,
            "https://example.org/art", 0, 8, 12, [], now);
        // 03:59 UTC is still Saturday in Ottawa. The next minute belongs to Sunday's forecast.
        var midnight = DateTimeOffset.Parse("2026-07-12T04:00:00Z");
        await using var host = new FamilyHost(new FakeListings(
            session, session with { Title = " ART  workshop ", Venue = "Vanier\t BRANCH" },
            session with { Title = "Drama", Latitude = at25 },
            session with { Title = "Skating", Latitude = at26 },
            session with { Start = midnight.AddMinutes(-1), End = midnight.AddHours(1) },
            session with { Title = "Songs", Start = midnight, End = midnight.AddHours(1), MinAge = 0, Interests = ["Music"] }));
        using var browser = await Open(host, cars);

        await Check(25, 3);
        await Check(30, 4);
        await Check(20, 2);

        async Task Check(int limit, int expected)
        {
            (await browser.PutAsJsonAsync("/api/steps/driving", new { cars = cars == "None" ? 0 : 1, minutes = limit })).EnsureSuccessStatusCode();
            (await browser.PutAsJsonAsync("/api/steps/commitments", new { })).EnsureSuccessStatusCode();
            var today = await browser.GetFromJsonAsync<JsonElement>("/api/today");
            Assert.Equal("2026-07-11", today.GetProperty("date").GetString());
            Assert.Empty(today.GetProperty("picks").EnumerateArray());
            Assert.Equal(expected, today.GetProperty("checkedCount").GetInt32());
            Assert.Equal(limit, today.GetProperty("travelLimit").GetInt32());
            Assert.Equal(mode, today.GetProperty("travelMode").GetString());

            var week = await browser.GetFromJsonAsync<OutingDay[]>("/api/forecast?days=7");
            Assert.Equal(expected, week![0].CheckedCount);
            Assert.Empty(week[0].Picks);
            Assert.Equal(new DateOnly(2026, 7, 12), week[1].Date);
            Assert.Equal(1, week[1].CheckedCount);
            var pick = Assert.Single(week[1].Picks);
            Assert.Equal("Songs", pick.Title);
            Assert.Contains("Ada loves music", pick.Reason);
        }
    }

    [Fact]
    public async Task EmptyCatalogReportsZeroAndTheActualLegacyLimit()
    {
        await using var host = new FamilyHost(new FakeListings());
        using var browser = await Open(host, "One");
        var today = await browser.GetFromJsonAsync<JsonElement>("/api/today");
        Assert.Equal(0, today.GetProperty("checkedCount").GetInt32());
        Assert.Equal(120, today.GetProperty("travelLimit").GetInt32());
        Assert.Empty(today.GetProperty("picks").EnumerateArray());
        var week = await browser.GetFromJsonAsync<OutingDay[]>("/api/forecast?days=7");
        Assert.All(week!, day => Assert.Empty(day.Picks));
    }

    private static async Task<HttpClient> Open(FamilyHost host, string cars)
    {
        var browser = host.Browser();
        (await browser.PostAsync("/api/household", null)).EnsureSuccessStatusCode();
        host.Store.Families[host.Store.Families.Keys.Single()] = new(new()
        {
            ["name"] = ["Maya"], ["partner"] = ["On my own"], ["kids"] = ["Yes"],
            ["child1-name"] = ["Ada"], ["child1-age"] = ["5"], ["child1-interests"] = ["Music"],
            ["child1-more"] = ["No"], ["faith"] = [], ["location"] = ["45.42", "-75.7", "America/Toronto"],
            ["cars"] = [cars], ["drive"] = ["90+ minutes"], ["commitments"] = []
        }, new(45.42, -75.7, "America/Toronto"));
        return browser;
    }
}
