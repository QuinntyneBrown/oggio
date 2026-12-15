// Traces to: L2-102
// Run with OGGIO_PERF=1 for the sustained load check. OGGIO_LOAD_SECONDS changes its length.
using System.Collections.Concurrent;
using System.Data.Common;
using System.Diagnostics;
using System.Net;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Oggio.Application.Discovery;
using Oggio.Domain;
using Oggio.Infrastructure;
using Oggio.Infrastructure.Discovery;
using Xunit.Abstractions;

namespace Oggio.Tests;

public sealed class CalendarCacheTests(ITestOutputHelper output) : IAsyncLifetime
{
    private const string Path = "/toronto-v1.json";
    private static readonly DateTimeOffset Now = new(2026, 7, 10, 20, 0, 0, TimeSpan.Zero);
    private static readonly Registry Registry = new([Feed("toronto-drop-in", 1), Feed("toronto-library", 2)]);
    private readonly Clock clock = new(Now);
    private readonly Reads reads = new();
    private readonly string file = System.IO.Path.Combine(System.IO.Path.GetTempPath(), $"oggio-cache-{Guid.NewGuid():N}.db");

    private static Source Feed(string format, int id) => new("Toronto", format,
        new($"https://ckan0.cf.opendata.inter.prod-toronto.ca/api/3/action/datastore_search?resource_id={id}"),
        "America/Toronto", true, "https://open.toronto.ca/open-data-licence/", []);

