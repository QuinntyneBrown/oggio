// Acceptance Test
// Traces to: L2-062, L2-281, L2-282, L2-284, L2-370
// Description: Anyone can list the areas and load every stored event in one of them, straight from the database.
// Run with OGGIO_PERF=1 for the timed checks. OGGIO_LOAD_SECONDS changes how long the steady load lasts.
using System.Collections.Concurrent;
using System.Data.Common;
using System.Diagnostics;
using System.IO.Compression;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Oggio.Application;
using Oggio.Application.Areas;
using Oggio.Application.Discovery;
using Oggio.Domain;
using Oggio.Infrastructure;
using Oggio.Infrastructure.Discovery;
using Oggio.Infrastructure.Scores;
using Xunit.Abstractions;

namespace Oggio.Tests;

public sealed class AreaEventsTests(ITestOutputHelper output) : IAsyncLifetime
{
    private static readonly DateTimeOffset Now = new(2026, 12, 16, 15, 0, 0, TimeSpan.Zero);
    private const string Library = "https://library.example.org/feed";
    private const string Tourism = "https://tourism.example.org/feed";
    private const string Refused = "https://refused.example.org/feed";
    private static readonly Registry Sources = new([Feed(Library), Feed(Tourism), Feed(Refused) with { Approved = false }]);
    private readonly Clock clock = new(Now);
    private readonly Reads reads = new();
    private readonly string file = Path.Combine(Path.GetTempPath(), $"oggio-areas-{Guid.NewGuid():N}.db");
    private WebApplicationFactory<Program> app = null!;
    private HttpClient visitor = null!;

    private sealed record AreaCount(string Key, string Name, int Count);
    private sealed record Found(string Key, string Name, string TimeZone, DateTimeOffset AsOf, int Count, Activity[] Events);
    private sealed record Activity(string Title, string Venue, string Url, decimal? Price, string? Category, string[] Interests,
        string? Audience, string? Provider, int MinAge, int MaxAge, DateTimeOffset CheckedAt, string? Check, JsonElement[][] Times);

    internal sealed class Reads : DbCommandInterceptor
    {
        public int Count;
        public System.Collections.Concurrent.ConcurrentQueue<string> Commands { get; } = new();
        public bool Fail { get; set; }
        public override InterceptionResult<DbDataReader> ReaderExecuting(DbCommand command,
            CommandEventData data, InterceptionResult<DbDataReader> result)
        {
            Interlocked.Increment(ref Count);
            return Fail ? throw new TimeoutException("The test database is offline.") : result;
        }
        public override ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(DbCommand command,
            CommandEventData data, InterceptionResult<DbDataReader> result, CancellationToken token = default)
        {
            Interlocked.Increment(ref Count);
            Commands.Enqueue(command.CommandText);
            if (Fail) throw new TimeoutException("The test database is offline.");
            return ValueTask.FromResult(result);
        }
    }

    // Answers only when told to.
    private sealed class SlowStore : IListings
    {
        public TaskCompletionSource Hold = new();
        public readonly TaskCompletionSource Started = new();
        public int Asked;
        public KnownEvent[] Events = [new(Event("Swim", Now.AddDays(1)), Now)];
        public Task<Listing[]> Read(CancellationToken token) => throw new InvalidOperationException();
        public async Task<KnownEvent[]> Upcoming(CancellationToken token)
        {
            Interlocked.Increment(ref Asked);
            Started.TrySetResult();
            await Hold.Task.WaitAsync(token);
            return Events;
        }
    }

    private static Source Feed(string url) => new("Toronto", "ical", new(url), "America/Toronto", true, "https://example.org/terms", []);

    private static Listing Event(string title, DateTimeOffset start, double latitude = 43.65, double longitude = -79.38, string venue = "Hall") =>
        new(title, start, start.AddHours(2), venue, latitude, longitude, "https://example.org/" + Uri.EscapeDataString(title),
            0, 0, 120, [], null);

    private FamilyDb Database() => new(new DbContextOptionsBuilder<FamilyDb>()
        .UseSqlite($"Data Source={file};Pooling=False").AddInterceptors(reads, TestDatabase.NoDiskSync).Options);

