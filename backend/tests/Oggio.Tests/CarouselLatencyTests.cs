// Acceptance Test
// Traces to: L2-097, L2-151
// Description: Time 200 warm reads of the family rows, Today and the admin list over 50 feeds of 500 listings, and hold each p95 to its budget when OGGIO_PERF=1.
using System.Diagnostics;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Oggio.Api;
using Oggio.Application.Discovery;
using Oggio.Domain;
using Xunit.Abstractions;

namespace Oggio.Tests;

// Run once in CI for correctness. Use OGGIO_PERF=1 on a quiet Release test host for the latency gate.
public class CarouselLatencyTests(ITestOutputHelper output)
{
    // A correctness run takes a few samples. The latency gate takes the full 200.
    private static readonly bool Gate = Environment.GetEnvironmentVariable("OGGIO_PERF") == "1";
    private static readonly int Measured = Gate ? 200 : 3, WarmUp = Gate ? 20 : 1;
    private static readonly DateTimeOffset Now = new(2027, 7, 9, 11, 0, 0, TimeSpan.Zero);
    private const string Admin = "https://admin.oggio.ca/api/admin/carousels";

    [Trait("Category", "Scale")]
    [Fact]
    public async Task WarmCarouselReadsAreCompleteAndFastEnough()
    {
        const string zone = "America/Toronto";
        var sources = Enumerable.Range(0, 50).Select(n => new Source("Toronto", "ical",
            new($"https://library-{n}.example.org/events"), zone, true, "https://example.org/terms", [])).ToArray();
        await using var site = new AdminApiTests.Site(extend: builder => builder.UseSetting("Carousels:ApplyVisibilityRules", "true").ConfigureServices(services =>
        {
            // The real feed store, not the small fake catalogue of the other admin tests.
            foreach (var fake in services.Where(x => x.ImplementationInstance is FakeListings).ToArray())
                services.Remove(fake);
            services.AddSingleton(new Registry(sources));
            services.AddSingleton(new ReadLimiter(new Clock(Now), 100_000));
        }));
        site.Clock.Set(Now);
        await using (var scope = site.Services.CreateAsyncScope())
        {
            var store = scope.ServiceProvider.GetRequiredService<IFeedStore>();
            foreach (var source in sources)
                await store.Put(new(source.Url.AbsoluteUri, Now, null, null, Enumerable.Range(0, 500).Select(index =>
                {
                    var start = Now.AddDays(index % 30).AddHours(3).AddMinutes(index / 30 * 30);
                    return new Listing("Book club " + index, start, start.AddHours(1), source.Url.Host, 43.65,
                        -79.38, new Uri(source.Url, "/" + index).AbsoluteUri, 0, 0, 120, ["Books"], Now);
                }).ToArray()), default);
        }

        using var admin = site.Browser();
        await site.SignIn(admin, "owner@example.org");
        var today = (await admin.GetFromJsonAsync<JsonElement>(Admin + "/events?q=")).EnumerateArray()
            .Take(30).Select(e => e.GetProperty("id").GetString()!).ToArray();
        var rules = new[] { "thisMorning", "thisAfternoon", "thisEvening", "free", "closeToHome", "newOnOggio" };
        for (var i = 0; i < 30; i++)
        {
            var editorial = i < 14 || i >= 20;
            var response = await admin.PostAsJsonAsync(Admin, new
            {
                kind = editorial ? "editorial" : "automatic", size = "standard", title = "Row " + i, note = "",
                rule = editorial ? null : rules[i - 14], eventIds = editorial ? today : [], version = 0
            });
            response.EnsureSuccessStatusCode();
            var id = (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetString();
            if (i >= 20) continue;
            var version = (await admin.GetFromJsonAsync<JsonElement>(Admin)).GetProperty("version").GetInt32();
            (await admin.PostAsJsonAsync($"{Admin}/{id}/publish", new { version })).EnsureSuccessStatusCode();
        }

        using var home = site.CreateClient(new() { BaseAddress = new Uri("https://oggio.ca") });
        (await home.PostAsync("/api/household", null)).EnsureSuccessStatusCode();
        foreach (var (step, body) in new (string, object)[]
        {
            ("about", new { name = "Maya", home = "solo" }), ("faith", new { faith = (string?)null }),
            ("location", new { place = "Toronto" }), ("driving", new { cars = 1, minutes = 30 }),
            ("commitments", new { })
        })
            (await home.PutAsJsonAsync("/api/steps/" + step, body)).EnsureSuccessStatusCode();

        await Measure("GET /api/today/carousels", home, "/api/today/carousels", 400, body =>
            Assert.Equal(15, body.GetProperty("carousels").GetArrayLength()));
        await Measure("GET /api/today", home, "/api/today", 300, body =>
            Assert.NotEmpty(body.GetProperty("picks").EnumerateArray()));
        await Measure("GET /api/admin/carousels", admin, Admin, 300, body =>
            Assert.Equal(30, body.GetProperty("rows").GetArrayLength()));
    }

    private async Task Measure(string name, HttpClient client, string url, int budget, Action<JsonElement> check)
    {
        for (var i = 0; i < WarmUp; i++) (await client.GetAsync(url)).EnsureSuccessStatusCode();
        var elapsed = new double[Measured];
        for (var i = 0; i < Measured; i++)
        {
            var before = Stopwatch.GetTimestamp();
            using var response = await client.GetAsync(url);
            elapsed[i] = Stopwatch.GetElapsedTime(before).TotalMilliseconds;
            response.EnsureSuccessStatusCode();
            check(await response.Content.ReadFromJsonAsync<JsonElement>());
        }

        Array.Sort(elapsed);
        var p95 = elapsed[(int)Math.Ceiling(Measured * 0.95) - 1];
        output.WriteLine($"{name}, {Measured} reads after {WarmUp} warm-up, p95 {p95:F1} ms, max {elapsed[^1]:F1} ms");
        if (Gate)
            Assert.True(p95 <= budget, $"{name} p95 {p95:F1} ms exceeds {budget} ms.");
    }
}
