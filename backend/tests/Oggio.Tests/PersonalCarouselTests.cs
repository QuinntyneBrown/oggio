// Acceptance Test
// Traces to: L2-244, L2-245
// Description: Today offers events like a saved one, and evenings for two after a recorded sitter date.
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Oggio.Application;
using Oggio.Domain;

namespace Oggio.Tests;

public class PersonalCarouselTests
{
    private const string Admin = "https://admin.oggio.ca/api/admin/carousels";
    private const string Family = "https://oggio.ca/api/today/carousels";
    private static readonly DateTimeOffset Now = new(2026, 12, 18, 15, 0, 0, TimeSpan.Zero);

    private static Listing Event(string title, double hours, int minAge, params string[] interests) => new(title,
        Now.AddHours(hours), Now.AddHours(hours + 1), title + " hall", 43.65, -79.38,
        "https://example.org/" + Uri.EscapeDataString(title), 0, minAge, 120, interests, Now);

    // Toronto is five hours behind: 7 hours from now is 17:00 at home.
    private static readonly Listing[] Listings =
    [
        .. Enumerable.Range(0, 8).Select(i => Event("Swim " + i, 2 + i * 0.25, 0, "Swimming")),
        Event("Plain walk", 3, 0),
        .. Enumerable.Range(0, 4).Select(i => Event("Grown-up " + i, 7 + i * 0.5, 19, "Cooking")),
        Event("Too early", 6.75, 19, "Cooking"),
        Event("Teen night", 8, 15, "Cooking")
    ];

    private static AdminApiTests.Site Site()
    {
        var site = new AdminApiTests.Site(extend: builder => builder.ConfigureServices(services =>
            services.AddSingleton<IListings>(new FakeListings(Listings))));
        site.Clock.Set(Now);
        return site;
    }

    private static async Task<JsonElement> Read(Task<HttpResponseMessage> call)
    {
        var response = await call;
        var body = await response.Content.ReadAsStringAsync();
        Assert.True(response.IsSuccessStatusCode, $"{(int)response.StatusCode} {body}");
        return body.Length == 0 ? default : JsonSerializer.Deserialize<JsonElement>(body);
    }

    private static async Task Publish(HttpClient browser, string signal, string title, string note)
    {
        var id = (await Read(browser.PostAsJsonAsync(Admin, new
        {
            kind = "personal", size = "standard", title, note, signal, eventIds = Array.Empty<string>(), version = 0
        }))).GetProperty("id").GetString();
        var version = (await browser.GetFromJsonAsync<JsonElement>(Admin)).GetProperty("version").GetInt32();
        await Read(browser.PostAsJsonAsync($"{Admin}/{id}/publish", new { version }));
    }

    private static async Task<HttpClient> Household(AdminApiTests.Site site, string home)
    {
        var client = site.CreateClient(new() { BaseAddress = new Uri("https://oggio.ca") });
        (await client.PostAsync("/api/household", null)).EnsureSuccessStatusCode();
        await Read(client.PutAsJsonAsync("/api/steps/about", new { name = "Maya", home }));
        if (home == "family")
        {
            await Read(client.PutAsJsonAsync("/api/steps/partner",
                new { name = "Luca", age = 38, interests = Array.Empty<string>() }));
            await Read(client.PutAsJsonAsync("/api/steps/children",
                new { children = new[] { new { name = "Leo", age = 8, interests = new[] { "Swimming" } } } }));
        }
        await Read(client.PutAsJsonAsync("/api/steps/faith", new { faith = (string?)null }));
        await Read(client.PutAsJsonAsync("/api/steps/location", new { place = "Toronto" }));
        await Read(client.PutAsJsonAsync("/api/steps/driving", new { cars = 1, minutes = 30 }));
        await Read(client.PutAsJsonAsync("/api/steps/commitments", new { }));
        return client;
    }

    private static Task Save(HttpClient home, string title) => Read(home.PostAsJsonAsync("/api/household/records",
        new { listingId = TodayPlan.EventIdOf(Listings.Single(e => e.Title == title)) }));

    private static async Task<JsonElement[]> Rows(HttpClient home) =>
        [.. (await home.GetFromJsonAsync<JsonElement>(Family)).GetProperty("carousels").EnumerateArray()];

    private static string[] Titles(JsonElement row) =>
        [.. row.GetProperty("events").EnumerateArray().Select(e => e.GetProperty("title").GetString()!)];

    [Fact]
    public async Task TheNewestUsableSaveChoosesSimilarEvents()
    {
        await using var site = Site();
        using var browser = site.Browser();
        await site.SignIn(browser, "owner@example.org");
        using var home = await Household(site, "family");
        await Publish(browser, "somethingYouSaved", "Because you saved {saved}", "");
        Assert.Empty(await Rows(home));

        await Save(home, "Swim 7");
        site.Clock.Set(Now.AddMinutes(1));
        await Save(home, "Plain walk"); // Newer, but it has no interest to be like.

        var row = Assert.Single(await Rows(home));
        Assert.Equal("Because you saved Swim 7", row.GetProperty("title").GetString());
        Assert.Equal("", row.GetProperty("note").GetString());
        var picks = (await home.GetFromJsonAsync<JsonElement>("https://oggio.ca/api/today")).GetProperty("picks")
            .EnumerateArray().Select(p => p.GetProperty("title").GetString()).ToArray();
        Assert.DoesNotContain("Swim 7", Titles(row));
        Assert.Empty(Titles(row).Intersect(picks!));
        Assert.All(Titles(row), title => Assert.StartsWith("Swim", title));
        var response = await home.GetAsync(Family + "/" + row.GetProperty("slug").GetString());
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("no-store, private", response.Headers.CacheControl?.ToString());
        Assert.Equal("Because you saved Swim 7",
            (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("title").GetString());

        // Another household saved nothing, so it has no row and no page.
        using var other = await Household(site, "family");
        Assert.Empty(await Rows(other));
        Assert.Equal(HttpStatusCode.NotFound,
            (await other.GetAsync(Family + "/" + row.GetProperty("slug").GetString())).StatusCode);
    }

    [Theory]
    [InlineData("family", 1, "yesterday")]
    [InlineData("family", 2, "last Wednesday")]
    [InlineData("family", 14, "last Friday")]
    [InlineData("family", 15, null)]
    [InlineData("family", 0, null)]
    [InlineData("solo", 1, null)]
    public async Task ARecentSitterDateOffersEveningsForTwo(string homeKind, int daysAgo, string? when)
    {
        await using var site = Site();
        using var browser = site.Browser();
        await site.SignIn(browser, "owner@example.org");
        using var home = await Household(site, homeKind);
        await Publish(browser, "aNightOut", "Just the two of you", "Because you booked a sitter {when}");
        var date = new DateOnly(2026, 12, 18).AddDays(-daysAgo).ToString("yyyy-MM-dd");
        await Read(home.PostAsJsonAsync("/api/household/records", new { date }));

        var rows = await Rows(home);
        if (when == null)
        {
            Assert.Empty(rows);
            return;
        }
        var row = Assert.Single(rows);
        Assert.Equal("Just the two of you", row.GetProperty("title").GetString());
        Assert.Equal("Because you booked a sitter " + when, row.GetProperty("note").GetString());
        Assert.Equal(["Grown-up 0", "Grown-up 1", "Grown-up 2", "Grown-up 3"], Titles(row).Order());
        Assert.DoesNotContain(date, row.GetRawText());
    }
}
