// Acceptance Test
// Traces to: L2-094, L2-154, L2-158, L2-160, L2-162, L2-171, L2-172, L2-176, L2-198, L2-200
// Description: A signed-in browser's session cookie and its expiry, how a household and an account meet, the account endpoint, and signing out on the server.
using System.Net;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Oggio.Infrastructure;
namespace Oggio.Tests;

public sealed class AccountSessionTests
{
    private static readonly GooglePerson Maya = new("google-subject-1", "maya.rossi@gmail.com");
    private static readonly string[] CookieAttributes = ["httponly", "secure", "samesite=lax", "path=/"];

    private static string Hash(string raw) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(raw)));

    private static string? Cookie(HttpResponseMessage response, string name) =>
        response.Headers.TryGetValues("Set-Cookie", out var cookies) ? cookies.SingleOrDefault(cookie => cookie.StartsWith(name + "=", StringComparison.Ordinal)) : null;

    private static string Value(string cookie) => cookie.Split(';')[0].Split('=', 2)[1];

    private static async Task<string?> Name(HttpClient browser)
    {
        using var response = await browser.GetAsync("/api/household");
        if (response.StatusCode == HttpStatusCode.Unauthorized) return null;
        var steps = (await response.EnsureSuccessStatusCode().Content.ReadFromJsonAsync<JsonElement>()).GetProperty("steps");
        var values = steps[0].GetProperty("values");
        return values.ValueKind == JsonValueKind.Array ? values[0].GetString() : "";
    }

    private static async Task Answer(HttpClient browser, string name) =>
        (await browser.PutAsJsonAsync("/api/steps/about", new { name, home = "solo" })).EnsureSuccessStatusCode();

    [Fact]
    public async Task TheSessionCookieIsHostOnlyHttpOnlySecureAndOnlyItsHashIsStored()
    {
        await using var site = new AccountSite();
        using var browser = site.Browser(agent: "Mozilla/5.0 (Macintosh; Intel Mac OS X 10_15_7) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/140.0.0.0 Safari/537.36");
        using var response = await site.Return(browser, Maya, "sign-up");
        var cookie = Cookie(response, "__Host-oggio-session")!;
        Assert.Matches("^__Host-oggio-session=[0-9A-F]{64};", cookie);
        var attributes = cookie.ToLowerInvariant().Split(';').Skip(1).Select(part => part.Trim()).ToArray();
        foreach (var attribute in CookieAttributes.Append("max-age=2592000")) Assert.Contains(attribute, attributes);
        Assert.DoesNotContain(attributes, attribute => attribute.StartsWith("domain", StringComparison.Ordinal));
        // The attempt's cookie has done its work.
        Assert.Contains("max-age=0", Cookie(response, "__Host-oggio-auth")!, StringComparison.OrdinalIgnoreCase);
        // L2-180: a second cookie only tells the app's scripts to ask who is signed in. It holds no secret.
        var hint = Cookie(response, "__Host-oggio-account")!.ToLowerInvariant().Split(';').Select(part => part.Trim()).ToArray();
        Assert.Equal("__host-oggio-account=1", hint[0]);
        foreach (var attribute in new[] { "secure", "samesite=lax", "path=/", "max-age=2592000" }) Assert.Contains(attribute, hint);
        Assert.DoesNotContain("httponly", hint);
        await using var db = site.Database();
        var session = await db.AccountSessions.SingleAsync();
        Assert.Equal(Hash(Value(cookie)), session.Id);
        Assert.Equal((site.Clock.GetUtcNow(), site.Clock.GetUtcNow()), (session.SignedInAt, session.LastActiveAt));
        Assert.Null(session.EndedAt);
        // L2-198: the device is named by browser and system, and the raw string is not kept.
        Assert.Equal("Chrome on Mac", session.Device);
        var stored = await site.StoredBytes();
        foreach (var secret in new[] { Value(cookie), "AppleWebKit" }) Assert.Equal(-1, stored.AsSpan().IndexOf(Encoding.UTF8.GetBytes(secret)));
    }

    [Theory]
    [InlineData("Mozilla/5.0 (Macintosh; Intel Mac OS X 10_15_7) AppleWebKit/605.1.15 (KHTML, like Gecko) Version/18.0 Safari/605.1.15", "Safari on Mac")]
    [InlineData("Mozilla/5.0 (iPhone; CPU iPhone OS 18_0 like Mac OS X) AppleWebKit/605.1.15 (KHTML, like Gecko) Version/18.0 Mobile/15E148 Safari/604.1", "Safari on iPhone")]
    [InlineData("Mozilla/5.0 (iPhone; CPU iPhone OS 18_0 like Mac OS X) AppleWebKit/605.1.15 (KHTML, like Gecko) Mobile/15E148", "Safari on iPhone")]
    [InlineData("Mozilla/5.0 (iPad; CPU OS 18_0 like Mac OS X) AppleWebKit/605.1.15 (KHTML, like Gecko) CriOS/140.0.0.0 Mobile/15E148 Safari/604.1", "Chrome on iPad")]
    [InlineData("Mozilla/5.0 (Linux; Android 15; Pixel 9) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/140.0.0.0 Mobile Safari/537.36", "Chrome on Android")]
    [InlineData("Mozilla/5.0 (Linux; Android 15; SM-S921B) AppleWebKit/537.36 (KHTML, like Gecko) SamsungBrowser/27.0 Chrome/125.0.0.0 Mobile Safari/537.36", "Samsung Internet on Android")]
    [InlineData("Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/140.0.0.0 Safari/537.36 Edg/140.0.0.0", "Edge on Windows")]
    [InlineData("Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/140.0.0.0 Safari/537.36 OPR/120.0.0.0", "Opera on Windows")]
    [InlineData("Mozilla/5.0 (X11; Linux x86_64; rv:140.0) Gecko/20100101 Firefox/140.0", "Firefox on Linux")]
    [InlineData("Mozilla/5.0 (X11; CrOS x86_64 16000.0.0) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/140.0.0.0 Safari/537.36", "Chrome on ChromeOS")]
    [InlineData("Mozilla/5.0 (PlayStation 5) Chrome/140.0.0.0", "Chrome")]
    [InlineData("curl/8.9.1 (Windows NT 10.0)", "Browser on Windows")]
    [InlineData("curl/8.9.1", "Unknown device")]
    public async Task ADeviceIsNamedByItsBrowserAndSystem(string agent, string name)
    {
        await using var site = new AccountSite();
        using var browser = site.Browser(agent: agent);
        await site.SignIn(browser, Maya, "sign-up");
        await using var db = site.Database();
        Assert.Equal(name, (await db.AccountSessions.SingleAsync()).Device);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task SigningInAgainReplacesTheSessionSoItsValueIsNeverReused(bool switchAccount)
    {
        await using var site = new AccountSite();
        using var browser = site.Browser();
        using var other = site.Browser();
        var person = switchAccount ? new GooglePerson("another-subject", "rae@example.test") : Maya;
        await site.SignIn(other, person, "sign-up");
        using var first = await site.Return(browser, Maya, "sign-up");
        using var second = await site.Return(browser, person);
        var (old, current) = (Value(Cookie(first, "__Host-oggio-session")!), Value(Cookie(second, "__Host-oggio-session")!));
        Assert.NotEqual(old, current);
        using var copy = site.CreateClient(new() { BaseAddress = new Uri(AccountSite.Origin), HandleCookies = false });
        copy.DefaultRequestHeaders.Add("Cookie", "__Host-oggio-session=" + old);
        Assert.Equal(HttpStatusCode.Unauthorized, (await copy.GetAsync("/api/account")).StatusCode);
        foreach (var device in new[] { browser, other })
            Assert.Equal(person.Email, (await device.GetFromJsonAsync<JsonElement>("/api/account")).GetProperty("email").GetString());
        await using var db = site.Database();
        Assert.Equal("replaced", (await db.AccountSessions.SingleAsync(x => x.Id == Hash(old))).EndReason);
    }

    [Fact]
    public async Task TheAccountEndpointSaysOnlyWhoIsSignedIn()
    {
        await using var site = new AccountSite();
        using var browser = site.Browser();
        await site.SignIn(browser, Maya, "sign-up");
        using var response = await browser.GetAsync("/api/account?id=" + Guid.NewGuid());
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("no-store", response.Headers.CacheControl?.ToString());
        Assert.Equal(["Cookie"], response.Headers.Vary);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(["createdAt", "email", "name", "pictureUrl"], body.EnumerateObject().Select(property => property.Name).Order());
        Assert.Equal("Maya Rossi", body.GetProperty("name").GetString());
        Assert.Equal("maya.rossi@gmail.com", body.GetProperty("email").GetString());
        Assert.Equal(Maya.Picture, body.GetProperty("pictureUrl").GetString());
        Assert.Equal(site.Clock.GetUtcNow(), body.GetProperty("createdAt").GetDateTimeOffset());
        Assert.DoesNotContain(Maya.Subject, await response.Content.ReadAsStringAsync(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task AnUnknownSessionIsSignedOutAndTheHouseholdStillOpens()
    {
        await using var site = new AccountSite();
        using var browser = site.Browser();
        (await browser.PostAsync("/api/household", null)).EnsureSuccessStatusCode();
        await Answer(browser, "Ada");
        using var anonymous = await browser.GetAsync("/api/account");
        Assert.Equal(HttpStatusCode.Unauthorized, anonymous.StatusCode);
        Assert.Equal("application/problem+json", anonymous.Content.Headers.ContentType?.MediaType);
        Assert.False(anonymous.Headers.Contains("Set-Cookie"));
        using var unknown = new HttpRequestMessage(HttpMethod.Get, "/api/account");
        unknown.Headers.Add("Cookie", "__Host-oggio-session=" + new string('A', 64));
        using var refused = await browser.SendAsync(unknown);
        Assert.Equal(HttpStatusCode.Unauthorized, refused.StatusCode);
        Assert.False(refused.Headers.Contains("Set-Cookie"));
        Assert.Equal("Ada", await Name(browser));
    }

    [Fact]
    public async Task ASessionEndsAfterThirtyIdleDaysAndUsingItRenewsThemForUpToNinetyDays()
    {
        await using var site = new AccountSite();
        using var browser = site.Browser();
        await site.SignIn(browser, Maya, "sign-up");
        // Within five minutes of the last write nothing is renewed.
        site.Clock.Advance(TimeSpan.FromMinutes(4));
        using (var soon = await browser.GetAsync("/api/account")) Assert.Null(Cookie(soon, "__Host-oggio-session"));
        for (var day = 29; day < 90; day += 29)
        {
            site.Clock.Advance(TimeSpan.FromDays(29));
            using var used = await browser.GetAsync("/api/account");
            Assert.Equal(HttpStatusCode.OK, used.StatusCode);
            Assert.Contains("max-age=2592000", Cookie(used, "__Host-oggio-session")!, StringComparison.OrdinalIgnoreCase);
            Assert.Contains("max-age=2592000", Cookie(used, "__Host-oggio-account")!, StringComparison.OrdinalIgnoreCase);
        }
        // 90 days after sign-in the visitor signs in again, however recently the session was used.
        site.Clock.Advance(TimeSpan.FromDays(3));
        Assert.Equal(HttpStatusCode.Unauthorized, (await browser.GetAsync("/api/account")).StatusCode);
        await using (var db = site.Database()) Assert.Equal("expired", (await db.AccountSessions.SingleAsync()).EndReason);

        using var idle = site.Browser();
        await site.SignIn(idle, Maya);
        site.Clock.Advance(TimeSpan.FromDays(30));
        Assert.Equal(HttpStatusCode.Unauthorized, (await idle.GetAsync("/api/account")).StatusCode);
        // L2-162: the household cookie is unaffected.
        Assert.Equal(HttpStatusCode.OK, (await idle.GetAsync("/api/household")).StatusCode);
    }

    [Fact]
    public async Task AnEleventhDeviceEndsTheOneUsedLeastRecently()
    {
        await using var site = new AccountSite();
        var browsers = new List<HttpClient>();
        try
        {
            for (var i = 0; i < 11; i++)
            {
                browsers.Add(site.Browser());
                await site.SignIn(browsers[i], Maya, i == 0 ? "sign-up" : "sign-in");
                site.Clock.Advance(TimeSpan.FromSeconds(10));
            }
            Assert.Equal(HttpStatusCode.Unauthorized, (await browsers[0].GetAsync("/api/account")).StatusCode);
            foreach (var browser in browsers.Skip(1)) Assert.Equal(HttpStatusCode.OK, (await browser.GetAsync("/api/account")).StatusCode);
            await using var db = site.Database();
            Assert.Equal(10, await db.AccountSessions.CountAsync(x => x.EndedAt == null));
            Assert.Equal("replaced", (await db.AccountSessions.SingleAsync(x => x.EndedAt != null)).EndReason);
        }
        finally { browsers.ForEach(browser => browser.Dispose()); }
    }

    [Fact]
    public async Task SigningUpKeepsTheBrowsersHouseholdItsAnswersAndItsCookie()
    {
        await using var site = new AccountSite();
        using var browser = site.Browser();
        using var opened = await browser.PostAsync("/api/household", null);
        var household = Hash(Value(Cookie(opened, "__Host-oggio")!));
        await Answer(browser, "Ada");
        using var response = await site.Return(browser, Maya, "sign-up");
        // Setup resumes where it stopped, and no new household cookie is issued.
        Assert.Equal("/setup/faith", response.Headers.Location?.OriginalString);
        Assert.Null(Cookie(response, "__Host-oggio"));
        Assert.Equal("Ada", await Name(browser));
        await using var db = site.Database();
        Assert.Equal(household, (await db.Accounts.SingleAsync()).HouseholdId);
        Assert.Equal(household, (await db.Families.SingleAsync()).Id);
        Assert.Equal(0, await db.HouseholdKeys.CountAsync());
    }

    [Fact]
    public async Task TheAccountsHouseholdWinsAndTheBrowsersOwnIsLeftAloneUntilSignOut()
    {
        await using var site = new AccountSite();
        using var home = site.Browser();
        await site.SignIn(home, Maya, "sign-up");
        await Answer(home, "Maya");
        using var other = site.Browser();
        (await other.PostAsync("/api/household", null)).EnsureSuccessStatusCode();
        await Answer(other, "Ben");
        using var response = await site.Return(other, Maya);
        Assert.Null(Cookie(response, "__Host-oggio"));
        Assert.Equal("Maya", await Name(other));
        // A write while signed in goes to the account's household.
        await Answer(other, "Mia");
        Assert.Equal("Mia", await Name(home));
        (await other.PostAsync("/api/auth/sign-out", null)).EnsureSuccessStatusCode();
        // L2-160: the browser's own household was neither merged nor removed.
        Assert.Equal("Ben", await Name(other));
        await using var db = site.Database();
        Assert.Equal(2, await db.Families.CountAsync());
    }

    [Fact]
    public async Task ABrowserWithNoHouseholdReceivesACookieThatStillOpensItAfterSigningOut()
    {
        await using var site = new AccountSite();
        using var home = site.Browser();
        await site.SignIn(home, Maya, "sign-up");
        await Answer(home, "Maya");
        using var phone = site.Browser();
        using var response = await site.Return(phone, Maya);
        var cookie = Cookie(response, "__Host-oggio")!;
        Assert.Matches("^__Host-oggio=[0-9a-f]{64};", cookie);
        var attributes = cookie.ToLowerInvariant().Split(';').Skip(1).Select(part => part.Trim()).ToArray();
        foreach (var attribute in CookieAttributes.Append("max-age=31536000")) Assert.Contains(attribute, attributes);
        Assert.Equal("Maya", await Name(phone));
        await using (var db = site.Database())
        {
            // The lent cookie is stored as its hash, like every other secret.
            Assert.Equal(Hash(Value(cookie)), (await db.HouseholdKeys.SingleAsync()).Id);
            Assert.Equal(1, await db.Families.CountAsync());
        }
        foreach (var browser in new[] { phone, home })
        {
            Assert.Equal(HttpStatusCode.NoContent, (await browser.PostAsync("/api/auth/sign-out", null)).StatusCode);
            Assert.Equal(HttpStatusCode.Unauthorized, (await browser.GetAsync("/api/account")).StatusCode);
            // L2-171: signing out never locks a family out of this browser.
            Assert.Equal("Maya", await Name(browser));
        }
        // Signed out, the phone still writes to the same household.
        await Answer(phone, "Mia");
        Assert.Equal("Mia", await Name(home));
    }

    [Fact]
    public async Task DeletingTheHouseholdKeepsTheAccountAndANewHouseholdJoinsIt()
    {
        await using var site = new AccountSite();
        using var home = site.Browser();
        await site.SignIn(home, Maya, "sign-up");
        using var phone = site.Browser();
        await site.SignIn(phone, Maya);
        Assert.Equal(HttpStatusCode.NoContent, (await home.DeleteAsync("/api/household")).StatusCode);
        // L2-160: the account stays, signed in, with no household.
        Assert.Equal(HttpStatusCode.OK, (await home.GetAsync("/api/account")).StatusCode);
        foreach (var browser in new[] { home, phone }) Assert.Null(await Name(browser));
        await using (var db = site.Database())
        {
            Assert.Null((await db.Accounts.SingleAsync()).HouseholdId);
            Assert.Equal(0, await db.Families.CountAsync());
            Assert.Equal(0, await db.HouseholdKeys.CountAsync());
        }
        // Starting again while signed in attaches the new household to the account.
        (await home.PostAsync("/api/household", null)).EnsureSuccessStatusCode();
        await Answer(home, "Maya");
        Assert.Equal("Maya", await Name(phone));
        using var laptop = site.Browser();
        await site.SignIn(laptop, Maya);
        Assert.Equal("Maya", await Name(laptop));
    }

    [Fact]
    public async Task TwoSignedInBrowsersShareOneRowSoTheFirstOfTwoSavesIsKept()
    {
        await using var site = new AccountSite();
        using var home = site.Browser();
        await site.SignIn(home, Maya, "sign-up");
        using var phone = site.Browser();
        await site.SignIn(phone, Maya);
        string id;
        await using (var db = site.Database()) id = (await db.Accounts.SingleAsync()).HouseholdId!;
        await using var tabOne = site.Database();
        await using var tabTwo = site.Database();
        var (one, two) = (new Households(tabOne), new Households(tabTwo));
        var first = await one.Find(id, default) ?? throw new InvalidOperationException();
        var second = await two.Find(id, default) ?? throw new InvalidOperationException();
        await one.Save(id, first with { Answers = new(first.Answers) { ["name"] = ["Maya"] } }, default);
        await Assert.ThrowsAsync<DbUpdateConcurrencyException>(() =>
            two.Save(id, second with { Answers = new(second.Answers) { ["name"] = ["Other"] } }, default));
        Assert.Equal("Maya", await Name(phone));
    }

    [Fact]
    public async Task SigningOutEndsTheSessionAtOnceAndClearsTheCookie()
    {
        await using var site = new AccountSite();
        using var browser = site.Browser();
        using var signedIn = await site.Return(browser, Maya, "sign-up");
        var session = Value(Cookie(signedIn, "__Host-oggio-session")!);
        using var other = site.Browser();
        await site.SignIn(other, Maya);
        using var response = await browser.PostAsync("/api/auth/sign-out", null);
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal("no-store", response.Headers.CacheControl?.ToString());
        var cleared = Cookie(response, "__Host-oggio-session")!.ToLowerInvariant().Split(';').Select(part => part.Trim()).ToArray();
        Assert.Equal("__host-oggio-session=", cleared[0]);
        foreach (var attribute in CookieAttributes.Append("max-age=0")) Assert.Contains(attribute, cleared);
        Assert.StartsWith("__Host-oggio-account=; ", Cookie(response, "__Host-oggio-account"), StringComparison.Ordinal);
        Assert.Contains("max-age=0", Cookie(response, "__Host-oggio-account")!, StringComparison.OrdinalIgnoreCase);
        // A copy of the cookie stops working at once.
        using var copy = site.CreateClient(new() { BaseAddress = new Uri(AccountSite.Origin), HandleCookies = false });
        copy.DefaultRequestHeaders.Add("Cookie", "__Host-oggio-session=" + session);
        Assert.Equal(HttpStatusCode.Unauthorized, (await copy.GetAsync("/api/account")).StatusCode);
        await using (var db = site.Database())
        {
            var ended = await db.AccountSessions.SingleAsync(x => x.Id == Hash(session));
            Assert.Equal((site.Clock.GetUtcNow(), "signed-out"), (ended.EndedAt, ended.EndReason));
        }
        // Signing out twice, or with an unknown session, is harmless and clears the cookie again.
        foreach (var client in new[] { browser, copy })
        {
            using var again = await client.PostAsync("/api/auth/sign-out", null);
            Assert.Equal(HttpStatusCode.NoContent, again.StatusCode);
            Assert.Contains("max-age=0", Cookie(again, "__Host-oggio-session")!, StringComparison.OrdinalIgnoreCase);
        }
        // L2-171: the other browser stays signed in.
        Assert.Equal(HttpStatusCode.OK, (await other.GetAsync("/api/account")).StatusCode);
    }

    [Fact]
    public async Task SignOutAndSignInStartArePostsFromTheAppsOwnPages()
    {
        await using var site = new AccountSite();
        using var browser = site.Browser();
        await site.SignIn(browser, Maya, "sign-up");
        var paths = new[] { "/api/auth/sign-out", "/api/auth/google/start", "/api/auth/pending/accept", "/api/auth/pending/discard" };
        // A GET does nothing. Every cross-site write is refused before routing.
        foreach (var path in paths)
            Assert.Contains((await browser.GetAsync(path)).StatusCode, new[] { HttpStatusCode.NotFound, HttpStatusCode.MethodNotAllowed });
        foreach (var (header, value) in new[] { ("Origin", "https://evil.example"), ("Sec-Fetch-Site", "cross-site") })
        {
            foreach (var method in new[] { HttpMethod.Post, HttpMethod.Put, HttpMethod.Delete })
            foreach (var path in paths)
            {
                using var request = new HttpRequestMessage(method, path) { Content = JsonContent.Create(new { mode = "sign-in" }) };
                request.Headers.Add(header, value);
                using var response = await browser.SendAsync(request);
                Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
            }
        }
        Assert.Equal(HttpStatusCode.OK, (await browser.GetAsync("/api/account")).StatusCode);
        using var own = new HttpRequestMessage(HttpMethod.Post, "/api/auth/sign-out");
        own.Headers.Add("Origin", AccountSite.Origin);
        own.Headers.Add("Sec-Fetch-Site", "same-origin");
        Assert.Equal(HttpStatusCode.NoContent, (await browser.SendAsync(own)).StatusCode);
    }

    [Fact]
    public async Task TheThirtyFirstSignOutInAMinuteIsRefused()
    {
        await using var site = new AccountSite();
        using var browser = site.Browser();
        for (var i = 0; i < 30; i++) Assert.Equal(HttpStatusCode.NoContent, (await browser.PostAsync("/api/auth/sign-out", null)).StatusCode);
        using var refused = await browser.PostAsync("/api/auth/sign-out", null);
        Assert.Equal(HttpStatusCode.TooManyRequests, refused.StatusCode);
        Assert.NotNull(refused.Headers.RetryAfter);
    }

    [Fact]
    public async Task EveryAccountAnswerIsNeverStored()
    {
        await using var site = new AccountSite();
        using var browser = site.Browser();
        var sent = await AccountSite.Start(browser, "sign-up");
        site.Google.Answer(Maya, sent["nonce"]);
        using var returned = await browser.GetAsync("/auth/google/callback?code=one-time-code&state=" + sent["state"]);
        Assert.Equal("no-store", returned.Headers.CacheControl?.ToString());
        foreach (var path in new[] { "/api/auth/state", "/api/account" })
        {
            using var response = await browser.GetAsync(path);
            Assert.Equal("no-store", response.Headers.CacheControl?.ToString());
        }
        using var started = await browser.PostAsJsonAsync("/api/auth/google/start", new { mode = "sign-in" });
        Assert.Equal("no-store", started.Headers.CacheControl?.ToString());
        foreach (var path in new[] { "/api/auth/pending/accept", "/api/auth/pending/discard", "/api/auth/sign-out" })
        {
            using var response = await browser.PostAsync(path, null);
            Assert.Equal("no-store", response.Headers.CacheControl?.ToString());
        }
    }

    [Fact]
    public async Task SignOutsAndStoppedSignInsAreLoggedWithoutNamingAnyone()
    {
        using var log = new LoggingTests.Capture();
        await using var site = new AccountSite(log: log);
        using var browser = site.Browser();
        // L2-158: three ways a return from Google stops, and a choice whose identity has gone.
        var forged = await AccountSite.Start(browser, "sign-up");
        site.Google.Answer(Maya, forged["nonce"]);
        site.Google.Forged = true;
        var address = "/auth/google/callback?code=one-time-code&state=" + forged["state"];
        using (await browser.GetAsync(address)) { }
        using (await browser.GetAsync(address)) { }
        site.Google.Forged = false;
        var refused = await AccountSite.Start(browser, "sign-up");
        using (await browser.GetAsync("/auth/google/callback?error=server_error&state=" + refused["state"])) { }
        using (await browser.PostAsync("/api/auth/pending/accept", null)) { }
        // Closing the Google window is the visitor's choice and not a failure, so it is not logged.
        var closed = await AccountSite.Start(browser, "sign-up");
        using (await browser.GetAsync("/auth/google/callback?error=access_denied&state=" + closed["state"])) { }
        Assert.Equal(["exchange", "attempt", "answer", "held"],
            log.Records.Where(x => x.Fields.ContainsKey("Check")).Select(x => x.Fields["Check"]));

        // L2-172: a sign-out, the same cookie again, and a browser that was never signed in.
        using var signedIn = await site.Return(browser, Maya, "sign-up");
        var session = Value(Cookie(signedIn, "__Host-oggio-session")!);
        using var copy = site.CreateClient(new() { BaseAddress = new Uri(AccountSite.Origin), HandleCookies = false });
        copy.DefaultRequestHeaders.Add("Cookie", "__Host-oggio-session=" + session);
        using (await browser.PostAsync("/api/auth/sign-out", null)) { }
        using (var twice = await copy.PostAsync("/api/auth/sign-out", null))
        {
            // Signing out twice is harmless: the same answer, and the cookie is cleared again.
            Assert.Equal(HttpStatusCode.NoContent, twice.StatusCode);
            Assert.StartsWith("__Host-oggio-session=;", Cookie(twice, "__Host-oggio-session"), StringComparison.Ordinal);
        }
        using var stranger = site.Browser();
        using (await stranger.PostAsync("/api/auth/sign-out", null)) { }
        var outs = log.Records.Where(x => x.Fields.ContainsKey("Result")).ToArray();
        Assert.Equal(["ended", "none", "none"], outs.Select(x => x.Fields["Result"]));
        var salted = Assert.IsType<string>(outs[0].Fields["Session"]);
        Assert.Matches("^[0-9A-F]{16}$", salted);
        Assert.NotEqual(Hash(session)[..16], salted);
        // One session reads the same in both of its records. A browser with no session reads "none".
        Assert.Equal([salted, salted, "none"], outs.Select(x => x.Fields["Session"]));
        Assert.All(outs, x => Assert.Equal(["Result", "Session"], x.Fields.Keys.Order()));

        // L2-094: no record names the person, the session, or anything Google or the browser sent.
        var secrets = new[] { Maya.Email, Maya.Name, Maya.Subject, "one-time-code", session, Hash(session), forged["state"], forged["nonce"] };
        foreach (var record in log.Records)
            foreach (var secret in secrets)
                Assert.DoesNotContain(secret, record.Text + " " + string.Join(" ", record.Fields.Values) + " " + record.Exception, StringComparison.OrdinalIgnoreCase);
        Assert.NotEmpty(log.Spans);
        foreach (var span in log.Spans)
        {
            var fields = span.TagObjects.Concat(span.Events.SelectMany(item => item.Tags));
            var text = string.Join("\n", fields.Select(field => $"{field.Key}={field.Value}"));
            foreach (var secret in secrets) Assert.DoesNotContain(secret, text, StringComparison.OrdinalIgnoreCase);
        }
    }
}
