// Acceptance Test
// Traces to: L2-171, L2-172, L2-177, L2-185, L2-188, L2-200, L2-204
// Description: Local sign-out revokes only the caller, retires its push subscriptions and keeps the household available on this browser.
using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;
using Oggio.Api;
using Oggio.Api.Accounts;
namespace Oggio.Tests;

public sealed class AccountSignOutTests
{
    private const string SignOut = "/api/auth/sign-out";
    private const string Session = "__Host-oggio-session=";
    private static readonly GooglePerson Owner = new("family-one", "one@example.test");
    private static readonly GooglePerson Other = new("family-two", "two@example.test");
    private static readonly string PublicKey = WebEncoders.Base64UrlEncode([4, .. new byte[64]]);
    private static readonly string Secret = WebEncoders.Base64UrlEncode(Enumerable.Repeat((byte)67, 16).ToArray());

    private static async Task<string> Open(AccountSite site, HttpClient browser, GooglePerson person)
    {
        using var response = await site.Return(browser, person, "sign-up");
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        return Assert.Single(response.Headers.GetValues("Set-Cookie"),
            cookie => cookie.StartsWith(Session, StringComparison.Ordinal))[Session.Length..].Split(';')[0];
    }

    private static async Task Subscribe(AccountSite site, string raw, string endpoint)
    {
        await using var db = site.Database();
        Assert.True(await new AccountStore(db, site.Clock).SavePush(BrowserSession.Hash(raw), endpoint, PublicKey, Secret, default));
    }

    [Fact]
    public async Task SignOutDeletesThisBrowsersSubscriptionsBeforeRevokingOnlyItsSession()
    {
        await using var site = new AccountSite();
        using var shared = site.Browser();
        using var phone = site.Browser();
        using var separate = site.Browser();
        var raw = await Open(site, shared, Owner);
        (await shared.PutAsJsonAsync("/api/steps/about", new { name = "Ada", home = "solo" })).EnsureSuccessStatusCode();
        var saved = await shared.GetStringAsync("/api/household");
        var mobile = await Open(site, phone, Owner);
        var other = await Open(site, separate, Other);
        await Subscribe(site, raw, "https://push.example.test/shared");
        await Subscribe(site, raw, "https://push.example.test/old-shared");
        await Subscribe(site, mobile, "https://push.example.test/phone");
        await Subscribe(site, other, "https://push.example.test/other");
        await using var db = site.Database();
        await db.Database.ExecuteSqlRawAsync("""
            CREATE TRIGGER RemovePushFirst BEFORE UPDATE OF EndedAt ON AccountSessions
            WHEN EXISTS (SELECT 1 FROM PushSubscriptions WHERE SessionId = OLD.Id)
            BEGIN SELECT RAISE(ABORT, 'subscription still present'); END;
            """);
        using var response = await shared.PostAsync(SignOut, null);
        AssertSignedOut(response);
        using var again = await shared.PostAsync(SignOut, null);
        AssertSignedOut(again);
        Assert.Equal(saved, await shared.GetStringAsync("/api/household"));
        Assert.Equal(saved, await phone.GetStringAsync("/api/household"));
        Assert.Equal(HttpStatusCode.OK, (await phone.GetAsync("/api/account")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await separate.GetAsync("/api/account")).StatusCode);
        Assert.Equal(new[] { BrowserSession.Hash(mobile), BrowserSession.Hash(other) }.Order(),
            (await db.PushSubscriptions.Select(p => p.SessionId).ToListAsync()).Order());
    }