    private sealed class Reads : DbCommandInterceptor
    {
        public int Count;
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
            if (Fail) throw new TimeoutException("The test database is offline.");
            return ValueTask.FromResult(result);
        }
    }

    private FamilyDb Database() => new(new DbContextOptionsBuilder<FamilyDb>()
        .UseSqlite($"Data Source={file};Pooling=False").AddInterceptors(reads).Options);

    // Each call is a separate process with its own memory and the same database.
    private WebApplicationFactory<Program> Replica() => new WebApplicationFactory<Program>().WithWebHostBuilder(builder => builder
        .UseEnvironment("Testing").UseWebRoot(System.IO.Path.Combine(AppContext.BaseDirectory, "public"))
        .ConfigureServices(services =>
        {
            services.AddScoped(_ => Database());
            services.AddSingleton<TimeProvider>(clock);
            services.AddSingleton(Registry);
        }));

    private async Task Save(string title, int sessions = 1)
    {
        await using var db = Database();
        using var index = new PublicCalendarIndex(clock, Registry);
        var store = new FeedStore(db, index);
        foreach (var source in Registry.Sources)
        {
            var library = source.Format == "toronto-library";
            var listings = Enumerable.Range(0, library ? 1 : sessions).Select(n =>
            {
                var start = Now.AddHours(1 + n % 600);
                return new Listing(library ? "Story time" : title + " " + n % 300, start, start.AddHours(1), "Centre " + n % 120,
                    43.6, -79.4, library ? "https://tpl.bibliocommons.com/events/1" : "https://www.toronto.ca/facility/" + n % 120,
                    null, 6, 12, [], Now, Audience: "Ages 6–12", Category: "Sports",
                    Provider: library ? "Toronto Public Library" : "Toronto recreation");
            }).ToArray();
            await store.Put(new(source.Url.AbsoluteUri, clock.GetUtcNow(), null, null, listings), default);
        }
        reads.Count = 0;
    }

    public async Task InitializeAsync()
    {
        await using var db = Database();
        await db.Database.MigrateAsync();
    }
    public Task DisposeAsync()
    {
        File.Delete(file);
        return Task.CompletedTask;
    }

    [Fact]
    public async Task EveryReplicaFindsARefreshAndRepeatedRequestsUseFewReads()
    {
        await Save("Swim");
        await using var first = Replica();
        await using var second = Replica();
        using var one = first.CreateClient();
        using var two = second.CreateClient();
        Assert.Contains("Swim", await one.GetStringAsync(Path));
        var uncached = reads.Count;
        Assert.Equal(3, uncached); // One revision check and two calendars.
        Assert.Contains("Swim", await two.GetStringAsync(Path));
        reads.Count = 0;
        for (var i = 0; i < 100; i++) await one.GetStringAsync(Path);
        Assert.Equal(0, reads.Count);

        clock.Advance(PublishedCalendarCache.CheckEvery);
        await one.GetStringAsync(Path);
        Assert.Equal(1, reads.Count); // Unchanged, so no calendar was loaded.

        await Save("Skate");
        clock.Advance(PublishedCalendarCache.CheckEvery);
        Assert.Contains("Skate", await one.GetStringAsync(Path));
        Assert.Contains("Skate", await two.GetStringAsync(Path));

        // A new replica starts with an empty cache.
        await using var third = Replica();
        using var three = third.CreateClient();
        Assert.Contains("Skate", await three.GetStringAsync(Path));
    }

    [Fact]
    public async Task ADatabaseFailureNeverExtendsTheDeadline()
    {
        await Save("Swim");
        await using var app = Replica();
        using var client = app.CreateClient();
        await client.GetStringAsync(Path);
        reads.Fail = true;
        clock.Advance(PublishedCalendarCache.CheckEvery);
        using (var saved = await client.GetAsync(Path))
        {
            Assert.Equal(HttpStatusCode.OK, saved.StatusCode);
            Assert.Equal(TimeSpan.FromSeconds(870), saved.Headers.CacheControl?.MaxAge);
        }
        clock.Advance(TimeSpan.FromSeconds(840));
        using (var last = await client.GetAsync(Path))
        {
            Assert.Equal(TimeSpan.FromSeconds(30), last.Headers.CacheControl?.MaxAge);
            Assert.Equal(TimeSpan.FromSeconds(30), last.Headers.CacheControl?.SharedMaxAge);
        }
        clock.Advance(TimeSpan.FromSeconds(30));
        using var expired = await client.GetAsync(Path);
        Assert.False(expired.IsSuccessStatusCode);
        Assert.False(expired.Headers.CacheControl?.Public ?? false);
    }

    private sealed class SlowFeeds : IFeedStore
    {
        public TaskCompletionSource Hold = new();
        public readonly TaskCompletionSource Started = new();
        public int Checks;
        public DateTimeOffset Stamp = Now;
        public async Task<DateTimeOffset?[]> Revisions(string[] urls, CancellationToken token)
        {
            Interlocked.Increment(ref Checks);
            Started.TrySetResult();
            await Hold.Task.WaitAsync(token);
            return urls.Select(_ => (DateTimeOffset?)Stamp).ToArray();
        }
        public Task<FeedSnapshot?> Find(string url, CancellationToken token)
        {
            var library = url.EndsWith('2');
            return Task.FromResult<FeedSnapshot?>(new(url, Stamp, null, null, [new("Swim", Now.AddHours(1), Now.AddHours(2), "Centre",
                43.6, -79.4, library ? "https://tpl.bibliocommons.com/events/1" : "https://www.toronto.ca/facility", null, 6, 12, [], Now,
                Provider: library ? "Toronto Public Library" : "Toronto recreation")]));
        }
        public Task Put(FeedSnapshot snapshot, CancellationToken token) => throw new InvalidOperationException();
    }

    [Fact]
    public async Task ACancelledFirstRequestDoesNotFailTheRequestsWaitingForIt()
    {
        var feeds = new SlowFeeds();
        using var cache = new PublishedCalendarCache(Registry, clock);
        using var stop = new CancellationTokenSource();
        var leader = cache.Read(feeds, stop.Token);
        await feeds.Started.Task;
        var waiting = Enumerable.Range(0, 8).Select(_ => cache.Read(feeds, default)).ToArray();
        stop.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => leader);
        feeds.Hold.SetResult();
        var files = await Task.WhenAll(waiting);
        Assert.NotNull(files[0]);
        Assert.All(files, item => Assert.Same(files[0], item));
        Assert.Equal(2, feeds.Checks); // The cancelled request, then one shared load.
    }

    [Fact]
    public async Task ASlowRevisionCheckDoesNotHoldUpOtherReaders()
    {
        var feeds = new SlowFeeds();
        feeds.Hold.SetResult();
        using var cache = new PublishedCalendarCache(Registry, clock);
        var saved = await cache.Read(feeds, default);
        feeds.Hold = new();
        clock.Advance(PublishedCalendarCache.CheckEvery);
        feeds.Stamp = clock.GetUtcNow();
        var checking = cache.Read(feeds, default);
        Assert.Same(saved, await cache.Read(feeds, default).WaitAsync(TimeSpan.FromSeconds(5)));
        Assert.False(checking.IsCompleted);
        feeds.Hold.SetResult();
        Assert.NotSame(saved, await checking);
    }

    [Fact]
    public async Task ServesFiftyRequestsASecond()
    {
        if (Environment.GetEnvironmentVariable("OGGIO_PERF") != "1") return;
        var seconds = int.TryParse(Environment.GetEnvironmentVariable("OGGIO_LOAD_SECONDS"), out var value) ? value : 300;
        await Save("Swim", 30_000);
        await using var app = Replica();
        app.UseKestrel(0);
        app.StartServer();
        var address = app.Services.GetRequiredService<Microsoft.AspNetCore.Hosting.Server.IServer>().Features
            .Get<Microsoft.AspNetCore.Hosting.Server.Features.IServerAddressesFeature>()!.Addresses.First();
        using var client = new HttpClient { BaseAddress = new Uri(address) };
        client.DefaultRequestHeaders.AcceptEncoding.ParseAdd("gzip, br");
        var size = (await client.GetByteArrayAsync(Path)).Length;
        var uncached = reads.Count - 1; // Without a cache there is no revision check.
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
                using var response = await client.GetAsync(Path);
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
