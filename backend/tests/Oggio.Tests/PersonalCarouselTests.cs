// Acceptance Test
// Traces to: L2-140, L2-141, L2-142, L2-244, L2-245, L2-309, L2-311, L2-312
// Description: Today offers events like a saved one, and evenings for two after a recorded sitter date.
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Oggio.Application;
using Oggio.Application.Recommendations;
using Oggio.Domain;
using Oggio.Infrastructure;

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

    private static AdminApiTests.Site Site(LoggingTests.Capture? capture = null, Listing[]? listings = null,
        VectorRecommendationsTests.TopicEmbeddings? vectors = null)
    {
        var site = new AdminApiTests.Site(extend: builder =>
        {
            builder.UseSetting("Carousels:ApplyVisibilityRules", "true");
            if (vectors != null) builder.UseSetting("Recommendations:Engine", "vector");
            builder.ConfigureServices(services =>
            {
                services.AddSingleton<IListings>(new StoredListings(listings ?? Listings));
                if (capture != null)
                    services.AddSingleton<ILoggerProvider>(new LoggingTests.CaptureProvider(capture));
                if (vectors == null) return;
                services.AddSingleton<IEmbeddings>(vectors);
                services.AddScoped<EventEmbedder>();
            });
        });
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

    private static Task Publish(HttpClient browser, string signal, string title, string note) => Publish(browser,
        new { kind = "personal", size = "standard", title, note, signal, eventIds = Array.Empty<string>(), version = 0 });

    private static Task Automatic(HttpClient browser, string rule, string title) => Publish(browser,
        new { kind = "automatic", size = "standard", title, note = "", rule, eventIds = Array.Empty<string>(), version = 0 });

    private static async Task Publish(HttpClient browser, object draft)
    {
        var id = (await Read(browser.PostAsJsonAsync(Admin, draft))).GetProperty("id").GetString();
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
    public async Task AllThreeCarouselKindsAndAheadApplyTheSameHouseholdFilter()
    {
        await using var site = Site();
        using var browser = site.Browser();
        await site.SignIn(browser, "owner@example.org");
        using var home = await Household(site, "family");
        await Automatic(browser, "thisAfternoon", "This afternoon");
        await Publish(browser, "personInterest", "Because {name} loves {interest}", "");
        await Publish(browser, new
        {
            kind = "editorial", size = "standard", title = "Pool picks", note = "",
            eventIds = Listings.Take(8).Select(Verification.EventId), version = 0
        });

        var rows = await Rows(home);
        Assert.Equal(3, rows.Length);
        var first = rows[0].GetProperty("events")[0];
        var title = first.GetProperty("title").GetString();
        const string personal = "/api/personalisation";
        await Read(home.PostAsJsonAsync(personal + "/not-interested", new { eventId = first.GetProperty("id").GetString() }));
        var filtered = await Rows(home);
        Assert.Equal(3, filtered.Length);
        foreach (var row in filtered)
        {
            Assert.DoesNotContain(title, Titles(row));
            var page = await home.GetFromJsonAsync<JsonElement>(Family + "/" + row.GetProperty("slug").GetString());
            Assert.DoesNotContain(title, Titles(page));
        }
        await Read(home.PostAsync(personal + "/undo", null));
        Assert.Contains(title, Titles((await Rows(home))[0]));
        Assert.Contains("Swim ", await home.GetStringAsync("/api/forecast?days=7"));
        Assert.Contains("Swim ", await home.GetStringAsync("/api/discovery?days=7"));
        await Read(home.PutAsJsonAsync(personal, new { mode = "only", only = new[] { "films" } }));
        Assert.Empty(await Rows(home));
        Assert.DoesNotContain("Swim ", await home.GetStringAsync("/api/forecast?days=7"));
        Assert.DoesNotContain("Swim ", await home.GetStringAsync("/api/discovery?days=7"));
        foreach (var row in rows)
            Assert.Equal(HttpStatusCode.NotFound, (await home.GetAsync(Family + "/" + row.GetProperty("slug").GetString())).StatusCode);
    }

    [Fact]
    public async Task RulesAndSignalsFillRowsThatStayPrivateRepeatableAndUnlogged()
    {
        using var capture = new LoggingTests.Capture();
        await using var site = Site(capture);
        using var browser = site.Browser();
        await site.SignIn(browser, "owner@example.org");
        using var home = await Household(site, "family");
        await Publish(browser, "personInterest", "Because {name} loves {interest}", "");
        await Publish(browser, "childrenTogether", "For {children} together", ""); // One child: left out.
        await Automatic(browser, "newOnOggio", "New on Oggio"); // Nothing first seen: left out.
        foreach (var i in Enumerable.Range(1, 16)) await Automatic(browser, "thisAfternoon", "Afternoon " + i);

        var first = await home.GetStringAsync(Family);
        Assert.Equal(first, await home.GetStringAsync(Family));
        var day = JsonSerializer.Deserialize<JsonElement>(first);
        var rows = day.GetProperty("carousels").EnumerateArray().ToArray();
        Assert.Equal(15, rows.Length);
        Assert.Equal("Because Leo loves swimming", rows[0].GetProperty("title").GetString());
        Assert.EndsWith("--1", rows[0].GetProperty("slug").GetString());
        Assert.DoesNotContain("leo", rows[0].GetProperty("slug").GetString());
        Assert.Equal("Afternoon 1", rows[1].GetProperty("title").GetString());
        Assert.Equal(rows.SelectMany(row => row.GetProperty("events").EnumerateArray())
            .Select(e => e.GetProperty("id").GetString()).Distinct().Count(), day.GetProperty("total").GetInt32());
        Assert.Equal(["count", "events", "note", "size", "slug", "title"],
            rows[0].EnumerateObject().Select(p => p.Name).Order());
        Assert.Equal(["id", "imagePath", "minutes", "mode", "price", "provider", "score", "start", "title", "url", "venue", "vibes"],
            rows[0].GetProperty("events")[0].EnumerateObject().Select(p => p.Name).Order());
        var page = await home.GetFromJsonAsync<JsonElement>(Family + "/" + rows[0].GetProperty("slug").GetString());
        Assert.Equal("Because Leo loves swimming", page.GetProperty("title").GetString());

        using var unfinished = site.CreateClient(new() { BaseAddress = new Uri("https://oggio.ca") });
        (await unfinished.PostAsync("/api/household", null)).EnsureSuccessStatusCode();
        using var refused = await unfinished.GetAsync(Family);
        Assert.False(refused.IsSuccessStatusCode);
        Assert.DoesNotContain("Swim", await refused.Content.ReadAsStringAsync());

        Assert.NotEmpty(capture.Records);
        foreach (var value in new[] { "Leo", "Maya", "Luca", "swimming" })
            Assert.DoesNotContain(capture.Records, x => x.Text.Contains(value, StringComparison.OrdinalIgnoreCase));
    }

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

    // L2-244 criterion 3: the recommendation engine decides what is alike, not a shared interest tag.
    [Fact]
    public async Task TheVectorEngineFindsEventsLikeASaveWithoutASharedTag()
    {
        var pool = Event("Pool games", 3.5, 0);
        Listing[] listings = [.. Listings, pool];
        await using var site = Site(listings: listings, vectors: new());
        using var browser = site.Browser();
        await site.SignIn(browser, "owner@example.org");
        using var home = await Household(site, "family");
        await Publish(browser, "somethingYouSaved", "Because you saved {saved}", "");
        await using (var scope = site.Services.CreateAsyncScope())
            await scope.ServiceProvider.GetRequiredService<EventEmbedder>().Run(default);

        await Read(home.PostAsJsonAsync("/api/household/records", new { listingId = TodayPlan.EventIdOf(Listings.Single(e => e.Title == "Swim 7")) }));
        var row = Assert.Single(await Rows(home));
        Assert.Equal("Because you saved Swim 7", row.GetProperty("title").GetString());
        Assert.Contains("Pool games", Titles(row));
        Assert.DoesNotContain("Plain walk", Titles(row));
        Assert.DoesNotContain("Swim 7", Titles(row));
    }

    // L2-318 criterion 13: a row that cannot be filled never takes Today's other rows with it.
    [Fact]
    public async Task TheOtherRowsStayWhileTheVectorsCannotBeRead()
    {
        await using var site = Site(vectors: new());
        using var browser = site.Browser();
        await site.SignIn(browser, "owner@example.org");
        using var home = await Household(site, "family");
        await Publish(browser, "somethingYouSaved", "Because you saved {saved}", "");
        await Automatic(browser, "thisAfternoon", "This afternoon");
        await Save(home, "Swim 7");
        await using (var scope = site.Services.CreateAsyncScope())
            await scope.ServiceProvider.GetRequiredService<FamilyDb>().Database.ExecuteSqlRawAsync("DROP TABLE EventEmbeddings");

        var row = Assert.Single(await Rows(home));
        Assert.Equal("This afternoon", row.GetProperty("title").GetString());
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
