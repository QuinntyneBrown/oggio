// Acceptance Test
// Traces to: L2-054, L2-055, L2-058, L2-113, L2-318
// Description: Scheduled and manual checks retain queryable history, restrict preview destinations and require owner approval for registry changes.
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Oggio.Api;
using Oggio.Application;
using Oggio.Application.Discovery;
using Oggio.Domain;
using Oggio.Infrastructure;
using Oggio.Infrastructure.Discovery;

namespace Oggio.Tests;

public class AdminJobsTests
{
    private const string Root = "/api/admin/jobs";
    private static Source Listed(string host) => new("Toronto", "ical", new($"https://{host}.example/events"),
        "America/Toronto", true, "Public", new() { ["Pool"] = new(43, -79) });
    private sealed class Launcher : IJobLauncher
    {
        public List<string> Requests { get; } = [];
        public bool Start(string id) { Requests.Add(id); return true; }
    }
    private sealed class Publisher : IFetcher
    {
        public int Calls;
        public Task<Download?> Read(Source source, FeedSnapshot? previous, CancellationToken token)
        {
            Interlocked.Increment(ref Calls);
            var data = source.Url.Host.Split('.')[0] switch
            {
                "broken" => null,
                "empty" => "",
                _ => "BEGIN:VEVENT\r\nUID:1\r\nDTSTART:20261221T170000Z\r\nDTEND:20261221T190000Z\r\nSUMMARY:Family swim\r\nLOCATION:Pool\r\nEND:VEVENT\r\n"
            };
            return Task.FromResult<Download?>(data == null ? null :
                new("BEGIN:VCALENDAR\r\nVERSION:2.0\r\n" + data + "END:VCALENDAR"));
        }
    }