    private WebApplicationFactory<Program> Replica() => new WebApplicationFactory<Program>().WithWebHostBuilder(builder => builder
        .UseEnvironment("Testing").UseWebRoot(Path.Combine(AppContext.BaseDirectory, "public"))
        .ConfigureServices(services =>
        {
            services.AddScoped(_ => Database());
            services.AddSingleton<TimeProvider>(clock);
            services.AddSingleton(Sources);
        }));

    public Task InitializeAsync()
    {
        TestDatabase.Create(file);
        app = Replica();
        visitor = app.CreateClient();
        return Task.CompletedTask;
    }

    public async Task DisposeAsync()
    {
        visitor.Dispose();
        await app.DisposeAsync();
        File.Delete(file);
    }

    private async Task Save(string source, DateTimeOffset checkedAt, params Listing[] listings)
    {
        await using var db = Database();
        using var index = new PublicEventIndex(clock, Sources);
        await new FeedStore(db, index).Put(new(source, checkedAt, null, null, listings), default);
    }

    private async Task<Found> Find(string area = "greater-toronto", HttpClient? client = null) =>
        (await (client ?? visitor).GetFromJsonAsync<Found>("/api/events?area=" + area))!;
    private static string[] Titles(Found found) => [.. found.Events.Select(e => e.Title).Order(StringComparer.Ordinal)];

    [Fact]
    public async Task EveryStoredEventShowsUntilItEndsHoweverFarAheadOrLongAgoItWasChecked()
    {
        await Save(Library, Now.AddHours(-1), Event("Tomorrow", Now.AddDays(1)), Event("In fourteen months", Now.AddMonths(14)),
            Event("On now", Now.AddHours(-1)), Event("Over", Now.AddHours(-3)));
        await Save(Tourism, Now.AddDays(-3), Event("Checked three days ago", Now.AddDays(2)));
        await Save(Refused, Now, Event("From a source nobody approved", Now.AddDays(1)));

        var found = await Find();

        Assert.Equal(["Checked three days ago", "In fourteen months", "On now", "Tomorrow"], Titles(found));
        Assert.Equal(("Greater Toronto", "America/Toronto", 4), (found.Name, found.TimeZone, found.Count));
        Assert.Equal(Now.AddDays(-3), found.Events.Single(e => e.Title == "Checked three days ago").CheckedAt);
        Assert.Equal("2026-12-17T10:00:00-05:00", found.Events.Single(e => e.Title == "Tomorrow").Times[0][0].GetString());

        // The same stored events, read for a pick, stay as long (L2-370).
        await using var scope = app.Services.CreateAsyncScope();
        var current = await scope.ServiceProvider.GetRequiredService<IListings>().Read(default);
        Assert.Contains(current, item => item.Title == "Checked three days ago");
        Assert.Contains(current, item => item.Title == "Tomorrow");

        clock.Advance(TimeSpan.FromHours(2));
        Assert.DoesNotContain("On now", Titles(await Find()));
    }

    [Fact]
    public async Task AnImportedEventShowsForAsLongAsItIsStillToCome()
    {
        using (var index = new PublicEventIndex(clock, Sources))
        await using (var db = Database())
        {
            db.Add(TransferSite.Row(Verification.AdminSource, null,
                new Infrastructure.Transfer.ImportedBlock(Verification.AdminSource, Now.AddDays(-5), null, [Event("Cavalcade of Lights", Now.AddDays(3))])));
            await db.SaveChangesAsync();
        }
        var found = await Find();
        Assert.Equal(Now.AddDays(-5), Assert.Single(found.Events).CheckedAt);
        clock.Advance(TimeSpan.FromDays(2));
        Assert.Equal(["Cavalcade of Lights"], Titles(await Find()));
        clock.Advance(TimeSpan.FromDays(2));
        Assert.Empty((await Find()).Events);
    }

    [Fact]
    public async Task OneEventFromTwoSourcesShowsOnceWithItsLatestCheck()
    {
        await Save(Library, Now.AddDays(-4), Event("Story time", Now.AddDays(1)) with { Price = 5 });
        await Save(Tourism, Now.AddHours(-1), Event("  story   TIME ", Now.AddDays(1), venue: "HALL") with { Price = 7 });
        var shown = Assert.Single((await Find()).Events);
        Assert.Equal((7, Now.AddHours(-1)), (shown.Price, shown.CheckedAt));
    }

