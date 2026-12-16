// Acceptance Test
// Traces to: L2-071, L2-094, L2-247
// Description: Explicit private writes survive a new database connection and disappear with the household.
using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Oggio.Api;
using Oggio.Application;
using Oggio.Domain;
using Oggio.Infrastructure;

namespace Oggio.Tests;

public class HouseholdRecordsTests
{
    private const string Endpoint = "/api/household/records";
    private static readonly DateTimeOffset Now = new(2026, 12, 18, 14, 0, 0, TimeSpan.Zero);
    private static readonly DateOnly Today = new(2026, 12, 18);
    private static readonly Listing[] Shows = [.. Enumerable.Range(1, 51).Select(n => new Listing(
        $"Paper festival {n}", Now.AddHours(3), Now.AddHours(4), "Elm Hall", 43.65, -79.38,
        "https://example.org/show", 0, 4, 9, [], Now))];
    private static string Id(int index) => TodayPlan.EventIdOf(Shows[index]);

    private static WebApplicationFactory<Program> Host(AccountSite site) =>
        site.WithWebHostBuilder(builder => builder.ConfigureServices(services =>
            services.AddSingleton<IListings>(new FakeListings(Shows))));

    private static HttpClient Browser(WebApplicationFactory<Program> host) =>
        host.CreateClient(new() { BaseAddress = new Uri(AccountSite.Origin), AllowAutoRedirect = false });

    private static async Task<(string Cookie, string Key)> Ready(AccountSite site, HttpClient browser)
    {
        using var opened = await browser.PostAsync("/api/household", null);
        opened.EnsureSuccessStatusCode();
        var cookie = opened.Headers.GetValues("Set-Cookie").Single(x => x.StartsWith(BrowserSession.Cookie + "=")).Split(';')[0];
        var key = BrowserSession.Hash(cookie.Split('=')[1]);
        await using var db = site.Database();
        var row = await db.Families.SingleAsync(x => x.Id == key);
        row.Data = JsonSerializer.Serialize(new Household(new()
        {
            ["name"] = ["Maya"], ["travel"] = ["30"], ["child1-age"] = ["5"]
        }, new(43.65, -79.38, "America/Toronto")));
        await db.SaveChangesAsync();
        return (cookie, key);
    }

    private static async Task<JsonElement> Stored(AccountSite site, string key)
    {
        await using var db = site.Database();
        var row = await db.Families.SingleAsync(x => x.Id == key);
        return JsonSerializer.Deserialize<JsonElement>(row.Data);
    }

    private static async Task Write(HttpClient browser, object choice)
    {
        using var result = await browser.PostAsJsonAsync(Endpoint, choice);
        Assert.Equal(HttpStatusCode.NoContent, result.StatusCode);
        Assert.True(result.Headers.CacheControl?.NoStore);
        Assert.Empty(await result.Content.ReadAsByteArrayAsync());
    }

    [Fact]
    public async Task ExplicitChoicesAreIdempotentAndNeverListedOrInferredFromAPlan()
    {
        await using var site = new AccountSite();
        await using var host = Host(site);
        using var browser = Browser(host);
        var (_, key) = await Ready(site, browser);
        var picks = (await browser.GetFromJsonAsync<JsonElement>("/api/today")).GetProperty("picks");
        var listingId = picks[0].GetProperty("id").GetString();
        (await browser.PostAsJsonAsync("/api/today/plans", new { eventId = listingId })).EnsureSuccessStatusCode();
        var before = await Stored(site, key);
        Assert.False(before.TryGetProperty("Saved", out var saves) && saves.GetArrayLength() > 0);
        Assert.False(before.TryGetProperty("SitterBookings", out var dates) && dates.GetArrayLength() > 0);

        for (var attempt = 0; attempt < 2; attempt++)
        {
            await Write(browser, new { listingId });
            await Write(browser, new { date = "2026-12-15" });
            site.Clock.Advance(TimeSpan.FromMinutes(1));
        }
        var after = await Stored(site, key);
        var saved = Assert.Single(after.GetProperty("Saved").EnumerateArray());
        Assert.Equal(["ListingId", "SavedAt"], saved.EnumerateObject().Select(p => p.Name));
        Assert.Equal(listingId, saved.GetProperty("ListingId").GetString());
        Assert.Equal(Now, saved.GetProperty("SavedAt").GetDateTimeOffset());
        var date = Assert.Single(after.GetProperty("SitterBookings").EnumerateArray());
        Assert.Equal(["Date", "RecordedAt"], date.EnumerateObject().Select(p => p.Name));
        Assert.Equal("2026-12-15", date.GetProperty("Date").GetString());
        Assert.Equal(Now, date.GetProperty("RecordedAt").GetDateTimeOffset());
        foreach (var route in new[] { "/api/household", "/api/commitments", "/api/today", "/api/forecast?days=7" })
        {
            var body = await browser.GetStringAsync(route);
            Assert.DoesNotContain("\"saved\"", body, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("sitter", body, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("2026-12-15", body);
        }
        Assert.False((await browser.GetAsync(Endpoint)).IsSuccessStatusCode);
        using var other = Browser(host);
        var (_, otherKey) = await Ready(site, other);
        var blank = await Stored(site, otherKey);
        Assert.Empty(blank.GetProperty("Saved").EnumerateArray());
        Assert.Empty(blank.GetProperty("SitterBookings").EnumerateArray());
    }

    [Fact]
    public async Task BadDatesUnexpectedFieldsAndUnavailableEventsNeverWriteOrEchoValues()
    {
        await using var site = new AccountSite();
        await using var host = Host(site);
        using var browser = Browser(host);
        var choice = new { date = Today };
        Assert.Equal(HttpStatusCode.Unauthorized, (await browser.PostAsJsonAsync(Endpoint, choice)).StatusCode);
        var (_, key) = await Ready(site, browser);
        var original = await Stored(site, key);
        foreach (var input in new[]
        {
            "{}", "[]", "null", """{"date":null}""", """{"listingId":"short"}""",
            """{"date":"2026-02-30"}""", """{"date":"2026-10-19"}""", """{"date":"2026-12-19"}""",
            """{"date":"2026-12-18T00:00Z"}""", """{"date":"2026-12-17","date":"2026-12-18"}""",
            """{"date":"2026-12-17","name":"Fictional sitter"}""",
            JsonSerializer.Serialize(new { listingId = Id(0), date = Today })
        })
        {
            using var result = await browser.PostAsync(Endpoint, new StringContent(input, Encoding.UTF8, "application/json"));
            Assert.Equal(HttpStatusCode.BadRequest, result.StatusCode);
            Assert.DoesNotContain("Fictional sitter", await result.Content.ReadAsStringAsync());
        }
        var missing = await browser.PostAsJsonAsync(Endpoint, new { listingId = new string('A', 64) });
        Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);
        Assert.Equal(original.GetRawText(), (await Stored(site, key)).GetRawText());
        await Write(browser, choice);
        await Write(browser, new { date = Today.AddDays(-59) });
    }
}
