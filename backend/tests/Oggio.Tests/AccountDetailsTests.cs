// Acceptance Test
// Traces to: L2-094, L2-170, L2-175, L2-176, L2-181
// Description: Read only the signed-in account, keep responses and traces private, refresh Google details and retain no photo after owner erasure.
using System.Diagnostics;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Oggio.Api;
using Xunit.Abstractions;
namespace Oggio.Tests;

public sealed class AccountDetailsTests(ITestOutputHelper output)
{
    private const string Path = "/api/account";
    private static readonly GooglePerson Owner = new("subject-profile-one", "profile-one@example.test", "FirstProfile",
        Picture: "https://lh3.googleusercontent.com/a/first-profile");
    private static readonly GooglePerson Other = new("subject-profile-two", "profile-two@example.test", "OtherProfile",
        Picture: "https://lh4.googleusercontent.com/a/other-profile");

    [Fact]
    public async Task OnlyTheSessionChoosesWhichProfileIsReturned()
    {
        await using var site = new AccountSite();
        using var first = site.Browser();
        using var second = site.Browser();
        await site.SignIn(first, Owner, "sign-up");
        await site.SignIn(second, Other, "sign-up");
        await using var db = site.Database();
        var ids = await db.Accounts.ToDictionaryAsync(x => x.Subject, x => x.Id);
        foreach (var (browser, own, other) in new[] { (first, Owner, Other), (second, Other, Owner) })
        {
            var id = ids[other.Subject];
            using var request = new HttpRequestMessage(HttpMethod.Get, $"{Path}?id={id}&accountId={id}")
            {
                Content = JsonContent.Create(new { id, accountId = id }),
            };
            using var response = await browser.SendAsync(request);
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            Assert.True(response.Headers.CacheControl?.NoStore);
            Assert.Equal(["Cookie"], response.Headers.Vary);
            var profile = await response.Content.ReadFromJsonAsync<JsonElement>();
            Assert.Equal(["createdAt", "email", "name", "pictureUrl"], profile.EnumerateObject().Select(p => p.Name).Order());
            Assert.Equal(own.Name, profile.GetProperty("name").GetString());
            Assert.Equal(own.Email, profile.GetProperty("email").GetString());
            Assert.Equal(own.Picture, profile.GetProperty("pictureUrl").GetString());
            Assert.Equal(site.Clock.GetUtcNow(), profile.GetProperty("createdAt").GetDateTimeOffset());
            using var byId = await browser.GetAsync($"{Path}/{id}");
            Assert.Equal(HttpStatusCode.NotFound, byId.StatusCode);
        }
    }

    [Fact]
    public async Task EverySignedOutResponseIsPrivateAndSetsNoCookie()
    {
        await using var site = new AccountSite();
        using var absent = site.Browser();
        using var unknown = site.Browser();
        unknown.DefaultRequestHeaders.Add("Cookie", "__Host-oggio-session=" + new string('F', 64));
        using var revoked = site.Browser();
        await site.SignIn(revoked, Owner, "sign-up");
        await using (var db = site.Database())
            await db.AccountSessions.ExecuteUpdateAsync(set => set.SetProperty(x => x.EndedAt, site.Clock.GetUtcNow()));
        using var expired = site.Browser();
        await site.SignIn(expired, Owner);
        site.Clock.Advance(TimeSpan.FromDays(30));
        foreach (var browser in new[] { absent, unknown, revoked, expired })
        {
            using var response = await browser.GetAsync(Path);
            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
            Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
            var problem = await response.Content.ReadFromJsonAsync<JsonElement>();
            Assert.Equal(401, problem.GetProperty("status").GetInt32());
            Assert.False(response.Headers.Contains("Set-Cookie"));
            Assert.True(response.Headers.CacheControl?.NoStore);
            Assert.Equal(["Cookie"], response.Headers.Vary);
        }
    }