    [Fact]
    public async Task AnEventWhoseRegistrationHasClosedIsLeftOut()
    {
        await Save(Library, Now, Event("Closed", Now.AddDays(3)) with { RegisterBy = Now },
            Event("Closing", Now.AddDays(3)) with { RegisterBy = Now.AddMinutes(30) }, Event("Open", Now.AddDays(3)));
        Assert.Equal(["Closing", "Open"], Titles(await Find()));
        clock.Advance(TimeSpan.FromHours(1));
        Assert.Equal(["Open"], Titles(await Find()));
    }

    // L2-062.4. A pick leaves the library session out, because a holiday probably closes the branch.
    [Fact]
    public async Task ATimeThatMayBeWrongSaysWhatToCheck()
    {
        await Save(Library, Now, Event("Swim", Now.AddDays(1)), Event("Story time", Now.AddDays(1)),
            Event("Story time", Now.AddDays(9)) with { HoursUncertain = true },
            Event("Hockey game", Now.AddDays(2)) with { StartConflict = new("https://example.org/arena", Now.AddDays(2).AddHours(1)) });
        var found = await Find();
        Assert.Equal([("Swim", null, 1), ("Story time", null, 1), ("Hockey game", "start time", 1), ("Story time", "opening hours", 1)],
            found.Events.OrderBy(e => e.Times[0][0].GetDateTimeOffset()).ThenByDescending(e => e.Title).Select(e => (e.Title, e.Check, e.Times.Length)));
    }

    [Fact]
    public async Task AnEventBelongsToEveryAreaWithAPlaceWithinTwentyFiveKilometres()
    {
        await Save(Library, Now, Event("Oakville market", Now.AddDays(1), 43.45, -79.68), Event("Toronto fair", Now.AddDays(1)),
            Event("Ottawa skate", Now.AddDays(1), 45.42, -75.70), Event("Far from anywhere", Now.AddDays(1), 51.0, -85.0));
        Assert.Equal(["Oakville market", "Toronto fair"], Titles(await Find()));
        Assert.Equal(["Oakville market"], Titles(await Find("hamilton-burlington")));
        Assert.Equal(["Ottawa skate"], Titles(await Find("ottawa-gatineau")));

        // Only areas with something coming up are offered, in the catalogue's order.
        var areas = await visitor.GetFromJsonAsync<AreaCount[]>("/api/events/areas");
        Assert.Equal([new("greater-toronto", "Greater Toronto", 2), new("hamilton-burlington", "Hamilton & Burlington", 1),
            new("ottawa-gatineau", "Ottawa & Gatineau", 1)], areas!);
        clock.Advance(TimeSpan.FromDays(2));
        Assert.Empty((await visitor.GetFromJsonAsync<AreaCount[]>("/api/events/areas"))!);
    }

    [Fact]
    public void EveryAreaNamesPlacesOggioKnows()
    {
        var catalog = LocalData.Load();
        Assert.Equal(25, catalog.Areas.Length);
        Assert.Equal("greater-toronto", catalog.Areas[0].Key);
        Assert.Equal(catalog.Areas.Length, catalog.Areas.DistinctBy(area => area.Key).Count());
        foreach (var area in catalog.Areas)
        {
            Assert.Matches(@"\A[a-z]+(-[a-z]+)*\z", area.Key);
            Assert.NotEmpty(area.Places);
            foreach (var name in area.Places)
            {
                var place = Place.Find(name, catalog);
                Assert.True(place != null, $"{area.Name} names {name}, which has no coordinates.");
                Assert.Equal(area.Zone, place.Zone);
            }
        }
    }

    // L2-282.5: sixty seconds here and sixty in a browser or shared cache make two minutes.
    [Fact]
    public async Task AnImportOrRemovalShowsWithinTwoMinutesOnEveryReplica()
    {
        await Save(Library, Now, Event("Already there", Now.AddDays(1)));
        await using var second = Replica();
        using var other = second.CreateClient();
        Assert.Equal(["Already there"], Titles(await Find()));
        Assert.Equal(["Already there"], Titles(await Find(client: other)));
        Assert.Single((await visitor.GetFromJsonAsync<AreaCount[]>("/api/events/areas"))!);

        await Save(Library, clock.GetUtcNow(), Event("Just imported", Now.AddDays(1)), Event("In Ottawa", Now.AddDays(1), 45.42, -75.70));
        clock.Advance(TimeSpan.FromSeconds(60));
        Assert.Equal(["Just imported"], Titles(await Find()));
        Assert.Equal(["Just imported"], Titles(await Find(client: other)));
        Assert.Equal(2, (await visitor.GetFromJsonAsync<AreaCount[]>("/api/events/areas"))!.Length);
    }