    [Fact]
    public async Task FailedPushCleanupStillRevokesAndAnOldCookieCanOnlyRetryCleanup()
    {
        using var log = new LoggingTests.Capture();
        await using var site = new AccountSite(log: log);
        using var browser = site.Browser();
        var raw = await Open(site, browser, Owner);
        const string endpoint = "https://push.example.test/private-test-key";
        await Subscribe(site, raw, endpoint);
        await using var db = site.Database();
        await db.Database.ExecuteSqlRawAsync("""
            CREATE TRIGGER PushUnavailable BEFORE DELETE ON PushSubscriptions
            BEGIN SELECT RAISE(ABORT, 'controlled cleanup failure'); END;
            """);
        using var response = await browser.PostAsync(SignOut, null);
        AssertSignedOut(response);
        Assert.Equal("signed-out", (await db.AccountSessions.SingleAsync()).EndReason);
        Assert.True(await db.PushSubscriptions.AnyAsync());
        Assert.Empty(await new AccountStore(db, site.Clock).ActivePush((await db.Accounts.SingleAsync()).Id, default));
        using var copy = site.Browser();
        copy.DefaultRequestHeaders.Add("Cookie", Session + raw);
        Assert.Equal(HttpStatusCode.Unauthorized, (await copy.GetAsync("/api/account")).StatusCode);
        await db.Database.ExecuteSqlRawAsync("DROP TRIGGER PushUnavailable");
        using var repeated = await copy.PostAsync(SignOut, null);
        AssertSignedOut(repeated);
        Assert.False(await db.PushSubscriptions.AnyAsync());
        var logged = string.Join("\n", log.Records.Select(r => r.Text + " " + string.Join(" ", r.Fields.Values) + " " + r.Exception));
        foreach (var value in new[] { raw, BrowserSession.Hash(raw), Owner.Subject, Owner.Email, Owner.Name, endpoint, PublicKey, Secret })
            Assert.DoesNotContain(value, logged, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task FailedRevocationKeepsTheSessionAndRollsBackCleanup()
    {
        await using var site = new AccountSite();
        using var browser = site.Browser();
        var raw = await Open(site, browser, Owner);
        await Subscribe(site, raw, "https://push.example.test/kept");
        await using var db = site.Database();
        await db.Database.ExecuteSqlRawAsync("""
            CREATE TRIGGER RevocationUnavailable BEFORE UPDATE OF EndedAt ON AccountSessions
            BEGIN SELECT RAISE(ABORT, 'controlled revocation failure'); END;
            """);
        using var failed = await browser.PostAsync(SignOut, null);
        Assert.Equal(HttpStatusCode.InternalServerError, failed.StatusCode);
        Assert.False(failed.Headers.Contains("Set-Cookie"));
        Assert.Equal(HttpStatusCode.OK, (await browser.GetAsync("/api/account")).StatusCode);
        Assert.True(await db.PushSubscriptions.AnyAsync());
    }

    [Fact]
    public async Task ReplacedExpiredAndDeletedSessionsLoseTheirSubscriptions()
    {
        await using var site = new AccountSite();
        using var shared = site.Browser();
        var raw = await Open(site, shared, Owner);
        await Subscribe(site, raw, "https://push.example.test/old");
        var replacement = await Open(site, shared, Other);
        await using var db = site.Database();
        Assert.False(await db.PushSubscriptions.AnyAsync());
        await Subscribe(site, replacement, "https://push.example.test/next");
        site.Clock.Advance(TimeSpan.FromDays(30));
        Assert.Equal(HttpStatusCode.Unauthorized, (await shared.GetAsync("/api/account")).StatusCode);
        Assert.False(await db.PushSubscriptions.AnyAsync());
        using var again = await shared.PostAsync(SignOut, null);
        AssertSignedOut(again);
        var latest = await Open(site, shared, Other);
        await Subscribe(site, latest, "https://push.example.test/deleted");
        var id = BrowserSession.Hash(latest);
        await db.AccountSessions.Where(x => x.Id == id).ExecuteDeleteAsync();
        Assert.False(await db.PushSubscriptions.AnyAsync());
    }

    [Fact]
    public async Task RefreshMovesTheEndpointWithoutLettingTheOldSessionRemoveIt()
    {
        await using var site = new AccountSite();
        using var first = site.Browser();
        using var second = site.Browser();
        var owner = await Open(site, first, Owner);
        var other = await Open(site, second, Other);
        const string endpoint = "https://push.example.test/moved";
        await Subscribe(site, owner, endpoint);
        await Subscribe(site, owner, endpoint);
        await using var db = site.Database();
        var store = new AccountStore(db, site.Clock);
        var refreshed = WebEncoders.Base64UrlEncode(new byte[16]);
        Assert.True(await store.SavePush(BrowserSession.Hash(other), endpoint, PublicKey, refreshed, default));
        using var response = await first.PostAsync(SignOut, null);
        AssertSignedOut(response);
        var row = await db.PushSubscriptions.AsNoTracking().SingleAsync();
        Assert.Equal((BrowserSession.Hash(other), refreshed), (row.SessionId, row.Auth));
        Assert.Empty(await store.ActivePush((await db.Accounts.SingleAsync(x => x.Subject == Owner.Subject)).Id, default));
        Assert.Single(await store.ActivePush((await db.Accounts.SingleAsync(x => x.Subject == Other.Subject)).Id, default));
    }

    [Fact]
    public async Task OnlyCurrentSessionsCanStoreOrUsePushSubscriptions()
    {
        await using var site = new AccountSite();
        using var browser = site.Browser();
        var raw = await Open(site, browser, Owner);
        await Subscribe(site, raw, "https://push.example.test/expired");
        await using var db = site.Database();
        var store = new AccountStore(db, site.Clock);
        var account = (await db.Accounts.SingleAsync()).Id;
        Assert.Single(await store.ActivePush(account, default));
        var session = BrowserSession.Hash(raw);
        Task<bool> Save(string id) => store.SavePush(id, "https://push.example.test/next", PublicKey, Secret, default);
        site.Clock.Advance(TimeSpan.FromDays(30));
        // No request has touched the expired session yet.
        Assert.Empty(await store.ActivePush(account, default));
        Assert.False(await Save(session));
        using var expired = await browser.PostAsync(SignOut, null);
        AssertSignedOut(expired);
        Assert.False(await Save(session));
        Assert.False(await Save(BrowserSession.Hash("unknown")));
        Assert.Equal("expired", (await db.AccountSessions.SingleAsync()).EndReason);
        Assert.False(await db.PushSubscriptions.AnyAsync());
    }

    [Fact]
    public async Task HouseholdDeletionForgetsOnlyThatHouseholdsSubscriptions()
    {
        await using var site = new AccountSite();
        using var home = site.Browser();
        using var phone = site.Browser();
        using var other = site.Browser();
        var mine = await Open(site, home, Owner);
        await Subscribe(site, mine, "https://push.example.test/home");
        await Subscribe(site, await Open(site, phone, Owner), "https://push.example.test/phone");
        await Subscribe(site, await Open(site, other, Other), "https://push.example.test/kept");
        (await phone.DeleteAsync("/api/household")).EnsureSuccessStatusCode();
        await using var db = site.Database();
        Assert.Equal("https://push.example.test/kept", (await db.PushSubscriptions.SingleAsync()).Endpoint);
        Assert.False(await new AccountStore(db, site.Clock).SavePush(BrowserSession.Hash(mine),
            "https://push.example.test/late", PublicKey, Secret, default));
        Assert.Equal(HttpStatusCode.OK, (await home.GetAsync("/api/account")).StatusCode);
    }

    [Fact]
    public async Task AnAccountsEleventhEndpointRetiresItsOldest()
    {
        await using var site = new AccountSite();
        using var home = site.Browser();
        using var phone = site.Browser();
        var first = await Open(site, home, Owner);
        var second = await Open(site, phone, Owner);
        for (var i = 0; i <= 10; i++)
        {
            await Subscribe(site, i % 2 == 0 ? first : second, $"https://push.example.test/{i}");
            site.Clock.Advance(TimeSpan.FromSeconds(1));
        }
        await using var db = site.Database();
        Assert.Equal(10, await db.PushSubscriptions.CountAsync());
        Assert.False(await db.PushSubscriptions.AnyAsync(x => x.Endpoint == "https://push.example.test/0"));
    }

    [Fact]
    public async Task MalformedSubscriptionsNeverReachStorage()
    {
        await using var site = new AccountSite();
        using var browser = site.Browser();
        var session = BrowserSession.Hash(await Open(site, browser, Owner));
        await using var db = site.Database();
        var store = new AccountStore(db, site.Clock);
        const string valid = "https://push.example.test/token";
        foreach (var (endpoint, key, auth) in new[]
        {
            ("http://push.example.test/token", PublicKey, Secret), (valid.PadRight(513, 'a'), PublicKey, Secret),
            (valid, PublicKey[..^1], Secret), (valid, PublicKey, Secret[..^1]), (valid, PublicKey, new string('!', 22)),
        })
            await Assert.ThrowsAsync<ArgumentException>(() => store.SavePush(session, endpoint, key, auth, default));
        Assert.False(await db.PushSubscriptions.AnyAsync());
    }

    [Fact]
    public async Task OnlyAnEmptySameOriginPostCanSignOut()
    {
        await using var site = new AccountSite();
        using var browser = site.Browser();
        var raw = await Open(site, browser, Owner);
        await Subscribe(site, raw, "https://push.example.test/local");
        foreach (var (header, value) in new[] { ("Origin", "https://unrelated.example.test"), ("Sec-Fetch-Site", "cross-site") })
        {
            using var request = new HttpRequestMessage(HttpMethod.Post, SignOut);
            request.Headers.Add(header, value);
            using var refused = await browser.SendAsync(request);
            Assert.Equal(HttpStatusCode.Forbidden, refused.StatusCode);
        }
        using var body = await browser.PostAsJsonAsync(SignOut, new { session = "ignored" });
        Assert.Equal(HttpStatusCode.RequestEntityTooLarge, body.StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await browser.GetAsync("/api/account")).StatusCode);
        await using var db = site.Database();
        Assert.True(await db.PushSubscriptions.AnyAsync());
    }

    [Fact]
    public async Task SigningOutWhenRenewalIsDueOnlyClearsTheAccountCookies()
    {
        await using var site = new AccountSite();
        using var browser = site.Browser();
        await site.SignIn(browser, Owner, "sign-up");
        site.Clock.Advance(TimeSpan.FromMinutes(5));
        using var response = await browser.PostAsync(SignOut, null);
        AssertSignedOut(response);
        Assert.Equal(HttpStatusCode.Unauthorized, (await browser.GetAsync("/api/account")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await browser.GetAsync("/api/household")).StatusCode);
    }

    [Fact]
    public async Task AFailedProfileReadDoesNotPreventSignOut()
    {
        await using var site = new AccountSite();
        using var browser = site.Browser();
        await site.SignIn(browser, Owner, "sign-up");
        await using var db = site.Database();
        // The profile query is unavailable but the browser can still revoke its own session.
        await db.Database.ExecuteSqlRawAsync("ALTER TABLE Accounts RENAME TO UnavailableAccounts");
        using var failed = await browser.GetAsync("/api/account");
        Assert.Equal(HttpStatusCode.InternalServerError, failed.StatusCode);
        using var response = await browser.PostAsync(SignOut, null);
        AssertSignedOut(response);
        await db.Database.ExecuteSqlRawAsync("ALTER TABLE UnavailableAccounts RENAME TO Accounts");
        Assert.Equal("signed-out", (await db.AccountSessions.SingleAsync()).EndReason);
        Assert.Equal(HttpStatusCode.OK, (await browser.GetAsync("/api/household")).StatusCode);
    }

    private static void AssertSignedOut(HttpResponseMessage response)
    {
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.True(response.Headers.CacheControl?.NoStore);
        var cookies = response.Headers.GetValues("Set-Cookie").ToArray();
        Assert.Equal(2, cookies.Length);
        foreach (var name in new[] { "__Host-oggio-session", "__Host-oggio-account" })
        {
            var cookie = Assert.Single(cookies, value => value.StartsWith(name + "=;", StringComparison.Ordinal));
            Assert.Contains("max-age=0", cookie, StringComparison.OrdinalIgnoreCase);
        }
    }
}
