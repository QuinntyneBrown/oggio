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
    private static Source Calendar(string host) => new("Toronto", "ical", new($"https://{host}.example/calendar"),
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
        var sources = new[] { "one", "two", "early", "broken", "empty" }.Select(Calendar).ToArray();
        var launcher = new Launcher();
        var publisher = new Publisher();
        await using var site = new AdminApiTests.Site(extend: b => b.ConfigureServices(s =>
        {
            s.AddSingleton(new Registry(sources));
            s.AddSingleton<IJobLauncher>(launcher);
            s.AddSingleton<IFetcher>(publisher);
            s.AddScoped<IListings, FeedStore>();
        }));
        using var browser = site.Browser();
        Assert.Equal(HttpStatusCode.Unauthorized, (await browser.GetAsync(Root)).StatusCode);
        await site.SignIn(browser, "owner@example.org");
        using var scope = site.Services.CreateScope();
        var services = scope.ServiceProvider;
        var store = services.GetRequiredService<IFeedStore>();
        var now = site.Clock.GetUtcNow();
        await store.Put(new(sources[3].Url.AbsoluteUri, now.AddDays(-1), null, null, []), default);
        var worker = services.GetRequiredService<DiscoveryWorker>();
        await worker.Execute([sources[2] with { Url = sources[2].Url }], false, null, "CLI", default);
        var run = (await worker.Execute(sources, true, null, "Scheduled", default))!;
        Assert.Equal("Partial", run.Status);
        Assert.Equal(1, run.UniqueChecked);
        Assert.Equal(1, run.Upcoming);
        Assert.Equal(2, run.Results.Count(r => r.Added == 1));
        Assert.Contains(run.Results, r => r.Reason == "Not due");
        Assert.Contains(run.Results, r => r.Reason == "Publisher unavailable");
        Assert.Contains(run.Results, r => r.Checked == 0);
        var calls = publisher.Calls;
        var overview = await browser.GetFromJsonAsync<JsonElement>(Root);
        Assert.Equal(5, overview.GetProperty("sources").GetArrayLength());
        Assert.Equal(calls, publisher.Calls);
        var start = Root + "/runs";
        Assert.Equal(HttpStatusCode.BadRequest, (await browser.PostAsJsonAsync(start,
            new { requestId = Guid.NewGuid(), sources = Array.Empty<string>() })).StatusCode);
        var selection = new[] { CalendarEstimate.Id(sources[3]) };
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
        Assert.Equal(1, (await history.Find(run.Id, default))!.Upcoming);
        Assert.Equal("Timed out", (run with { Status = "Running" }).Expire(site.Clock.GetUtcNow()).Status);
        Assert.Equal("Failed", (run with { Status = "Queued", StartedAt = null }).Expire(site.Clock.GetUtcNow()).Status);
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
        var mapping = new CalendarMapping("https://new.example/feed.ics", "New pool", "Toronto", "America/Toronto",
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
        Assert.Single((await preview.Content.ReadFromJsonAsync<CalendarPreview>())!.Samples);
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
        using var editor = site.Browser();
        await owner.PostAsJsonAsync("/api/admin/admins", new { email = "editor@example.org", role = "Editor" });
        await site.SignIn(editor, "editor@example.org");
        Assert.Equal(HttpStatusCode.OK, (await editor.GetAsync(Root)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await editor.PostAsJsonAsync(save, draft)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await editor.PostAsJsonAsync(Root + "/runs",
            new { requestId = Guid.NewGuid(), all = true })).StatusCode);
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