    [Fact]
    public async Task VaryByCookiePreservesOtherResponseSelectors()
    {
        await using var site = new AccountSite();
        var answer = await site.Server.SendAsync(context =>
        {
            context.Request.Method = HttpMethods.Get;
            context.Request.Path = Path;
            context.Response.Headers.Vary = "Origin";
        });
        Assert.Equal(StatusCodes.Status401Unauthorized, answer.Response.StatusCode);
        Assert.Equal(["Origin", "Cookie"], answer.Response.Headers.GetCommaSeparatedValues("Vary"));
    }

    [Fact]
    public async Task EvenAThrottledAccountResponseVariesByCookie()
    {
        await using var site = new AccountSite();
        using var browser = site.Browser();
        await site.SignIn(browser, Owner, "sign-up");
        await using var db = site.Database();
        var household = (await db.Accounts.SingleAsync()).HouseholdId!;
        var reads = site.Services.GetRequiredService<ReadLimiter>();
        for (var i = 0; i < ReadLimiter.Default; i++) Assert.Null(reads.TrySpend(household));
        using var response = await browser.GetAsync(Path);
        Assert.Equal(HttpStatusCode.TooManyRequests, response.StatusCode);
        Assert.True(response.Headers.CacheControl?.NoStore);
        Assert.Equal(["Cookie"], response.Headers.Vary);
    }

    [Fact]
    public async Task AChangedNameAndPhotoReplaceThePreviousProfile()
    {
        await using var site = new AccountSite();
        using var first = site.Browser();
        using var second = site.Browser();
        await site.SignIn(first, Owner, "sign-up");
        var created = site.Clock.GetUtcNow();
        site.Clock.Advance(TimeSpan.FromDays(1));
        var changed = Owner with { Name = "Renamed", Picture = "https://lh5.googleusercontent.com/new/".PadRight(512, 'a') };
        await site.SignIn(second, changed);
        var profile = await first.GetFromJsonAsync<JsonElement>(Path);
        Assert.Equal(changed.Name, profile.GetProperty("name").GetString());
        Assert.Equal(changed.Picture, profile.GetProperty("pictureUrl").GetString());
        Assert.Equal(created, profile.GetProperty("createdAt").GetDateTimeOffset());
        await site.SignIn(second, changed with { Picture = changed.Picture + "b" });
        Assert.Equal(JsonValueKind.Null, (await first.GetFromJsonAsync<JsonElement>(Path)).GetProperty("pictureUrl").ValueKind);
        await using var db = site.Database();
        Assert.Null((await db.Accounts.SingleAsync()).PictureUrl);
        // Older account rows also pass through the current photo rules before a browser sees them.
        await db.Accounts.ExecuteUpdateAsync(set => set.SetProperty(x => x.PictureUrl, "https://user@lh3.googleusercontent.com/photo"));
        Assert.Equal(JsonValueKind.Null, (await first.GetFromJsonAsync<JsonElement>(Path)).GetProperty("pictureUrl").ValueKind);
    }