    [Fact]
    public async Task RepeatedRequestsReadNothingAndAnUnchangedStoreIsNotLoadedAgain()
    {
        await Save(Library, Now, Event("Swim", Now.AddDays(1)));
        await Find();
        reads.Count = 0;
        for (var i = 0; i < 50; i++) await Find();
        Assert.Equal(0, reads.Count);
        var tag = (await visitor.GetAsync("/api/events?area=greater-toronto")).Headers.ETag;
        clock.Advance(TimeSpan.FromSeconds(45));
        using var same = await visitor.GetAsync("/api/events?area=greater-toronto");
        Assert.Equal(tag, same.Headers.ETag);
        Assert.InRange(reads.Count, 1, 4); // Revisions and permissions, never the events.
    }

    [Fact]
    public async Task BothAddressesArePublicFactsThatMayBeCachedForAMinute()
    {
        await Save(Library, Now, Event("Swim", Now.AddDays(1)));
        foreach (var path in new[] { "/api/events/areas", "/api/events?area=greater-toronto" })
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, path);
            request.Headers.AcceptEncoding.ParseAdd("gzip");
            using var response = await app.Server.CreateClient().SendAsync(request);
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            Assert.Equal((true, TimeSpan.FromSeconds(60), false),
                (response.Headers.CacheControl!.Public, response.Headers.CacheControl.MaxAge, response.Headers.CacheControl.NoStore));
            Assert.Contains("gzip", response.Content.Headers.ContentEncoding);
            Assert.Contains("Accept-Encoding", response.Headers.Vary);
            Assert.False(response.Headers.Contains("Set-Cookie"));
            await using var body = new GZipStream(await response.Content.ReadAsStreamAsync(), CompressionMode.Decompress);
            var text = await new StreamReader(body).ReadToEndAsync();
            Assert.Equal(text, await visitor.GetStringAsync(path));
            Assert.DoesNotMatch("latitude|household|travel|minutes|verified|source", text.ToLowerInvariant());

            using var refusing = new HttpRequestMessage(HttpMethod.Get, path);
            refusing.Headers.AcceptEncoding.ParseAdd("gzip;q=0");
            using var plain = await app.Server.CreateClient().SendAsync(refusing);
            Assert.Empty(plain.Content.Headers.ContentEncoding);
            Assert.Equal(text, await plain.Content.ReadAsStringAsync());

