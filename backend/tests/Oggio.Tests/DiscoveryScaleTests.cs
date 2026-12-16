// Acceptance Test
// Traces to: L2-045, L2-047
// Description: Verify fifty calendars rank deterministically and preserve every eligible session.
// L2-097. Run once in CI for correctness. Use OGGIO_PERF=1 on a quiet Release
// test host for the 200-request latency gate, independent of outside publishers.
using System.Diagnostics;
using System.Net.Http.Json;
using System.IO.Compression;
using System.Text.Json;
using Oggio.Application.Outings;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Oggio.Api;
using Oggio.Application;
using Oggio.Application.Discovery;
using Oggio.Domain;
using Oggio.Infrastructure;
using Xunit.Abstractions;

namespace Oggio.Tests;

public class DiscoveryScaleTests(ITestOutputHelper output)
{
    [Trait("Category", "Scale")]
    [Fact]
    public async Task RanksFiftyCalendarsAndPreservesAllEligibleSessions()
    {
        var now = new DateTimeOffset(2026, 7, 10, 11, 0, 0, TimeSpan.Zero);
        const string zone = "America/Toronto";
        var home = new Place(43.65, -79.38, zone);
        var household = new Household(new()
        {
            ["cars"] = ["One"], ["travel"] = ["25"], ["child1-age"] = ["8"], ["child1-interests"] = ["Books"]
        }, home);
        var sources = Enumerable.Range(0, 50).Select(n => new Source(
            "Toronto", "ical", new($"https://library-{n}.example.org/calendar"), zone, true,
            "https://example.org/terms", [])).ToArray();
        await using var database = new SqliteConnection("Data Source=:memory:");
        await database.OpenAsync();
        var options = new DbContextOptionsBuilder<FamilyDb>().UseSqlite(database).Options;
        await using var parent = new WebApplicationFactory<Program>();
        await using var app = parent.WithWebHostBuilder(builder => builder
            .UseEnvironment("Testing")
            .UseWebRoot(Path.Combine(AppContext.BaseDirectory, "public"))
            .ConfigureServices(services =>
            {
                services.AddScoped(_ => new FamilyDb(options));
                var clock = new Clock(now);
                services.AddSingleton<TimeProvider>(clock);
                // Test-only: 200 timed reads per path would meet the production limit of 120 a minute.
                services.AddSingleton(new ReadLimiter(clock, 100_000));
                services.AddSingleton(new Registry(sources));
            }));
        const string token = "0000000000000000000000000000000000000000000000000000000000000000";
        await using (var scope = app.Services.CreateAsyncScope())
        {
            var services = scope.ServiceProvider;
            await services.GetRequiredService<FamilyDb>().Database.MigrateAsync();
            await services.GetRequiredService<IHouseholds>().Save(BrowserSession.Hash(token), household, default);
            var store = services.GetRequiredService<IFeedStore>();
            foreach (var source in sources)
            {
                var listings = Enumerable.Range(0, 500).Select(index =>
                {
                    var start = now.AddDays(index % 30).AddHours(3).AddMinutes(index / 30 * 30);
                    return new Listing("Book club " + index, start, start.AddHours(1), source.Url.Host,
                        home.Latitude, home.Longitude, new Uri(source.Url, "/" + index).AbsoluteUri,
                        0, 6, 12, ["Books"], now);
                }).ToArray();
                await store.Put(new(source.Url.AbsoluteUri, now, null, null, listings), default);
            }
        }

        using var client = app.CreateClient();
        client.DefaultRequestHeaders.Add("Cookie", BrowserSession.Cookie + "=" + token);
        var month = await client.GetFromJsonAsync<OutingDay[]>("/api/forecast?days=30");
        Assert.Equal(30, month!.Length);
        Assert.Equal(25_000, month.Sum(day => day.OptionCount));
        Assert.All(month, day => Assert.Equal(2, day.Picks.Length));
        var today = await client.GetFromJsonAsync<OutingDay>("/api/today");
        Assert.Equal(850, today!.OptionCount);

        client.DefaultRequestHeaders.AcceptEncoding.ParseAdd("gzip");
        using (var response = await client.GetAsync("/api/discovery?days=30"))
        {
            response.EnsureSuccessStatusCode();
            Assert.Contains("gzip", response.Content.Headers.ContentEncoding);
            Assert.True(response.Headers.CacheControl?.NoStore);
            await using var body = new GZipStream(await response.Content.ReadAsStreamAsync(), CompressionMode.Decompress);
            var results = await JsonSerializer.DeserializeAsync<DiscoveryWindow>(body, JsonSerializerOptions.Web);
            Assert.Equal(25_000, results!.Events.Length);
            Assert.Equal(month.Sum(day => day.OptionCount), results.Events.Length);
        }
        if (Environment.GetEnvironmentVariable("OGGIO_PERF") != "1") return;
        // The published SLA covers Today and Forecast. Also measure the
        // compressed search window without introducing a new SLA.
        foreach (var (path, target) in new (string, int?)[]
            { ("/api/today", 300), ("/api/forecast?days=30", 800), ("/api/discovery?days=30", null) })
        {
            var elapsed = new double[200];
            for (var i = 0; i < elapsed.Length; i++)
            {
                var before = Stopwatch.GetTimestamp();
                using var response = await client.GetAsync(path);
                elapsed[i] = Stopwatch.GetElapsedTime(before).TotalMilliseconds;
                response.EnsureSuccessStatusCode();
            }
            Array.Sort(elapsed);
            var p95 = elapsed[189];
            output.WriteLine($"{path}, {elapsed.Length} requests, p95 {p95:F1} ms, max {elapsed[^1]:F1} ms");
            if (target != null) Assert.True(p95 <= target, $"{path} p95 {p95:F1} ms exceeds {target} ms.");
        }
    }
}