    [Fact]
    public async Task RegisteringOneChoiceRetiresOnlyOtherChoicesForThatSubject()
    {
        await using var site = new AccountSite();
        using var waiting = site.Browser();
        using var registering = site.Browser();
        using var unrelated = site.Browser();
        var changed = Owner with { Name = "CurrentProfile", Picture = "https://lh4.googleusercontent.com/new" };
        await site.SignIn(waiting, Owner);
        var stale = await AccountSite.PendingVersion(waiting);
        await site.SignIn(registering, changed);
        var current = await AccountSite.PendingVersion(registering);
        var different = Other with { Subject = Owner.Subject.ToUpperInvariant() };
        await site.SignIn(unrelated, different);
        var untouched = await AccountSite.PendingVersion(unrelated);
        await using var db = site.Database();
        Assert.Equal(2, await db.PendingIdentities.CountAsync(x => x.Subject == Owner.Subject));
        using var created = await registering.PostAsJsonAsync("/api/auth/pending/accept", new { pendingVersion = current });
        Assert.Equal(HttpStatusCode.OK, created.StatusCode);
        Assert.Equal(different.Subject, (await db.PendingIdentities.SingleAsync()).Subject);
        Assert.Equal(untouched, await AccountSite.PendingVersion(unrelated));
        using var refused = await waiting.PostAsJsonAsync("/api/auth/pending/accept", new { pendingVersion = stale });
        Assert.Equal(HttpStatusCode.Gone, refused.StatusCode);
        Assert.Equal(changed.Picture, (await db.Accounts.SingleAsync()).PictureUrl);
        // The other browser can still sign in afresh without invalidating the first session.
        await site.SignIn(waiting, changed);
        foreach (var browser in new[] { waiting, registering })
            Assert.Equal(changed.Picture, (await browser.GetFromJsonAsync<JsonElement>(Path)).GetProperty("pictureUrl").GetString());
        Assert.Equal(1, await db.Accounts.CountAsync());
    }

    [Fact]
    public async Task ErasingOneOwnerLeavesNoCopyOfTheirPhoto()
    {
        await using var site = new AccountSite();
        using var waiting = site.Browser();
        using var owner = site.Browser();
        using var other = site.Browser();
        // A pending choice in one browser must not outlive registration on another.
        Assert.Equal("/sign-in?state=no-account", await site.SignIn(waiting, Owner));
        var pendingVersion = await AccountSite.PendingVersion(waiting);
        await site.SignIn(owner, Owner, "sign-up");
        await site.SignIn(other, Other, "sign-up");
        await using var db = site.Database();
        var id = await db.Accounts.Where(x => x.Subject == Owner.Subject && x.PictureUrl == Owner.Picture)
            .Select(x => x.Id).SingleAsync();
        // L2-181.7 tests the data lifetime directly. L2-218 owns the account-deletion endpoint.
        await using (var transaction = await db.Database.BeginTransactionAsync())
        {
            Assert.Equal(1, await db.AccountSessions.Where(x => x.AccountId == id).ExecuteDeleteAsync());
            Assert.Equal(1, await db.Accounts.Where(x => x.Id == id).ExecuteDeleteAsync());
            await transaction.CommitAsync();
        }
        Assert.False(await db.PendingIdentities.AnyAsync(x => x.Subject == Owner.Subject || x.PictureUrl == Owner.Picture));
        var remaining = await db.Accounts.SingleAsync();
        Assert.Equal((Other.Subject, Other.Picture), (remaining.Subject, remaining.PictureUrl));
        Assert.Equal(remaining.Id, (await db.AccountSessions.SingleAsync()).AccountId);
        Assert.Equal(HttpStatusCode.Unauthorized, (await owner.GetAsync(Path)).StatusCode);
        Assert.Equal(Other.Picture, (await other.GetFromJsonAsync<JsonElement>(Path)).GetProperty("pictureUrl").GetString());
        using var stale = await waiting.PostAsJsonAsync("/api/auth/pending/accept", new { pendingVersion });
        Assert.Equal(HttpStatusCode.Gone, stale.StatusCode);
    }

    [Fact]
    public async Task AccountTracesContainOnlyTheRequestDetails()
    {
        using var reads = new AccountReads(2);
        await using var site = new AccountSite(log: reads.Log);
        using var browser = site.Browser();
        using var visitor = site.Browser();
        await site.SignIn(browser, Owner, "sign-up");
        foreach (var client in new[] { browser, visitor })
        {
            reads.Mark(client);
            using var response = await client.GetAsync(Path + "?ignored=" + Owner.Email);
            Assert.Equal(client == browser ? HttpStatusCode.OK : HttpStatusCode.Unauthorized, response.StatusCode);
        }
        var requests = await reads.Completed();
        Assert.Equal([200, 401], requests.Select(span => (int)span.GetTagItem("http.response.status_code")!).Order());
        var telemetry = reads.Log.Spans.SelectMany(span => span.TagObjects.Concat(span.Events.SelectMany(e => e.Tags)));
        var records = reads.Log.Records.Select(r => r.Text + " " + string.Join(" ", r.Fields.Values) + " " + r.Exception);
        var captured = string.Join("\n", records.Concat(telemetry.Select(t => $"{t.Key}={t.Value}")));
        foreach (var secret in new[] { Owner.Name, Owner.Email, Owner.Subject, Owner.Picture! })
            Assert.DoesNotContain(secret, captured, StringComparison.OrdinalIgnoreCase);
    }

