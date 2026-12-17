// Acceptance Test
// Traces to: L2-342
// Description: Time 200 warm reads of a collection of 12 sections and 200 events over 50 feeds of 500 listings, and hold the p95 to 300 ms when OGGIO_PERF=1.
using System.Diagnostics;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Oggio.Application;
using Oggio.Application.Collections;
using Oggio.Api;
using Oggio.Application.Discovery;
using Oggio.Domain;
using Oggio.Infrastructure;
using Oggio.Infrastructure.Collections;
using Xunit.Abstractions;

namespace Oggio.Tests;

// Run once in CI for correctness. Use OGGIO_PERF=1 on a quiet Release test host for the latency gate.
public class CollectionLatencyTests(ITestOutputHelper output)
{
    private static readonly bool Gate = Environment.GetEnvironmentVariable("OGGIO_PERF") == "1";
    private static readonly int Measured = Gate ? 200 : 3, WarmUp = Gate ? 20 : 1;
    private static readonly DateTimeOffset Now = new(2027, 7, 9, 11, 0, 0, TimeSpan.Zero);

    [Trait("Category", "Scale")]
    [Fact]
    public async Task ALargeCollectionAnswersCompletelyAndFastEnough()
    {
        var sources = Enumerable.Range(0, 50).Select(n => new Source("Toronto", "ical",
            new($"https://library-{n}.example.org/events"), "America/Toronto", true, "https://example.org/terms", [])).ToArray();
        await using var site = new AdminApiTests.Site(extend: builder => builder.UseSetting("Collections:Enabled", "true").ConfigureTestServices(services =>
        {
            // The real feed store, not the small fake catalogue of the other admin tests.
            foreach (var fake in services.Where(x => x.ImplementationInstance is FakeListings).ToArray())
                services.Remove(fake);
            services.AddSingleton(new Registry(sources));
            services.AddSingleton(new EventPageLimiter(new Clock(Now), 100_000));
        }));
        site.Clock.Set(Now);
        var listings = sources.Select(source => Enumerable.Range(0, 500).Select(index =>
        {
            var start = Now.AddDays(1 + index % 30).AddHours(3).AddMinutes(index / 30 * 30);
            return new Listing("Book club " + index, start, start.AddHours(1), source.Url.Host, 43.65,
                -79.38, new Uri(source.Url, "/" + index).AbsoluteUri, 0, 0, 120, ["Books"], Now);
        }).ToArray()).ToArray();
        var chosen = listings[0].Take(200).ToArray();
        await using (var scope = site.Services.CreateAsyncScope())
        {
            var store = scope.ServiceProvider.GetRequiredService<IFeedStore>();
            for (var n = 0; n < sources.Length; n++)
                await store.Put(new(sources[n].Url.AbsoluteUri, Now, null, null, listings[n]), default);

            // A page leaves out an event without a picture, so each chosen one has its own.
            var db = scope.ServiceProvider.GetRequiredService<FamilyDb>();
            var catalogue = new Catalogue();
            foreach (var item in chosen)
            {
                var id = Guid.NewGuid();
                db.AdminPhotos.Add(new() { Id = id, Bytes = [1], ContentType = "image/jpeg" });
                catalogue.Edits[Verification.EventId(item)] = AdminEvent.From(item) with { CoverId = id.ToString("N"), Images = [new(id.ToString("N"), "", "A shelf", "", "", "", "")] };
            }
            var row = db.AdminDocuments.SingleOrDefault(doc => doc.Id == "catalogue");
            if (row == null) db.AdminDocuments.Add(row = new() { Id = "catalogue", Data = "" });
            row.Data = JsonSerializer.Serialize(catalogue);

            CollectionSection[] sections = [new("carousel") { Title = "Everything", Limit = 30 },
                .. Enumerable.Range(1, 10).Select(n => new CollectionSection("carousel") { Title = "Row " + n, Limit = 30 }),
                new("text") { Heading = "Before you go", Text = "Bring a book." }];
            var draft = new CollectionDraft("Books", "Stories all month", "", "books", new(Guid.NewGuid().ToString("N"), "A shelf", "center"),
                new("rule", []) { Rule = "title ~ \"Book club\"" }, sections);
            var id1 = Guid.NewGuid();
            var book = new CollectionBook { Collections = { new(id1, draft) { Live = draft, PublishedAt = Now } }, Slugs = { ["books"] = id1 } };
            db.AdminDocuments.Add(new() { Id = CollectionStore.Id, Data = JsonSerializer.Serialize(book) });
            await db.SaveChangesAsync();
        }

        using var visitor = site.CreateClient(new() { BaseAddress = new Uri("https://oggio.ca") });
        const string url = "/api/collections/books";
        // A page is built at most once a minute. The first answer says what that costs.
        var cold = Stopwatch.GetTimestamp();
        (await visitor.GetAsync(url)).EnsureSuccessStatusCode();
        output.WriteLine($"GET {url}, first answer {Stopwatch.GetElapsedTime(cold).TotalMilliseconds:F0} ms");
        for (var i = 0; i < WarmUp; i++) (await visitor.GetAsync(url)).EnsureSuccessStatusCode();
        var elapsed = new double[Measured];
        for (var i = 0; i < Measured; i++)
        {
            var before = Stopwatch.GetTimestamp();
            using var response = await visitor.GetAsync(url);
            elapsed[i] = Stopwatch.GetElapsedTime(before).TotalMilliseconds;
            response.EnsureSuccessStatusCode();
            var body = await response.Content.ReadFromJsonAsync<JsonElement>();
            Assert.Equal(200, body.GetProperty("count").GetInt32());
            Assert.Equal(12, body.GetProperty("sections").GetArrayLength());
        }

        Array.Sort(elapsed);
        var p95 = elapsed[(int)Math.Ceiling(Measured * 0.95) - 1];
        output.WriteLine($"GET {url}, {Measured} reads after {WarmUp} warm-up, p95 {p95:F1} ms, max {elapsed[^1]:F1} ms");
        if (Gate)
            Assert.True(p95 <= 300, $"p95 {p95:F1} ms exceeds 300 ms.");
    }
}
