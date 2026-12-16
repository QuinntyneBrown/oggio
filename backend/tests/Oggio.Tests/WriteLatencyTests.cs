// Acceptance Test
// Traces to: L2-097
// Description: Time 200 successful step writes and 200 successful plan updates, each against a warm database holding 50 feeds of 500 listings, check each response and the stored result, and hold each p95 to 200 ms when OGGIO_PERF=1.
using System.Diagnostics;
using System.Net;
using System.Net.Http.Json;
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

// Run once in CI for correctness. Use OGGIO_PERF=1 on a quiet Release test host for the latency gate.
public class WriteLatencyTests(ITestOutputHelper output)
{
    private const int Measured = 200, WarmUp = 30, BudgetMs = 200;

    private sealed record Workload(WebApplicationFactory<Program> App, HttpClient Client, string Id) : IAsyncDisposable
    {
        public async ValueTask DisposeAsync()
        {
            Client.Dispose();
            await App.DisposeAsync();
        }
    }

    /// <summary>One household and 50 feeds of 500 listings, with a test-only write allowance.</summary>
    private static async Task<Workload> Warm(SqliteConnection database)
    {
        var now = new DateTimeOffset(2026, 7, 10, 11, 0, 0, TimeSpan.Zero);
        const string zone = "America/Toronto";
        var home = new Place(43.65, -79.38, zone);
        var sources = Enumerable.Range(0, 50).Select(n => new Source(
            "Toronto", "ical", new($"https://library-{n}.example.org/calendar"), zone, true,
            "https://example.org/terms", [])).ToArray();
        await database.OpenAsync();
        var options = new DbContextOptionsBuilder<FamilyDb>().UseSqlite(database).Options;
        var parent = new WebApplicationFactory<Program>();
        var app = parent.WithWebHostBuilder(builder => builder
            .UseEnvironment("Testing")
            .UseWebRoot(Path.Combine(AppContext.BaseDirectory, "public"))
            .ConfigureServices(services =>
            {
                services.AddScoped(_ => new FamilyDb(options));
                var clock = new Clock(now);
                services.AddSingleton<TimeProvider>(clock);
                services.AddSingleton(new Registry(sources));
                // Test-only quota: 230 writes in one minute would otherwise meet the production limit of 60.
                services.AddSingleton(new WriteLimiter(clock, 100_000));
                services.AddSingleton(new ReadLimiter(clock, 100_000));
            }));
        const string token = "1111111111111111111111111111111111111111111111111111111111111111";
        var id = BrowserSession.Hash(token);
        await using (var scope = app.Services.CreateAsyncScope())
        {
            var services = scope.ServiceProvider;
            await services.GetRequiredService<FamilyDb>().Database.MigrateAsync();
            await services.GetRequiredService<IHouseholds>().Save(id, new Household(new() { ["name"] = ["Ada"] }, home), default);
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

        var client = app.CreateClient();
        client.DefaultRequestHeaders.Add("Cookie", BrowserSession.Cookie + "=" + token);
        return new(app, client, id);
    }

    [Trait("Category", "Scale")]
    [Fact]
    public async Task TwoHundredWarmStepWritesAreAllSavedAndFastEnough()
    {
        await using var database = new SqliteConnection("Data Source=:memory:");
        await using var workload = await Warm(database);
        var (app, client, id) = (workload.App, workload.Client, workload.Id);
        // Warm the database, the JSON paths and the handlers. These writes are not in the sample.
        for (var i = 0; i < WarmUp; i++) (await client.PutAsJsonAsync("/api/steps/about", new { name = "Warm" + Letters(i), home = "solo" })).EnsureSuccessStatusCode();

        var elapsed = new double[Measured];
        for (var i = 0; i < Measured; i++)
        {
            var name = "Ada" + Letters(i);
            var before = Stopwatch.GetTimestamp();
            using var response = await client.PutAsJsonAsync("/api/steps/about", new { name, home = "solo" });
            elapsed[i] = Stopwatch.GetElapsedTime(before).TotalMilliseconds;
            // Read back outside the timed interval. A failed write never counts as a sample.
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            var journey = await response.ReadSaved(client);
            Assert.Equal([name], journey.Steps.Single(step => step.Key == "name").Values!);
        }

        await using (var scope = app.Services.CreateAsyncScope())
        {
            var stored = await scope.ServiceProvider.GetRequiredService<IHouseholds>().Find(id, default);
            Assert.Equal(["Ada" + Letters(Measured - 1)], stored!.Answers["name"]);
        }
        Assert.Equal(["Ada" + Letters(Measured - 1)],
            (await client.GetFromJsonAsync<Journey>("/api/household"))!.Steps.Single(step => step.Key == "name").Values!);

        Array.Sort(elapsed);
        var p95 = elapsed[(int)Math.Ceiling(Measured * 0.95) - 1];
        output.WriteLine($"PUT /api/steps/about, {Measured} writes after {WarmUp} warm-up, p95 {p95:F1} ms, max {elapsed[^1]:F1} ms");
        if (Environment.GetEnvironmentVariable("OGGIO_PERF") == "1")
            Assert.True(p95 <= BudgetMs, $"step write p95 {p95:F1} ms exceeds {BudgetMs} ms.");
    }


    [Trait("Category", "Scale")]
    [Fact]
    public async Task TwoHundredWarmPlanUpdatesAreAllSavedAndFastEnough()
    {
        await using var database = new SqliteConnection("Data Source=:memory:");
        await using var workload = await Warm(database);
        var (app, client) = (workload.App, workload.Client);
        // Setup, not timed: the one plan that every later write updates.
        object Plan(int n) => new { name = "Swim " + Letters(n), day = "Saturday", start = "10:" + (n % 50).ToString("D2"), end = "12:00", who = "Everyone", where = "Pool " + Letters(n) };
        var created = await client.PostAsJsonAsync("/api/commitments", Plan(0));
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var plan = (await created.Content.ReadFromJsonAsync<Commitment>())!;
        var path = "/api/commitments/" + plan.Id;
        for (var i = 1; i <= WarmUp; i++) (await client.PutAsJsonAsync(path, Plan(i))).EnsureSuccessStatusCode();

        var elapsed = new double[Measured];
        for (var i = 0; i < Measured; i++)
        {
            var n = WarmUp + 1 + i;
            var before = Stopwatch.GetTimestamp();
            using var response = await client.PutAsJsonAsync(path, Plan(n));
            elapsed[i] = Stopwatch.GetElapsedTime(before).TotalMilliseconds;
            // An update only: it never inserts a second plan, and a rejection or a 429 fails the test.
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            var saved = (await response.Content.ReadFromJsonAsync<Commitment>())!;
            Assert.Equal((plan.Id, "Swim " + Letters(n), "Pool " + Letters(n)), (saved.Id, saved.Name, saved.Where));
        }

        var last = WarmUp + Measured;
        var stored = (await client.GetFromJsonAsync<Commitment[]>("/api/commitments"))!;
        var only = Assert.Single(stored);
        Assert.Equal((plan.Id, "Swim " + Letters(last), "Pool " + Letters(last)), (only.Id, only.Name, only.Where));
        await using var scope = app.Services.CreateAsyncScope();
        var household = await scope.ServiceProvider.GetRequiredService<IHouseholds>().Find(workload.Id, default);
        Assert.Single(household!.Plans);

        Array.Sort(elapsed);
        var p95 = elapsed[(int)Math.Ceiling(Measured * 0.95) - 1];
        output.WriteLine($"PUT /api/commitments/{{id}}, {Measured} updates after {WarmUp} warm-up, p95 {p95:F1} ms, max {elapsed[^1]:F1} ms");
        if (Environment.GetEnvironmentVariable("OGGIO_PERF") == "1")
            Assert.True(p95 <= BudgetMs, $"plan write p95 {p95:F1} ms exceeds {BudgetMs} ms.");
    }

    [Fact]
    public void TheProductionWriteAllowanceStaysAtSixty() => Assert.Equal(60, WriteLimiter.Default);

    // A distinct letters-only suffix, so every write changes the stored name.
    private static string Letters(int n) => string.Concat(Enumerable.Range(0, 3).Select(k => (char)('a' + (n / (int)Math.Pow(26, k)) % 26)));
}