    [Trait("Category", "Scale")]
    [Fact]
    public async Task TwoHundredWarmAccountReadsMeetTheServerBudget()
    {
        const int warmUp = 30, measured = 200;
        using var reads = new AccountReads(measured);
        await using var site = new AccountSite(log: reads.Log);
        using var browser = site.Browser();
        await site.SignIn(browser, Owner, "sign-up");
        for (var i = 0; i < warmUp; i++)
        {
            using var response = await browser.GetAsync(Path);
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        }
        reads.Mark(browser);
        for (var i = 0; i < measured; i++)
        {
            // Respect the real 120 reads/minute limit. Advancing the fixture clock does not affect Activity.Duration.
            if (i % 100 == 0) site.Clock.Advance(TimeSpan.FromMinutes(1));
            using var response = await browser.GetAsync(Path);
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            var profile = await response.Content.ReadFromJsonAsync<JsonElement>();
            Assert.Equal(Owner.Email, profile.GetProperty("email").GetString());
        }
        var requests = await reads.Completed();
        Assert.All(requests, span => Assert.Equal(200, span.GetTagItem("http.response.status_code")));
        var samples = requests.Select(span => span.Duration.TotalMilliseconds).Order().ToArray();
        Assert.Equal(measured, samples.Length);
        var p95 = samples[(int)Math.Ceiling(measured * 0.95) - 1];
        output.WriteLine($"GET /api/account, {measured} server spans after {warmUp} warm-ups, p95 {p95:F2} ms, max {samples[^1]:F2} ms");
        if (Environment.GetEnvironmentVariable("OGGIO_PERF") == "1")
            Assert.True(p95 <= 50, $"Account read p95 {p95:F2} ms exceeds 50 ms.");
    }

    // TestServer can deliver a response before its server span stops. The listener is global,
    // so use a distinct trace for this test and attach it only after sign-in and warm-up.
    private sealed class AccountReads : IDisposable
    {
        private readonly ActivityTraceId trace = ActivityTraceId.CreateRandom();
        private readonly TaskCompletionSource finished = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public LoggingTests.Capture Log { get; }

        public AccountReads(int expected)
        {
            var count = 0;
            Log = new LoggingTests.Capture(span =>
            {
                if (span.TraceId == trace && Interlocked.Increment(ref count) == expected) finished.TrySetResult();
            });
        }

        public void Mark(HttpClient browser) =>
            browser.DefaultRequestHeaders.Add("traceparent", $"00-{trace}-{ActivitySpanId.CreateRandom()}-01");

        public async Task<Activity[]> Completed()
        {
            await finished.Task.WaitAsync(TimeSpan.FromSeconds(10));
            var requests = Log.Spans.Where(span => span.TraceId == trace).ToArray();
            foreach (var span in requests)
            {
                Assert.Equal(ActivityKind.Server, span.Kind);
                Assert.Equal(Path, span.GetTagItem("url.path"));
                Assert.Equal("api/account", span.GetTagItem("http.route"));
                Assert.True(span.Duration > TimeSpan.Zero);
                Assert.Null(span.GetTagItem("url.query"));
            }
            return requests;
        }

        public void Dispose() => Log.Dispose();
    }
}
