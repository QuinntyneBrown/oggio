// Acceptance Test
// Traces to: L2-416
// Description: Top 10 for you this week ranks the household's best events of the next seven days, without today's picks.
using System.Net.Http.Json;
using System.Text.Json;
using Oggio.Domain;

namespace Oggio.Tests;

public class TodayTopTests
{
    // 08:00 on Saturday 11 July in Ottawa, the fixture's clock.
    private static readonly DateTimeOffset Now = DateTimeOffset.Parse("2026-07-11T12:00:00Z");
    private const string Url = "/api/today/top";

    private static Listing Outing(string title, int day, int hour, string interest = "Swimming") =>
        new(title, Now.AddDays(day).AddHours(hour), Now.AddDays(day).AddHours(hour + 1), "Hall " + title, 45.46, -75.7,
            "https://example.org/" + title.Replace(' ', '-'), 0, 0, 12, [interest], Now);

    private static async Task<HttpClient> Open(FamilyHost host)
    {
        var browser = host.Browser();
        (await browser.PostAsync("/api/household", null)).EnsureSuccessStatusCode();
        host.Store.Families[host.Store.Families.Keys.Single()] = new(new()
        {
            ["name"] = ["Maya"], ["partner"] = ["On my own"], ["kids"] = ["Yes"],
            ["child1-name"] = ["Ada"], ["child1-age"] = ["5"], ["child1-interests"] = [],
            ["child1-more"] = ["No"], ["faith"] = [], ["location"] = ["45.42", "-75.7", "America/Toronto"],
            ["cars"] = ["One"], ["travel"] = ["30"], ["commitments"] = []
        }, new(45.42, -75.7, "America/Toronto"));
        return browser;
    }

    private static Listing[] Week() =>
    [
        .. Enumerable.Range(0, 7).SelectMany(day => new[]
        {
            Outing($"Swim day {day}", day, 2), Outing($"Farm day {day}", day, 4, "Animals"),
        }),
        Outing("Next fortnight", 8, 2),
    ];

    [Fact]
    public async Task RanksUpToTenEventsOfTheWeekWithoutTodaysPicks()
    {
        await using var host = new FamilyHost(new FakeListings(Week()));
        using var browser = await Open(host);
        var picks = (await browser.GetFromJsonAsync<JsonElement>("/api/today")).GetProperty("picks")
            .EnumerateArray().Select(p => p.GetProperty("id").GetString()).ToArray();
        Assert.NotEmpty(picks);

        var response = await browser.GetAsync(Url);
        response.EnsureSuccessStatusCode();
        Assert.Equal("no-store, private", string.Join(", ", response.Headers.CacheControl!.ToString().Split(", ").Order()));
        var body = await response.Content.ReadAsStringAsync();
        var events = JsonSerializer.Deserialize<JsonElement>(body).GetProperty("events").EnumerateArray().ToArray();

        Assert.Equal(10, events.Length);
        var ids = events.Select(e => e.GetProperty("id").GetString()).ToArray();
        Assert.Equal(ids.Distinct(), ids);
        Assert.DoesNotContain(ids, picks.Contains);
        Assert.DoesNotContain(events, e => e.GetProperty("title").GetString() == "Next fortnight");
        // Each is a carousel card, vibes included (L2-140 criterion 8, L2-415).
        Assert.All(events, e => Assert.True(e.TryGetProperty("vibes", out _) && e.TryGetProperty("venue", out _)));
        // The same household, catalogue and clock give the same answer (criterion 8).
        Assert.Equal(body, await browser.GetStringAsync(Url));
    }

    [Fact]
    public async Task IsEmptyWithFewerThanThreeEvents()
    {
        await using var host = new FamilyHost(new FakeListings(Outing("Swim one", 0, 2), Outing("Swim two", 0, 4),
            Outing("Swim three", 1, 2), Outing("Swim four", 2, 2)));
        using var browser = await Open(host);
        Assert.NotEmpty((await browser.GetFromJsonAsync<JsonElement>("/api/today")).GetProperty("picks").EnumerateArray());
        var top = await browser.GetFromJsonAsync<JsonElement>(Url);
        Assert.Empty(top.GetProperty("events").EnumerateArray());
    }
}