            using var again = new HttpRequestMessage(HttpMethod.Get, path);
            again.Headers.IfNoneMatch.Add(response.Headers.ETag!);
            using var unchanged = await visitor.SendAsync(again);
            Assert.Equal(HttpStatusCode.NotModified, unchanged.StatusCode);
        }
    }

    [Theory]
    [InlineData("/api/events")]
    [InlineData("/api/events?area=atlantis")]
    [InlineData("/api/events?area=Greater%20Toronto")]
    public async Task AnUnknownAreaIsNotFoundAndNeverCached(string path)
    {
        using var response = await visitor.GetAsync(path);
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        Assert.True(response.Headers.CacheControl?.NoStore);
    }

    [Fact]
    public async Task ADatabaseFailureLeavesTheLastEventsInUseAndAFirstOneIsNeverCached()
    {
        await Save(Library, Now, Event("Swim", Now.AddDays(1)));
        Assert.Equal(["Swim"], Titles(await Find()));
        reads.Fail = true;
        clock.Advance(TimeSpan.FromMinutes(10));
        Assert.Equal(["Swim"], Titles(await Find()));
        using var first = await visitor.GetAsync("/api/events?area=ottawa-gatineau");
        Assert.False(first.IsSuccessStatusCode);
        Assert.False(first.Headers.CacheControl?.Public ?? false);
        reads.Fail = false;
        Assert.Empty((await Find("ottawa-gatineau")).Events);
    }

    [Fact]
    public async Task AVisitorWhoLeavesDoesNotFailTheOnesWaitingForTheSameAnswer()
    {
        var store = new SlowStore();
        using var areas = new AreaEvents(LocalData.Load(), clock);
        using var left = new CancellationTokenSource();
        var first = areas.Areas(store, left.Token);
        await store.Started.Task;
        var waiting = Enumerable.Range(0, 8).Select(_ => areas.Areas(store, default)).ToArray();
        left.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => first);
        store.Hold.SetResult();
        var files = await Task.WhenAll(waiting);
        Assert.All(files, file => Assert.Same(files[0], file));
        Assert.Equal(2, store.Asked); // The visitor who left, then one shared answer.
    }

    [Fact]
    public async Task ASlowLookForChangesDoesNotHoldUpOtherVisitors()
    {
        var store = new SlowStore();
        store.Hold.SetResult();
        using var areas = new AreaEvents(LocalData.Load(), clock);
        var saved = await areas.Areas(store, default);
        store.Hold = new();
        store.Events = [.. store.Events, new(Event("Skate", Now.AddDays(1)), Now)];
        clock.Advance(AreaEvents.CheckEvery);
        var looking = areas.Areas(store, default);
        Assert.Same(saved, await areas.Areas(store, default).WaitAsync(TimeSpan.FromSeconds(5)));
        Assert.False(looking.IsCompleted);
        store.Hold.SetResult();
        Assert.NotSame(saved, await looking);
    }

    [Fact]
    public async Task EverySessionCarriesAShortIdAndAScoreThatItOpensWhenItHasOne()
    {
        var scored = Event("Dinosaur dig", Now.AddDays(1));
        await Save(Library, Now, scored, scored with { Start = scored.Start.AddDays(1), End = scored.End.AddDays(1) });
        var id = Verification.EventId(scored);
        Assert.Equal(2, Assert.Single((await Find()).Events).Times.Length);
        await using (var scope = app.Services.CreateAsyncScope())
        {
            var store = scope.ServiceProvider.GetRequiredService<ScoreStore>();
            var factors = EventScore.Factors.Select(_ => new Factor(88, "A reason from the sources.")).ToArray();
            await store.Save(id, ScoreState.First(new(88, [], factors, "model", "prompt", Now)), default);
        }
        clock.Advance(TimeSpan.FromMinutes(5));
        var times = Assert.Single((await Find()).Events).Times;
        Assert.Equal((id[..16], 88), (times[0][2].GetString(), times[0][3].GetInt32()));
        // Any event can be shared (L2-285), so one without a score still names itself.
        var next = scored with { Start = scored.Start.AddDays(1), End = scored.End.AddDays(1) };
        Assert.Equal((3, Verification.EventId(next)[..16]), (times[1].Length, times[1][2].GetString()));

        var whole = await visitor.GetStringAsync("/api/scores/" + id);
        Assert.Contains("\"number\":88", whole);
        Assert.Equal(whole, await visitor.GetStringAsync("/api/scores/" + id[..16].ToUpperInvariant()));
        foreach (var unknown in new[] { new string('0', 16), new string('0', 64), "%25", id[..8] })
            Assert.Contains("\"number\":null", await visitor.GetStringAsync("/api/scores/" + unknown));
    }

    // 25,000 events. Half the sessions repeat, as they do in the real catalogue.
    private static Listing[] Catalogue()
    {
        string[] kinds = ["Leisure swim", "Story time", "Pottery", "Chess club", "Family skate", "Robotics lab", "Choir", "Nature walk"];
        var random = new Random(516);
        return Enumerable.Range(0, 12_500).SelectMany(n =>
        {
            var start = Now.AddMinutes(30 * random.Next(2, 48 * 400));
            var item = Event($"{kinds[n % kinds.Length]} {random.Next():x} with {random.Next():x}", start, 43.6 + random.Next(20) / 100.0,
                -79.4 + random.Next(20) / 100.0, $"Community centre {random.Next(800)}") with
            {
                Audience = $"Ages {n % 12}–{n % 12 + 5}", Category = kinds[n % kinds.Length], Provider = "Example library",
                Url = $"https://example.org/events/{random.Next():x}{random.Next():x}", Interests = ["Books"]
            };
            return new[] { item, item with { Start = start.AddDays(7), End = start.AddDays(7).AddHours(1) } };
        }).ToArray();
    }

    // L2-284.1. OGGIO_PERF=1 also checks the time.
    [Trait("Category", "Scale")]
    [Fact]
    public async Task TwentyFiveThousandEventsStayUnderOneMegabyteCompressed()
    {
        await Save(Library, Now, Catalogue());

        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/events?area=greater-toronto");
        request.Headers.AcceptEncoding.ParseAdd("gzip");
        var bytes = await (await visitor.SendAsync(request)).Content.ReadAsByteArrayAsync();
        output.WriteLine($"25,000 events, {bytes.Length / 1024.0:F0} KiB compressed");
        Assert.True(bytes.Length <= 1_000_000, $"{bytes.Length} bytes");
        Assert.Equal(25_000, (await Find()).Count);

        if (Environment.GetEnvironmentVariable("OGGIO_PERF") != "1") return;
        var elapsed = new double[200];
        for (var i = 0; i < elapsed.Length; i++)
        {
            using var next = new HttpRequestMessage(HttpMethod.Get, "/api/events?area=greater-toronto");
            next.Headers.AcceptEncoding.ParseAdd("gzip");
            var before = Stopwatch.GetTimestamp();
            using var response = await visitor.SendAsync(next);
            elapsed[i] = Stopwatch.GetElapsedTime(before).TotalMilliseconds;
            response.EnsureSuccessStatusCode();
        }
        Array.Sort(elapsed);
        output.WriteLine($"200 requests, p95 {elapsed[189]:F1} ms, max {elapsed[^1]:F1} ms");
        Assert.True(elapsed[189] <= 300, $"p95 {elapsed[189]:F1} ms exceeds 300 ms.");
    }

    [Fact]
    public async Task ServesFiftyRequestsASecond()
    {
        if (Environment.GetEnvironmentVariable("OGGIO_PERF") != "1") return;
        var seconds = int.TryParse(Environment.GetEnvironmentVariable("OGGIO_LOAD_SECONDS"), out var value) ? value : 300;
        const string path = "/api/events?area=greater-toronto";
        await Save(Library, Now, Catalogue());
        await using var server = Replica();
        server.UseKestrel(0);
        server.StartServer();
        var address = server.Services.GetRequiredService<Microsoft.AspNetCore.Hosting.Server.IServer>().Features
            .Get<Microsoft.AspNetCore.Hosting.Server.Features.IServerAddressesFeature>()!.Addresses.First();
        using var client = new HttpClient { BaseAddress = new Uri(address) };
        client.DefaultRequestHeaders.AcceptEncoding.ParseAdd("gzip");
        reads.Count = 0;
        var size = (await client.GetByteArrayAsync(path)).Length;
        var uncached = reads.Count;
        reads.Count = 0;
        // Start on schedule even when earlier requests are slow, as separate visitors would.
        var times = new ConcurrentBag<double>();
        var run = Stopwatch.StartNew();
        var requests = new List<Task>();
        for (var i = 0; i < seconds * 50; i++)
        {
            var due = TimeSpan.FromMilliseconds(i * 20);
            if (due > run.Elapsed) await Task.Delay(due - run.Elapsed);
            if (i % 50 == 0 && i > 0) clock.Advance(TimeSpan.FromSeconds(1));
            requests.Add(Task.Run(async () =>
            {
                using var response = await client.GetAsync(path);
                response.EnsureSuccessStatusCode();
                await response.Content.ReadAsByteArrayAsync();
                times.Add((run.Elapsed - due).TotalMilliseconds);
            }));
        }
        await Task.WhenAll(requests);
        var sorted = times.Order().ToArray();
        var p95 = sorted[(int)Math.Ceiling(sorted.Length * .95) - 1];
        var saved = 1 - (double)reads.Count / (sorted.Length * uncached);
        output.WriteLine($"{sorted.Length} requests, {size} compressed bytes, p50 {sorted[sorted.Length / 2]:F1} ms, p95 {p95:F1} ms, " +
            $"max {sorted[^1]:F1} ms, {reads.Count} SQL reads instead of {sorted.Length * uncached} ({saved:P2} fewer)");
        Assert.True(p95 < 200, $"p95 {p95:F1} ms");
        Assert.True(saved >= .9, $"{saved:P2} fewer reads");
    }
}
