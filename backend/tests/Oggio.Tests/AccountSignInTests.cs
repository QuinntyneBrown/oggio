// Acceptance Test
// Traces to: L2-153, L2-154, L2-156, L2-157, L2-158, L2-160, L2-161, L2-163, L2-164, L2-165, L2-168, L2-181
// Description: Sign up and sign in with Google through the real code flow: the request sent to Google, the checks on its answer, the no-account choice, the return address, the rate limits and what is stored.
using System.Net;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Oggio.Api.Accounts;
using Xunit.Abstractions;
namespace Oggio.Tests;

public sealed class AccountSignInTests(ITestOutputHelper output)
{
    private static readonly GooglePerson Maya = new("google-subject-1", "maya.rossi@gmail.com");

    [Fact]
    public async Task StartingSendsTheBrowserToGoogleWithACodeRequestPkceStateAndNonce()
    {
        await using var site = new AccountSite();
        using var browser = site.Browser();
        using var response = await browser.PostAsJsonAsync("/api/auth/google/start", new { mode = "sign-in" });
        var url = new Uri((await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("url").GetString()!);
        var sent = QueryHelpers.ParseQuery(url.Query);
        Assert.Equal("https://accounts.google.com/o/oauth2/v2/auth", url.GetLeftPart(UriPartial.Path));
        Assert.Equal(["client_id", "code_challenge", "code_challenge_method", "nonce", "redirect_uri", "response_type", "scope", "state"],
            sent.Keys.Order());
        Assert.Equal("code", sent["response_type"]);
        Assert.Equal("openid email profile", sent["scope"]);
        Assert.Equal(AccountSite.ClientId, sent["client_id"]);
        Assert.Equal("https://localhost/auth/google/callback", sent["redirect_uri"]);
        Assert.Equal("S256", sent["code_challenge_method"]);
        // 32 random bytes each, which is more than the 128 bits the state needs.
        foreach (var name in new[] { "state", "nonce" }) Assert.Equal(32, WebEncoders.Base64UrlDecode(sent[name]!).Length);
        Assert.Equal("no-store", response.Headers.CacheControl?.ToString());
        var cookie = Assert.Single(response.Headers.GetValues("Set-Cookie"));
        Assert.Matches("^__Host-oggio-auth=[0-9A-F]{64};", cookie);
        var attributes = cookie.ToLowerInvariant().Split(';').Skip(1).Select(part => part.Trim()).ToArray();
        foreach (var attribute in new[] { "httponly", "secure", "samesite=lax", "path=/", "max-age=600" }) Assert.Contains(attribute, attributes);
        Assert.DoesNotContain(attributes, attribute => attribute.StartsWith("domain", StringComparison.Ordinal));
    }

    [Fact]
    public async Task EachAttemptHasItsOwnStateNonceAndChallenge()
    {
        await using var site = new AccountSite();
        using var browser = site.Browser();
        var first = await AccountSite.Start(browser);
        var second = await AccountSite.Start(browser);
        foreach (var name in new[] { "state", "nonce", "code_challenge" }) Assert.NotEqual(first[name], second[name]);
    }

    [Fact]
    public async Task ProductionAlwaysNamesTheRegisteredPublicAddress()
    {
        await using var site = new AccountSite(environment: "Production");
        using var browser = site.Browser("http://www.oggio.ca:8080");
        Assert.Equal("https://oggio.ca/auth/google/callback", (await AccountSite.Start(browser))["redirect_uri"]);
    }

    [Fact]
    public async Task TheReturnExchangesTheCodeWithThePkceVerifierAndKeepsNoToken()
    {
        await using var site = new AccountSite();
        using var browser = site.Browser();
        var sent = await AccountSite.Start(browser, "sign-up");
        site.Google.Answer(Maya, sent["nonce"]);
        using var response = await browser.GetAsync("/auth/google/callback?code=one-time-code&state=" + sent["state"]);
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal("no-store", response.Headers.CacheControl?.ToString());
        var form = Assert.Single(site.Google.Exchanges);
        Assert.Equal("authorization_code", form["grant_type"]);
        Assert.Equal("one-time-code", form["code"]);
        Assert.Equal("test-secret", form["client_secret"]);
        Assert.Equal("https://localhost/auth/google/callback", form["redirect_uri"]);
        Assert.Equal(sent["code_challenge"], WebEncoders.Base64UrlEncode(SHA256.HashData(Encoding.ASCII.GetBytes(form["code_verifier"]))));
        // L2-161, L2-165: only the subject, email, name and picture address are kept.
        await using var db = site.Database();
        var account = await db.Accounts.SingleAsync();
        Assert.Equal((Maya.Subject, Maya.Email, Maya.Name, Maya.Picture), (account.Subject, account.Email, account.Name, account.PictureUrl));
        Assert.Equal(site.Clock.GetUtcNow(), account.CreatedAt);
        var stored = await site.StoredBytes();
        Assert.NotNull(site.Google.LastIdToken);
        foreach (var secret in new[] { "access-token-oggio-must-drop", "refresh-token-oggio-must-drop", "one-time-code", site.Google.LastIdToken })
            Assert.Equal(-1, stored.AsSpan().IndexOf(Encoding.UTF8.GetBytes(secret)));
    }

    [Fact]
    public async Task SigningUpMakesOneAccountAndStartsSetup()
    {
        await using var site = new AccountSite();
        using var browser = site.Browser();
        Assert.Equal("/setup/about", await site.SignIn(browser, Maya, "sign-up"));
        // L2-153: signing up again finds the same account and says nothing about it.
        using var other = site.Browser();
        Assert.Equal("/setup/about", await site.SignIn(other, Maya, "sign-up"));
        await using var db = site.Database();
        Assert.Equal(1, await db.Accounts.CountAsync());
        Assert.Equal(1, await db.Families.CountAsync());
    }

    [Fact]
    public async Task AReassignedAddressCannotCreateADuplicateOrOpenTheOldAccount()
    {
        await using var site = new AccountSite();
        var other = new GooglePerson("other-subject", Maya.Email.ToUpperInvariant(), "Rae");
        // One person can be offered sign-up before another subject claims the same address.
        using var waiting = site.Browser();
        Assert.Equal("/sign-in?state=no-account", await site.SignIn(waiting, other));
        var pendingVersion = await AccountSite.PendingVersion(waiting);
        using var original = site.Browser();
        Assert.Equal("/setup/about", await site.SignIn(original, Maya, "sign-up"));
        using var another = site.Browser();
        Assert.Equal("/sign-up?state=error", await site.SignIn(another, other, "sign-up"));
        Assert.Equal("/sign-in?state=error", await site.SignIn(another, other));
        using var refused = await waiting.PostAsJsonAsync("/api/auth/pending/accept", new { pendingVersion });
        Assert.Equal(HttpStatusCode.Gone, refused.StatusCode);
        foreach (var visitor in new[] { another, waiting })
        {
            Assert.Equal(HttpStatusCode.Unauthorized, (await visitor.GetAsync("/api/account")).StatusCode);
            Assert.Equal(HttpStatusCode.Unauthorized, (await visitor.GetAsync("/api/household")).StatusCode);
        }
        await using var db = site.Database();
        var unchanged = await db.Accounts.SingleAsync();
        Assert.Equal((Maya.Subject, Maya.Email, Maya.Name), (unchanged.Subject, unchanged.Email, unchanged.Name));
        Assert.Equal(1, await db.AccountSessions.CountAsync());
        Assert.Equal(0, await db.PendingIdentities.CountAsync());
    }

    [Fact]
    public async Task AnAddressChangeCannotClaimAnotherSubjectsEmail()
    {
        await using var site = new AccountSite();
        using var original = site.Browser();
        await site.SignIn(original, Maya, "sign-up");
        var other = new GooglePerson("other-subject", "rae@example.test", "Rae");
        using var second = site.Browser();
        await site.SignIn(second, other, "sign-up");
        using var visitor = site.Browser();
        Assert.Equal("/sign-in?state=error", await site.SignIn(visitor, other with { Email = Maya.Email }));
        Assert.Equal(HttpStatusCode.Unauthorized, (await visitor.GetAsync("/api/account")).StatusCode);
        var profile = await second.GetFromJsonAsync<JsonElement>("/api/account");
        Assert.Equal(other.Email, profile.GetProperty("email").GetString());
    }

    [Fact]
    public async Task SigningInWithNoAccountMakesNoneAndOffersTheChoice()
    {
        await using var site = new AccountSite();
        using var browser = site.Browser();
        Assert.Equal("/sign-in?state=no-account", await site.SignIn(browser, Maya));
        await using (var db = site.Database()) Assert.Equal(0, await db.Accounts.CountAsync());
        // L2-157: the page reads the email from the server, never from the address.
        Assert.Equal(Maya.Email, (await browser.GetFromJsonAsync<JsonElement>("/api/auth/state")).GetProperty("pendingEmail").GetString());
        using var stranger = site.Browser();
        Assert.Equal(JsonValueKind.Null, (await stranger.GetFromJsonAsync<JsonElement>("/api/auth/state")).GetProperty("pendingEmail").ValueKind);
        // "Sign up with {email}" needs no second trip to Google.
        var calls = site.Google.Calls;
        var pendingVersion = await AccountSite.PendingVersion(browser);
        using var accepted = await browser.PostAsJsonAsync("/api/auth/pending/accept", new { pendingVersion });
        Assert.Equal("/setup/about", (await accepted.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("next").GetString());
        Assert.Equal(calls, site.Google.Calls);
        Assert.Equal(HttpStatusCode.OK, (await browser.GetAsync("/api/account")).StatusCode);
        await using (var db = site.Database())
        {
            Assert.Equal(Maya.Email, (await db.Accounts.SingleAsync()).Email);
            Assert.Equal(0, await db.PendingIdentities.CountAsync());
        }
        Assert.Equal(HttpStatusCode.Gone, (await browser.PostAsJsonAsync("/api/auth/pending/accept", new { pendingVersion })).StatusCode);
    }

    [Fact]
    public async Task OnlyTheChoiceShownInThisTabCanBeAcceptedOrDiscarded()
    {
        await using var site = new AccountSite();
        // Two tabs share the same host cookies. The first tab is still displaying the earlier email.
        using var browser = site.Browser();
        await site.SignIn(browser, Maya);
        var previous = await AccountSite.PendingVersion(browser);
        var other = new GooglePerson("other-subject", "other@example.test");
        using var callback = await site.Return(browser, other);
        var current = await AccountSite.PendingVersion(browser);
        Assert.NotEqual(previous, current);
        Assert.DoesNotContain(current, callback.Headers.Location!.OriginalString);
        await using var db = site.Database();
        Assert.NotEqual((await db.PendingIdentities.SingleAsync()).Id, current);
        using var accepted = await browser.PostAsJsonAsync("/api/auth/pending/accept", new { pendingVersion = previous });
        Assert.Equal(HttpStatusCode.Gone, accepted.StatusCode);
        using var discarded = await browser.PostAsJsonAsync("/api/auth/pending/discard", new { pendingVersion = previous });
        Assert.Equal(HttpStatusCode.NoContent, discarded.StatusCode);
        using var another = await browser.PostAsJsonAsync("/api/auth/google/start",
            new { mode = "sign-in", another = true, pendingVersion = previous });
        Assert.Equal(HttpStatusCode.Gone, another.StatusCode);
        Assert.False(another.Headers.Contains("Set-Cookie"));
        Assert.False(await db.Accounts.AnyAsync());
        Assert.Equal(current, await AccountSite.PendingVersion(browser));
        // A version without the matching HTTP-only cookie cannot select an identity.
        using var stranger = site.Browser();
        using var forged = await stranger.PostAsJsonAsync("/api/auth/pending/accept", new { pendingVersion = current });
        Assert.Equal(HttpStatusCode.Gone, forged.StatusCode);
        using var confirmed = await browser.PostAsJsonAsync("/api/auth/pending/accept", new { pendingVersion = current });
        Assert.Equal(HttpStatusCode.OK, confirmed.StatusCode);
        Assert.Equal(other.Subject, (await db.Accounts.SingleAsync()).Subject);
    }

    [Fact]
    public async Task AnUnboundActionCannotChangeTheChoiceInAnotherTab()
    {
        await using var site = new AccountSite();
        using var browser = site.Browser();
        await site.SignIn(browser, Maya);
        using var accepted = await browser.PostAsync("/api/auth/pending/accept", null);
        Assert.Equal(HttpStatusCode.Gone, accepted.StatusCode);
        using var discarded = await browser.PostAsync("/api/auth/pending/discard", null);
        Assert.Equal(HttpStatusCode.NoContent, discarded.StatusCode);
        using var another = await browser.PostAsJsonAsync("/api/auth/google/start", new { mode = "sign-in", another = true });
        Assert.Equal(HttpStatusCode.Gone, another.StatusCode);
        Assert.Equal(Maya.Email, (await browser.GetFromJsonAsync<JsonElement>("/api/auth/state")).GetProperty("pendingEmail").GetString());
    }

    [Fact]
    public async Task TheHeldIdentityIsDroppedAfterTenMinutesOrOnChoosingAnotherAccount()
    {
        await using var site = new AccountSite();
        using var slow = site.Browser();
        await site.SignIn(slow, Maya);
        var previous = await AccountSite.PendingVersion(slow);
        site.Clock.Advance(TimeSpan.FromMinutes(10));
        var expired = await slow.GetFromJsonAsync<JsonElement>("/api/auth/state");
        Assert.Equal(JsonValueKind.Null, expired.GetProperty("pendingEmail").ValueKind);
        Assert.Equal(JsonValueKind.Null, expired.GetProperty("pendingExpiresInMs").ValueKind);
        Assert.Equal(JsonValueKind.Null, expired.GetProperty("pendingVersion").ValueKind);
        using var refused = await slow.PostAsJsonAsync("/api/auth/pending/accept", new { pendingVersion = previous });
        Assert.Equal(HttpStatusCode.Gone, refused.StatusCode);
        await using (var expiredDb = site.Database()) Assert.Empty(await expiredDb.PendingIdentities.ToListAsync());

        using var browser = site.Browser();
        await site.SignIn(browser, Maya);
        // "Use another Google account" asks Google for its account chooser and forgets the first identity.
        var pendingVersion = await AccountSite.PendingVersion(browser);
        Assert.Equal("select_account", (await AccountSite.Start(browser, another: true))["prompt"]);
        Assert.Equal(HttpStatusCode.Gone, (await browser.PostAsJsonAsync("/api/auth/pending/accept", new { pendingVersion })).StatusCode);
        await using var db = site.Database();
        Assert.Equal(0, await db.Accounts.CountAsync());
        Assert.Equal(0, await db.PendingIdentities.CountAsync());
    }

    [Fact]
    public async Task ReloadingTheChoiceReadsTheTimeLeftWithoutExtendingIt()
    {
        await using var site = new AccountSite();
        using var browser = site.Browser();
        var start = await AccountSite.Start(browser);
        site.Clock.Advance(TimeSpan.FromMinutes(9));
        site.Google.Answer(Maya, start["nonce"]);
        using var callback = await browser.GetAsync("/auth/google/callback?code=choice&state=" + start["state"]);
        Assert.Equal("/sign-in?state=no-account", callback.Headers.Location?.OriginalString);
        Assert.Contains(callback.Headers.GetValues("Set-Cookie"), cookie =>
            cookie.StartsWith("__Host-oggio-auth=", StringComparison.Ordinal) &&
            cookie.Contains("max-age=600", StringComparison.OrdinalIgnoreCase));
        var choice = await browser.GetFromJsonAsync<JsonElement>("/api/auth/state");
        Assert.Equal(600_000, choice.GetProperty("pendingExpiresInMs").GetInt64());
        site.Clock.Advance(TimeSpan.FromMilliseconds(599_750));
        var reload = await browser.GetFromJsonAsync<JsonElement>("/api/auth/state");
        Assert.Equal(Maya.Email, reload.GetProperty("pendingEmail").GetString());
        Assert.Equal(choice.GetProperty("pendingVersion").GetString(), reload.GetProperty("pendingVersion").GetString());
        Assert.Equal(250, reload.GetProperty("pendingExpiresInMs").GetInt64());
        using var stranger = site.Browser();
        var empty = await stranger.GetFromJsonAsync<JsonElement>("/api/auth/state");
        Assert.Equal(JsonValueKind.Null, empty.GetProperty("pendingExpiresInMs").ValueKind);
        Assert.Equal(JsonValueKind.Null, empty.GetProperty("pendingVersion").ValueKind);
    }

    [Fact]
    public async Task TheServerDiscardsAnAbandonedChoiceEvenWithoutAnotherRequest()
    {
        await using var site = new AccountSite();
        using var browser = site.Browser();
        await site.SignIn(browser, Maya);
        site.Clock.Advance(TimeSpan.FromMinutes(9));
        using var later = site.Browser();
        await site.SignIn(later, new GooglePerson("other", "other@example.test"));
        site.Clock.Advance(TimeSpan.FromMinutes(1));
        // A restarted server must also clean up choices left by an earlier instance.
        await using var restarted = site.WithWebHostBuilder(_ => { });
        using var idle = restarted.CreateClient();
        await using var db = site.Database();
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        while (!timeout.IsCancellationRequested && await db.PendingIdentities.CountAsync() == 2)
            await Task.Delay(25);
        Assert.Equal("other", Assert.Single(await db.PendingIdentities.ToListAsync()).Subject);
        Assert.Empty(await db.Accounts.ToListAsync());
    }

    [Fact]
    public async Task LeavingTheChoiceUnmadeDiscardsTheIdentityAtOnce()
    {
        await using var site = new AccountSite();
        using var browser = site.Browser();
        await site.SignIn(browser, Maya);
        Assert.Equal(Maya.Email, (await browser.GetFromJsonAsync<JsonElement>("/api/auth/state")).GetProperty("pendingEmail").GetString());
        // L2-157: going back from the choice asks for this. Asking twice changes nothing more.
        var pendingVersion = await AccountSite.PendingVersion(browser);
        for (var i = 0; i < 2; i++)
        {
            using var response = await browser.PostAsJsonAsync("/api/auth/pending/discard", new { pendingVersion });
            Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
            // The page sends this as it leaves, so it never ends an attempt that has just started.
            Assert.False(response.Headers.Contains("Set-Cookie"));
        }
        Assert.Equal(JsonValueKind.Null, (await browser.GetFromJsonAsync<JsonElement>("/api/auth/state")).GetProperty("pendingEmail").ValueKind);
        Assert.Equal(HttpStatusCode.Gone, (await browser.PostAsJsonAsync("/api/auth/pending/accept", new { pendingVersion })).StatusCode);
        await using var db = site.Database();
        Assert.Equal(0, await db.Accounts.CountAsync());
        Assert.Equal(0, await db.PendingIdentities.CountAsync());
        // A browser with nothing waiting is answered the same way.
        using var stranger = site.Browser();
        Assert.Equal(HttpStatusCode.NoContent, (await stranger.PostAsync("/api/auth/pending/discard", null)).StatusCode);
    }

    [Fact]
    public async Task SigningInOpensTheAccountAndTakesTheNameGoogleReportsNow()
    {
        await using var site = new AccountSite();
        using var first = site.Browser();
        await site.SignIn(first, Maya, "sign-up");
        using var second = site.Browser();
        var renamed = Maya with { Email = "maya@rossi.example", Name = "Maya Rossi-Chen", Picture = null };
        site.Clock.Advance(TimeSpan.FromDays(2));
        // The household is unfinished, so sign-in resumes at its question (L2-154).
        Assert.Equal("/setup/about?return=%2Fplans", await site.SignIn(second, renamed, returnTo: "/plans"));
        var account = await second.GetFromJsonAsync<JsonElement>("/api/account");
        Assert.Equal("Maya Rossi-Chen", account.GetProperty("name").GetString());
        Assert.Equal("maya@rossi.example", account.GetProperty("email").GetString());
        Assert.Equal(JsonValueKind.Null, account.GetProperty("pictureUrl").ValueKind);
        await using var db = site.Database();
        var row = await db.Accounts.SingleAsync();
        Assert.Equal(site.Clock.GetUtcNow(), row.LastSignInAt);
        Assert.Equal(site.Clock.GetUtcNow().AddDays(-2), row.CreatedAt);
    }

    [Theory]
    [InlineData("/plans", "/plans")]
    [InlineData("/ahead?range=30", "/ahead?range=30")]
    [InlineData("/account", "/account")]
    [InlineData("/", "/")]
    [InlineData(null, "/today")]
    [InlineData("https://evil.example/today", "/today")]
    [InlineData("//evil.example", "/today")]
    [InlineData("/\\evil.example", "/today")]
    [InlineData("today", "/today")]
    [InlineData("/sign-in", "/today")]
    [InlineData("/sign-up?state=error", "/today")]
    [InlineData("/auth/google/callback", "/today")]
    [InlineData("/api/household", "/today")]
    [InlineData("/unknown", "/today")]
    [InlineData("/plans\r\nSet-Cookie: x=1", "/today")]
    public async Task OnlyAPathOfTheAppIsFollowedAfterSignIn(string? returnTo, string lands)
    {
        await using var site = new AccountSite();
        using var browser = site.Browser();
        await site.SignIn(browser, Maya, "sign-up");
        await Finish(browser);
        Assert.Equal(lands, await site.SignIn(browser, Maya, returnTo: returnTo));
        // A long address is dropped whole rather than cut short.
        Assert.Equal("/today", await site.SignIn(browser, Maya, returnTo: "/plans?" + new string('x', 256)));
    }

    [Fact]
    public async Task MyAccountOpensBeforeSetupIsFinishedAndOtherPagesWaitForSetup()
    {
        await using var site = new AccountSite();
        using var browser = site.Browser();
        await site.SignIn(browser, Maya, "sign-up");
        Assert.Equal("/account", await site.SignIn(browser, Maya, returnTo: "/account"));
        Assert.Equal("/setup/about?return=%2Ftoday", await site.SignIn(browser, Maya, returnTo: "/today"));
    }

    [Theory]
    [InlineData("issuer")]
    [InlineData("audience")]
    [InlineData("expired")]
    [InlineData("forged")]
    [InlineData("nonce")]
    [InlineData("unverified")]
    [InlineData("refused")]
    public async Task AnAnswerThatCannotBeTrustedSignsNobodyInAndSaysOnlyThatItFailed(string fault)
    {
        await using var site = new AccountSite();
        using var browser = site.Browser();
        var sent = await AccountSite.Start(browser, "sign-up");
        site.Google.Answer(fault == "unverified" ? Maya with { Verified = false } : Maya, fault == "nonce" ? "another-nonce" : sent["nonce"]);
        if (fault == "issuer") site.Google.Issuer = "https://accounts.example.com";
        if (fault == "audience") site.Google.Audience = "another-client";
        if (fault == "expired") site.Google.Age = TimeSpan.FromHours(2);
        if (fault == "forged") site.Google.Forged = true;
        if (fault == "refused") site.Google.Status = HttpStatusCode.BadRequest;
        using var response = await browser.GetAsync("/auth/google/callback?code=one-time-code&state=" + sent["state"]);
        Assert.Equal("/sign-up?state=error", response.Headers.Location?.OriginalString);
        Assert.DoesNotContain(response.Headers, header => header.Key == "Set-Cookie" && header.Value.Any(value => value.StartsWith("__Host-oggio-session", StringComparison.Ordinal)));
        Assert.Equal(HttpStatusCode.Unauthorized, (await browser.GetAsync("/api/account")).StatusCode);
        await using var db = site.Database();
        Assert.Equal(0, await db.Accounts.CountAsync());
        Assert.Equal(0, await db.AccountSessions.CountAsync());
    }

    [Fact]
    public async Task ClosingTheGoogleWindowReturnsToAReadyPageAndStoresNothing()
    {
        await using var site = new AccountSite();
        using var browser = site.Browser();
        using var stranger = site.Browser();
        stranger.DefaultRequestHeaders.Add("Cookie", "__Host-oggio-auth=" + new string('F', 64));
        await using var db = site.Database();
        foreach (var mode in new[] { "sign-in", "sign-up" })
        {
            var sent = await AccountSite.Start(browser, mode);
            var address = "/auth/google/callback?error=access_denied&state=" + sent["state"];
            using var forged = await stranger.GetAsync(address);
            Assert.Equal("/sign-in?state=error", forged.Headers.Location?.OriginalString);
            using var response = await browser.GetAsync(address);
            Assert.Equal($"/{mode}?state=cancelled", response.Headers.Location?.OriginalString);
            Assert.False(await db.AuthAttempts.AnyAsync());
            Assert.False(await db.PendingIdentities.AnyAsync());
            Assert.Contains(response.Headers.GetValues("Set-Cookie"), cookie =>
                cookie.StartsWith("__Host-oggio-auth=", StringComparison.Ordinal) &&
                cookie.Contains("max-age=0", StringComparison.OrdinalIgnoreCase));
        }
        Assert.Equal(0, site.Google.Calls);
        Assert.Equal(0, await db.Accounts.CountAsync());
    }

    [Fact]
    public async Task AStateIsUsedOnceAndOnlyByTheBrowserThatStartedIt()
    {
        await using var site = new AccountSite();
        using var browser = site.Browser();
        var sent = await AccountSite.Start(browser, "sign-up");
        site.Google.Answer(Maya, sent["nonce"]);
        var address = "/auth/google/callback?code=one-time-code&state=" + sent["state"];
        // L2-164: another browser has no cookie for the attempt, so Google is never called.
        using var thief = site.Browser();
        Assert.Equal("/sign-in?state=error", (await thief.GetAsync(address)).Headers.Location?.OriginalString);
        Assert.Equal(0, site.Google.Calls);
        Assert.Equal("/setup/about", (await browser.GetAsync(address)).Headers.Location?.OriginalString);
        var calls = site.Google.Calls;
        // L2-161: a replay is refused, even from the same browser.
        using var again = site.Browser();
        var replay = await AccountSite.Start(again, "sign-up");
        Assert.Equal("/sign-in?state=error", (await again.GetAsync(address)).Headers.Location?.OriginalString);
        Assert.Equal("/sign-in?state=error", (await again.GetAsync("/auth/google/callback?code=x&state=unknown")).Headers.Location?.OriginalString);
        Assert.Equal("/sign-in?state=error", (await again.GetAsync("/auth/google/callback?code=x")).Headers.Location?.OriginalString);
        Assert.Equal(calls, site.Google.Calls);
        Assert.NotEqual(sent["state"], replay["state"]);
    }

    [Fact]
    public async Task TheReturnFromGoogleAnswersOnlyToGet()
    {
        await using var site = new AccountSite();
        using var browser = site.Browser();
        var sent = await AccountSite.Start(browser, "sign-up");
        site.Google.Answer(Maya, sent["nonce"]);
        var address = "/auth/google/callback?code=one-time-code&state=" + sent["state"];
        // L2-161: Google returns by redirect, so no other request may deliver a code.
        foreach (var method in new[] { HttpMethod.Post, HttpMethod.Put, HttpMethod.Delete })
        {
            using var response = await browser.SendAsync(new HttpRequestMessage(method, address));
            Assert.Equal(HttpStatusCode.MethodNotAllowed, response.StatusCode);
        }
        Assert.Equal(0, site.Google.Calls);
        // The attempt is untouched, so the redirect that follows still signs up.
        Assert.Equal("/setup/about", (await browser.GetAsync(address)).Headers.Location?.OriginalString);
    }

    [Fact]
    public async Task AFailedExchangeConsumesTheStateEvenWithTheOriginalCookie()
    {
        await using var site = new AccountSite();
        using var browser = site.Browser();
        var sent = await AccountSite.Start(browser, "sign-up");
        var address = "/auth/google/callback?code=spent&state=" + sent["state"];
        site.Google.Status = HttpStatusCode.BadRequest;
        using var first = await browser.GetAsync(address);
        Assert.Equal("/sign-up?state=error", first.Headers.Location?.OriginalString);
        site.Google.Status = HttpStatusCode.OK;
        site.Google.Answer(Maya, sent["nonce"]);
        using var replay = await browser.GetAsync(address);
        Assert.Equal("/sign-in?state=error", replay.Headers.Location?.OriginalString);
        Assert.Single(site.Google.Exchanges);
        var retry = await AccountSite.Start(browser, "sign-up");
        Assert.NotEqual(sent["state"], retry["state"]);
        Assert.NotEqual(sent["code_challenge"], retry["code_challenge"]);
        site.Google.Answer(Maya, retry["nonce"]);
        using var reusedCode = await browser.GetAsync("/auth/google/callback?code=spent&state=" + retry["state"]);
        Assert.Equal("/sign-up?state=error", reusedCode.Headers.Location?.OriginalString);
        Assert.Equal(HttpStatusCode.Unauthorized, (await browser.GetAsync("/api/account")).StatusCode);
        Assert.Equal("/setup/about", await site.SignIn(browser, Maya, "sign-up"));
        await using var db = site.Database();
        Assert.Equal(1, await db.AccountSessions.CountAsync());
    }

    [Fact]
    public async Task AnAttemptLastsTenMinutes()
    {
        await using var site = new AccountSite();
        using var browser = site.Browser();
        var sent = await AccountSite.Start(browser, "sign-up");
        site.Google.Answer(Maya, sent["nonce"]);
        site.Clock.Advance(TimeSpan.FromMinutes(10));
        using var response = await browser.GetAsync("/auth/google/callback?code=one-time-code&state=" + sent["state"]);
        Assert.Equal("/sign-in?state=error", response.Headers.Location?.OriginalString);
        Assert.Equal(0, site.Google.Calls);
    }

    [Fact]
    public async Task AnUnreachableGoogleFailsTheAttemptWithoutBreakingTheSite()
    {
        await using var site = new AccountSite();
        using var browser = site.Browser();
        (await browser.PostAsync("/api/household", null)).EnsureSuccessStatusCode();
        var sent = await AccountSite.Start(browser);
        site.Google.Status = HttpStatusCode.ServiceUnavailable;
        using var response = await browser.GetAsync("/auth/google/callback?code=one-time-code&state=" + sent["state"]);
        Assert.Equal("/sign-in?state=error", response.Headers.Location?.OriginalString);
        // L2-158: the household this browser already had keeps working.
        Assert.Equal(HttpStatusCode.OK, (await browser.GetAsync("/api/household")).StatusCode);
    }

    [Theory]
    [InlineData("[]", null)]
    [InlineData("{\"id_token\":123}", null)]
    [InlineData(null, "not a key set")]
    public async Task MalformedGoogleRepliesAllowAFreshAttempt(string? answer, string? keys)
    {
        await using var site = new AccountSite();
        using var browser = site.Browser();
        site.Google.TokenResponse = answer;
        site.Google.KeyResponse = keys;
        Assert.Equal("/sign-up?state=error", await site.SignIn(browser, Maya, "sign-up"));
        await using var db = site.Database();
        Assert.Empty(await db.Accounts.ToListAsync());
        Assert.Empty(await db.AccountSessions.ToListAsync());
        site.Google.TokenResponse = site.Google.KeyResponse = null;
        Assert.Equal("/setup/about", await site.SignIn(browser, Maya, "sign-up"));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task AGoogleThatTakesTooLongFailsTheAttemptInsteadOfKeepingTheVisitorWaiting(bool waitingForKeys)
    {
        await using var site = new AccountSite();
        using var browser = site.Browser();
        var google = site.Services.GetRequiredService<GoogleSignIn>();
        // L2-168.4 bounds the whole provider trip within the page's 15-second limit.
        var deadline = google.Patience;
        Assert.Equal(TimeSpan.FromSeconds(10), deadline);
        var measure = Environment.GetEnvironmentVariable("OGGIO_PERF") == "1";
        if (!measure) google.Patience = TimeSpan.FromMilliseconds(200);
        var sent = await AccountSite.Start(browser, "sign-up");
        site.Google.Answer(Maya, sent["nonce"]);
        site.Google.Silent = !waitingForKeys;
        site.Google.SilentKeys = waitingForKeys;
        // Signing a fixture token can itself take longer than the shortened test deadline.
        // Verification waits for keys before it can inspect this token.
        if (waitingForKeys) site.Google.TokenResponse = "{\"id_token\":\"waiting-for-keys\"}";
        var waited = System.Diagnostics.Stopwatch.StartNew();
        using var response = await browser.GetAsync("/auth/google/callback?code=one-time-code&state=" + sent["state"]);
        Assert.Equal("/sign-up?state=error", response.Headers.Location?.OriginalString);
        waited.Stop();
        output.WriteLine($"Callback with silent {(waitingForKeys ? "keys" : "exchange")}: {waited.Elapsed.TotalMilliseconds:F1} ms");
        if (measure) Assert.InRange(waited.Elapsed, TimeSpan.FromSeconds(9.9), TimeSpan.FromSeconds(11));
        else Assert.InRange(waited.Elapsed, TimeSpan.FromMilliseconds(150), TimeSpan.FromSeconds(8));
        Assert.Equal(waitingForKeys ? 2 : 1, site.Google.Calls);
        Assert.Equal(HttpStatusCode.Unauthorized, (await browser.GetAsync("/api/account")).StatusCode);
        await using var db = site.Database();
        Assert.Equal(0, await db.Accounts.CountAsync());
        // The attempt is spent, and the next one is answered as usual.
        google.Patience = deadline;
        site.Google.TokenResponse = null;
        site.Google.Silent = site.Google.SilentKeys = false;
        Assert.Equal("/setup/about", await site.SignIn(browser, Maya, "sign-up"));
    }

    [Fact]
    public async Task TheEleventhStartAndTheThirtyFirstReturnInAMinuteAreRefused()
    {
        await using var site = new AccountSite();
        using var browser = site.Browser();
        for (var i = 0; i < 10; i++) await AccountSite.Start(browser);
        using var refused = await browser.PostAsJsonAsync("/api/auth/google/start", new { mode = "sign-in" });
        Assert.Equal(HttpStatusCode.TooManyRequests, refused.StatusCode);
        Assert.Equal(60, refused.Headers.RetryAfter?.Delta?.TotalSeconds);
        Assert.Equal("application/problem+json", refused.Content.Headers.ContentType?.MediaType);
        var problem = await refused.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("Too many tries. Wait a minute, then try again.", problem.GetProperty("detail").GetString());
        Assert.False(problem.TryGetProperty("exception", out _));

        for (var i = 0; i < 30; i++) Assert.Equal(HttpStatusCode.Redirect, (await browser.GetAsync("/auth/google/callback?state=none")).StatusCode);
        using var flooded = await browser.GetAsync("/auth/google/callback?state=none");
        Assert.Equal(HttpStatusCode.TooManyRequests, flooded.StatusCode);
        Assert.NotNull(flooded.Headers.RetryAfter);
        // A minute later both are allowed again.
        site.Clock.Advance(TimeSpan.FromSeconds(61));
        await AccountSite.Start(browser);
        Assert.Equal(HttpStatusCode.Redirect, (await browser.GetAsync("/auth/google/callback?state=none")).StatusCode);
    }

    [Fact]
    public async Task WithNoGoogleClientSignInIsOffAndEverythingElseWorks()
    {
        await using var site = new AccountSite(configured: false);
        using var browser = site.Browser();
        Assert.False((await browser.GetFromJsonAsync<JsonElement>("/api/auth/state")).GetProperty("configured").GetBoolean());
        Assert.Equal(HttpStatusCode.ServiceUnavailable, (await browser.PostAsJsonAsync("/api/auth/google/start", new { mode = "sign-in" })).StatusCode);
        Assert.Equal("/sign-in?state=error", (await browser.GetAsync("/auth/google/callback?code=x&state=y")).Headers.Location?.OriginalString);
        Assert.Equal(HttpStatusCode.Unauthorized, (await browser.GetAsync("/api/account")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await browser.PostAsync("/api/household", null)).StatusCode);
        await using (var db = site.Database())
        {
            Assert.Equal(0, await db.AuthAttempts.CountAsync());
            // The release that adds accounts ships before their tables can be read, so nothing may touch them yet.
            await db.Database.ExecuteSqlRawAsync("DROP TABLE Accounts; DROP TABLE AccountSessions; DROP TABLE AuthAttempts; DROP TABLE PendingIdentities; DROP TABLE HouseholdKeys;");
        }
        using var forged = site.Browser();
        forged.DefaultRequestHeaders.Add("Cookie", $"__Host-oggio-session={new string('A', 64)}; __Host-oggio-auth={new string('B', 64)}; __Host-oggio={new string('c', 64)}");
        Assert.Equal(HttpStatusCode.Unauthorized, (await forged.GetAsync("/api/account")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await forged.GetAsync("/api/household")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await forged.GetAsync("/api/auth/state")).StatusCode);
        Assert.Equal(HttpStatusCode.Gone, (await forged.PostAsync("/api/auth/pending/accept", null)).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await forged.PostAsync("/api/auth/sign-out", null)).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await browser.DeleteAsync("/api/household")).StatusCode);
    }

    [Fact]
    public async Task AnUnknownModeIsRefused()
    {
        await using var site = new AccountSite();
        using var browser = site.Browser();
        foreach (var mode in new[] { "", "admin", null })
            Assert.Equal(HttpStatusCode.BadRequest, (await browser.PostAsJsonAsync("/api/auth/google/start", new { mode })).StatusCode);
    }

    [Theory]
    [InlineData("https://lh3.googleusercontent.com/a/photo=s96-c", true)]
    [InlineData("https://googleusercontent.com/photo", true)]
    [InlineData("http://lh3.googleusercontent.com/a/photo", false)]
    [InlineData("https://evil.example/googleusercontent.com/photo", false)]
    [InlineData("https://notgoogleusercontent.com/photo", false)]
    [InlineData("https://lh3.googleusercontent.com.example.test/photo", false)]
    [InlineData("https://user:pass@lh3.googleusercontent.com/photo", false)]
    [InlineData("https://lh3.googleusercontent.com:8443/photo", false)]
    [InlineData("https://lh3.googleusercontent.com/invalid\r\npath", false)]
    [InlineData("https://lh3.googleusercontent.com/path\\photo", false)]
    [InlineData("https://lh3.googleusercontent.com/invalid path", false)]
    [InlineData("https://LH3.googleusercontent.com:443/photo%20name", true)]
    [InlineData("data:image/png;base64,AAAA", false)]
    [InlineData("not an address", false)]
    public async Task OnlyAGoogleHostedPictureAddressIsKept(string picture, bool kept)
    {
        await using var site = new AccountSite();
        using var browser = site.Browser();
        await site.SignIn(browser, Maya with { Picture = picture }, "sign-up");
        var stored = (await browser.GetFromJsonAsync<JsonElement>("/api/account")).GetProperty("pictureUrl");
        Assert.Equal(kept ? picture : null, stored.GetString());
    }

    /// <summary>Answers every remaining setup question for one adult, so the household is complete.</summary>
    internal static async Task Finish(HttpClient browser)
    {
        var answers = new Dictionary<string, object>
        {
            ["about"] = new { name = "Maya", home = "solo" }, ["faith"] = new { faith = (string?)null },
            ["location"] = new { place = "Toronto" }, ["driving"] = new { cars = 1, minutes = 25 },
            ["commitments"] = new { },
        };
        var state = await browser.GetFromJsonAsync<JsonElement>("/api/household");
        while (state.GetProperty("next").GetString() is { } next)
        {
            using var saved = await browser.PutAsJsonAsync("/api/steps/" + next, answers[next]);
            state = await saved.EnsureSuccessStatusCode().Content.ReadFromJsonAsync<JsonElement>();
        }
    }
}