    [Fact]
    public async Task ScheduledAndManualUseTheSameChecksAndKeepHistory()
    {
        var sources = new[] { "one", "two", "early", "broken", "empty" }.Select(Listed).ToArray();
        var launcher = new Launcher();
        var publisher = new Publisher();
        await using var site = new AdminApiTests.Site(extend: b => b.ConfigureServices(s =>
        {
            s.AddSingleton(new Registry(sources));
            s.AddSingleton<IJobLauncher>(launcher);
            s.AddSingleton<IFetcher>(publisher);
            s.AddScoped<IListings, FeedStore>();
            s.AddSingleton<Oggio.Application.Recommendations.IEmbeddings>(new VectorRecommendationsTests.TopicEmbeddings());
            s.AddScoped<Oggio.Application.Recommendations.EventEmbedder>();
        }));
        using var browser = site.Browser();
        Assert.Equal(HttpStatusCode.Unauthorized, (await browser.GetAsync(Root)).StatusCode);
        await site.SignIn(browser, "owner@example.org");
        using var scope = site.Services.CreateScope();
        var services = scope.ServiceProvider;
        var store = services.GetRequiredService<IFeedStore>();
        var now = site.Clock.GetUtcNow();
        var prior = new Listing("Earlier swim", now.AddHours(-4), now.AddHours(-3), "Pool", 43, -79,
            "https://broken.example/swim", 0, 0, 120, [], null);
        await store.Put(new(sources[3].Url.AbsoluteUri, now.AddDays(-1), null, null, [prior]), default);
        var worker = services.GetRequiredService<DiscoveryWorker>();
        var first = await worker.Execute([sources[2]], false, null, "CLI", default);
        // L2-318 criterion 1: each run embeds what changed, and only that.
        Assert.Equal(new(1, 0, 0, 0, 0), first!.Embeddings);
        var run = (await worker.Execute(sources, true, null, "Scheduled", default))!;
        Assert.Equal(new(0, 0, 1, 0, 0), run.Embeddings);
        Assert.Equal("Partial", run.Status);
        Assert.Equal(1, run.UniqueChecked);
        Assert.Equal(1, run.Upcoming);
        Assert.Equal(2, run.Results.Count(r => r.Added == 1));
        Assert.Contains(run.Results, r => r.Reason == "Not due");
        Assert.Contains(run.Results, r => r.Reason == "Publisher unavailable");
        using var fresh = site.Services.CreateScope();
        var kept = await fresh.ServiceProvider.GetRequiredService<IFeedStore>().Find(sources[3].Url.AbsoluteUri, default);
        Assert.Equal(prior.Title, Assert.Single(kept!.Listings).Title);
        Assert.Contains(run.Results, r => r.Checked == 0);
        var calls = publisher.Calls;
        var overview = await browser.GetFromJsonAsync<JsonElement>(Root);
        Assert.Equal(5, overview.GetProperty("sources").GetArrayLength());
        Assert.Equal(calls, publisher.Calls);
        var start = Root + "/runs";
        Assert.Equal(HttpStatusCode.BadRequest, (await browser.PostAsJsonAsync(start,
            new { requestId = Guid.NewGuid(), sources = Array.Empty<string>() })).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await browser.PostAsJsonAsync(start,
            new { requestId = Guid.NewGuid(), all = true, reviewed = new[] { "obsolete" } })).StatusCode);
        var selection = new[] { RefreshEstimate.Id(sources[3]) };
        for (var i = 0; i < 2; i++)
            Assert.Equal(HttpStatusCode.Accepted, (await browser.PostAsJsonAsync(start,
                new { requestId = Guid.NewGuid(), sources = selection })).StatusCode);
        var retry = await worker.Execute(sources, true, Assert.Single(launcher.Requests), "Manual", default);
        Assert.Equal("Failed", retry!.Status);
        Assert.Single(retry.Results);
        site.Clock.Advance(TimeSpan.FromDays(1));
        var next = await worker.Execute(sources, true, null, "Scheduled", default);
        Assert.Equal(0, next!.Results.Sum(r => r.Added));
        var history = services.GetRequiredService<JobHistory>();
        await history.Reconcile(await history.Recent(default), run.Execution!, "Succeeded", now, now.AddSeconds(1), default);
        await history.Reconcile(await history.Recent(default), "missed", "Failed", now, now.AddSeconds(1), default);
        Assert.Contains(await history.Recent(default), r => r.Execution == "missed" && r.Status == "Failed");
        Assert.Equal("Partial", (await history.Find(run.Id, default))!.Status);
        Assert.Equal(1, (await history.Find(run.Id, default))!.Upcoming);
        Assert.Equal("Timed out", (run with { Status = "Running" }).Expire(site.Clock.GetUtcNow()).Status);
        Assert.Equal("Failed", (run with { Status = "Queued", StartedAt = null }).Expire(site.Clock.GetUtcNow()).Status);
        site.Clock.Advance(TimeSpan.FromDays(91));
        await history.Cleanup(default);
        Assert.Null(await history.Find(run.Id, default));
    }

    [Fact]
    public async Task PreviewIsIsolatedAndApprovalNeedsCurrentOwnerAndRevision()
    {
        var publisher = new Publisher();
        await using var site = new AdminApiTests.Site(extend: b => b.ConfigureServices(s =>
        {
            s.AddSingleton<IFetcher>(publisher);
            s.AddScoped<IListings, FeedStore>();
        }));
        using var owner = site.Browser();
        await site.SignIn(owner, "owner@example.org");
        var mapping = new SourceMapping("https://new.example/feed.ics", "New pool", "Toronto", "America/Toronto",
            "ical", "Pool", 43, -79, "Pool", "https://new.example/terms", "Hosted listings");
        var draft = new { mapping, action = "draft" };
        var save = Root + "/sources";
        var response = await owner.PostAsJsonAsync(save, draft);
        response.EnsureSuccessStatusCode();
        var revision = (await response.Content.ReadFromJsonAsync<SourceRevision>())!;
        Assert.False(revision.Enabled);
        Assert.Equal(HttpStatusCode.Conflict, (await owner.PostAsJsonAsync(save, draft)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await owner.PostAsJsonAsync(Root + "/preview",
            new { mapping = mapping with { Url = "https://user:secret@127.0.0.1" }, action = "draft" })).StatusCode);
        Assert.Equal(0, publisher.Calls);
        var edit = new { revision.Id, revision.Version, mapping, action = "approve", permission = true };
        var preview = await owner.PostAsJsonAsync(Root + "/preview", edit);
        Assert.Single((await preview.Content.ReadFromJsonAsync<SourcePreview>())!.Samples);
        using var scope = site.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<FamilyDb>();
        Assert.Empty(await ManagedSources.Active(db, default));
        Assert.Empty(db.Feeds);
        (await owner.PostAsJsonAsync(save, edit)).EnsureSuccessStatusCode();
        Assert.Single(await ManagedSources.Active(db, default));
        Assert.Equal(HttpStatusCode.Conflict, (await owner.PostAsJsonAsync(save, edit)).StatusCode);
        var worker = scope.ServiceProvider.GetRequiredService<DiscoveryWorker>();
        var run = await worker.Execute([], true, null, "Scheduled", default);
        Assert.Equal(1, run!.Upcoming);
        var events = await owner.GetFromJsonAsync<EventList>("/api/admin/events?run=" + run.Id);
        Assert.Equal("Family swim", Assert.Single(events!.Events).Title);
        var pause = new { revision.Id, version = 2, mapping, action = "pause" };
        (await owner.PostAsJsonAsync(save, pause)).EnsureSuccessStatusCode();
        Assert.Empty(await ManagedSources.Active(db, default));
        var hidden = await owner.GetFromJsonAsync<EventList>("/api/admin/events?run=" + run.Id);
        Assert.Empty(hidden!.Events);
        (await owner.PostAsJsonAsync(save, new { revision.Id, version = 3, mapping, action = "resume" })).EnsureSuccessStatusCode();
        Assert.Single(await ManagedSources.Active(db, default));
        (await owner.PostAsJsonAsync(save, new { revision.Id, version = 4, mapping, action = "rollback" })).EnsureSuccessStatusCode();
        Assert.Empty(await ManagedSources.Active(db, default));
        using var editor = site.Browser();
        await owner.PostAsJsonAsync("/api/admin/admins", new { email = "editor@example.org", role = "Editor" });
        await site.SignIn(editor, "editor@example.org");
        Assert.Equal(HttpStatusCode.OK, (await editor.GetAsync(Root)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await editor.PostAsJsonAsync(save, draft)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await editor.PostAsJsonAsync(Root + "/runs",
            new { requestId = Guid.NewGuid(), all = true })).StatusCode);
    }

    [Fact]
    public async Task NinetyDaysOfHistoryAreQueryableWithoutPublisherTraffic()
    {
        var publisher = new Publisher();
        var sources = Enumerable.Range(0, 60).Select(n => Listed($"city{n}")).ToArray();
        await using var site = new AdminApiTests.Site(extend: b => b.ConfigureServices(s =>
        {
            s.AddSingleton(new Registry(sources));
            s.AddSingleton<IFetcher>(publisher);
        }));
        using var owner = site.Browser();
        await site.SignIn(owner, "owner@example.org");
        using var scope = site.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<FamilyDb>();
        var ids = sources.Select(RefreshEstimate.Id).ToArray();
        for (var i = 0; i < 360; i++)
        {
            var at = site.Clock.GetUtcNow().AddHours(-6 * i);
            var run = new JobRun(Guid.NewGuid().ToString("N"), "Discovery", "Scheduled", "All", ids, null, at)
            {
                StartedAt = at, EndedAt = at.AddMinutes(1), Status = "Completed",
                Results = sources.Select(s => new SourceResult(RefreshEstimate.Id(s), s.Url.Host, at, at.AddSeconds(1),
                    "Completed", null, 10, 1, 2, 7, 0, 0, 0, 2, 15000, at.AddHours(2))).ToArray()
            };
            db.Add(new AdminDocument { Id = "run-" + run.Id, Data = JsonSerializer.Serialize(run) });
        }
        await db.SaveChangesAsync();
        foreach (var path in new[] { Root, Root + "/attempts" })
        {
            var samples = new List<long>();
            for (var n = 0; n < (Environment.GetEnvironmentVariable("OGGIO_JOBS_BENCHMARK") == "1" ? 20 : 1); n++)
            {
                var watch = System.Diagnostics.Stopwatch.StartNew();
                var data = await owner.GetFromJsonAsync<JsonElement>(path);
                Assert.Equal(path == Root ? 360 : 21600, (path == Root ? data.GetProperty("runs") : data).GetArrayLength());
                samples.Add(watch.ElapsedMilliseconds);
                if (path != Root || n > 0) continue;
                // L2-353 criterion 3: 60 sources read 10 events each, four times a day, on each of 14 days.
                var read = data.GetProperty("read").EnumerateArray().ToArray();
                var yesterday = site.Clock.GetUtcNow().AddDays(-1).ToString("yyyy-MM-dd");
                Assert.Equal(14, read.Length);
                Assert.All(read, r => Assert.Equal(sources[0].Format, r.GetProperty("format").GetString()));
                Assert.Equal(2400, read.Single(r => r.GetProperty("day").GetString() == yesterday)
                    .GetProperty("count").GetInt32());
                // L2-354 criterion 2: how the source's reads went, and the last seven of them.
                var listed = data.GetProperty("sources")[0];
                Assert.Equal((100, 1, 1, 2, 0), (listed.GetProperty("health").GetInt32(),
                    listed.GetProperty("seconds").GetInt32(), listed.GetProperty("added").GetInt32(),
                    listed.GetProperty("updated").GetInt32(), listed.GetProperty("rejected").GetInt32()));
                Assert.Equal("Completed", listed.GetProperty("result").GetString());
                // L2-355 criterion 2: its address, without the query string.
                Assert.Equal(sources[0].Url.GetLeftPart(UriPartial.Path), listed.GetProperty("url").GetString());
                Assert.Equal(Enumerable.Repeat(10, 7), data.GetProperty("trends").GetProperty(listed.GetProperty("id").GetString()!)
                    .EnumerateArray().Select(x => x.GetInt32()));
            }
            if (samples.Count == 20) Console.WriteLine("Jobs p95 {0} {1} ms", path, samples.Order().ElementAt(18));
        }
        Assert.Equal(0, publisher.Calls);
    }

    [Theory]
    [InlineData("127.0.0.1")]
    [InlineData("169.254.169.254")]
    [InlineData("192.0.2.1")]
    [InlineData("::ffff:10.0.0.1")]
    [InlineData("fe80::1")]
    [InlineData("2001:db8::1")]
    public void RejectsNonPublicDestinations(string ip) => Assert.False(PublicPublisher.Routable(IPAddress.Parse(ip)));
}
