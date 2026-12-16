// Acceptance Test
// Traces to: L2-204, L2-205, L2-207, L2-209
// Description: One device signs the account's other devices out, all or nothing, and leaves an audit entry that names nobody.
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;

namespace Oggio.Tests;

public class RevokeSessionsTests
{
    private const string Path = "/api/account/sessions/revoke-others";
    private const string List = "/api/account/sessions";
    private static readonly GooglePerson Maya = new("revoke-maya", "maya.rossi@example.test");
    private static readonly GooglePerson Omar = new("revoke-omar", "omar.haddad@example.test");

    private static async Task<HttpClient> Device(AccountSite site, GooglePerson person, string intent = "sign-in")
    {
        var browser = site.Browser();
        await site.SignIn(browser, person, intent);
        return browser;
    }

    private static async Task<(int SignedOut, int Left)> Revoke(HttpClient browser)
    {
        using var response = await browser.PostAsync(Path, null);
        response.EnsureSuccessStatusCode();
        Assert.True(response.Headers.CacheControl!.NoStore);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        var sessions = body.GetProperty("sessions").EnumerateArray().ToArray();
        Assert.True(sessions[0].GetProperty("current").GetBoolean());
        return (body.GetProperty("signedOut").GetInt32(), sessions.Length);
    }

    [Fact]
    public async Task OnlyTheOtherDevicesOfThisAccountAreSignedOutAndRetryingIsHarmless()
    {
        var log = new LoggingTests.Capture(_ => { });
        await using var site = new AccountSite(log: log);
        using var phone = await Device(site, Maya, "sign-up");
        using var mac = await Device(site, Maya);
        using var tablet = await Device(site, Maya);
        using var omar = await Device(site, Omar, "sign-up");
        var subscription = new PushTests.Device();
        (await phone.PutAsJsonAsync("/api/account/push-subscription", subscription.Body)).EnsureSuccessStatusCode();

        Assert.Equal((2, 1), await Revoke(mac));
        Assert.Equal((0, 1), await Revoke(mac));

        using var refused = await phone.GetAsync("/api/account");
        Assert.Equal(HttpStatusCode.Unauthorized, refused.StatusCode);
        Assert.Contains(refused.Headers.GetValues("Set-Cookie"), c => c.StartsWith("__Host-oggio-session=;") &&
            c.Contains("max-age=0", StringComparison.OrdinalIgnoreCase));
        Assert.Equal(HttpStatusCode.Unauthorized, (await tablet.GetAsync(List)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await mac.GetAsync("/api/account")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await omar.GetAsync("/api/account")).StatusCode);
        await using var db = site.Database();
        Assert.Empty(db.PushSubscriptions);
        Assert.Equal(2, db.AccountSessions.Count(x => x.EndReason == "signed out by another device"));

        var audit = Assert.Single(log.Records, r => r.Text.StartsWith("Signed out other devices"));
        Assert.Contains("2", audit.Text);
        foreach (var secret in new[] { Maya.Email, "Unknown device", "revoke-maya", "fictional-device" })
            Assert.DoesNotContain(secret, audit.Text + string.Join(" ", audit.Fields.Values));
    }

    [Fact]
    public async Task AFailingStoreEndsNothing()
    {
        await using var site = new AccountSite();
        using var phone = await Device(site, Maya, "sign-up");
        using var mac = await Device(site, Maya);
        await using (var db = site.Database())
            await db.Database.ExecuteSqlRawAsync("DROP TABLE PushSubscriptions");

        using var response = await mac.PostAsync(Path, null);

        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType!.MediaType);
        await using var after = site.Database();
        Assert.Equal(2, after.AccountSessions.Count(x => x.EndedAt == null));
    }

    [Theory]
    [InlineData("?all=true", null, HttpStatusCode.BadRequest)]
    [InlineData("", "{}", HttpStatusCode.RequestEntityTooLarge)]
    public async Task NothingIsAcceptedFromTheRequest(string query, string? body, HttpStatusCode expected)
    {
        await using var site = new AccountSite();
        using var phone = await Device(site, Maya, "sign-up");
        using var mac = await Device(site, Maya);

        var response = await mac.PostAsync(Path + query, body == null ? null : new StringContent(body));

        Assert.Equal(expected, response.StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await phone.GetAsync("/api/account")).StatusCode);
    }

    [Fact]
    public async Task AVisitorAndAnotherSiteAreRefused()
    {
        await using var site = new AccountSite();
        using var visitor = site.Browser();
        using var phone = await Device(site, Maya, "sign-up");
        using var mac = await Device(site, Maya);

        using var signedOut = await visitor.PostAsync(Path, null);
        Assert.Equal(HttpStatusCode.Unauthorized, signedOut.StatusCode);
        Assert.False(signedOut.Headers.Contains("Set-Cookie"));
        var foreign = new HttpRequestMessage(HttpMethod.Post, Path);
        foreign.Headers.Add("Sec-Fetch-Site", "cross-site");
        Assert.Equal(HttpStatusCode.Forbidden, (await mac.SendAsync(foreign)).StatusCode);
        Assert.NotEqual(HttpStatusCode.OK, (await mac.GetAsync(Path)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await phone.GetAsync("/api/account")).StatusCode);
    }

    [Theory]
    [InlineData("POST", Path, 10)]
    [InlineData("GET", List, 60)]
    public async Task EachAccountHasAMinutesAllowance(string method, string path, int allowed)
    {
        await using var site = new AccountSite();
        using var mac = await Device(site, Maya, "sign-up");
        Task<HttpResponseMessage> Call() => mac.SendAsync(new HttpRequestMessage(new HttpMethod(method), path));

        for (var i = 0; i < allowed; i++) (await Call()).EnsureSuccessStatusCode();
        using var refused = await Call();

        Assert.Equal(HttpStatusCode.TooManyRequests, refused.StatusCode);
        Assert.NotNull(refused.Headers.RetryAfter);
    }

    [Trait("Category", "Scale")]
    [Fact]
    public async Task OneAddressGetsThirtyEndingsAMinuteWhateverTheAccount()
    {
        await using var site = new AccountSite();
        using var maya = await Device(site, Maya, "sign-up");
        using var omar = await Device(site, Omar, "sign-up");
        using var third = await Device(site, new("revoke-third", "third@example.test"), "sign-up");
        using var fourth = await Device(site, new("revoke-fourth", "fourth@example.test"), "sign-up");

        foreach (var browser in new[] { maya, omar, third })
            for (var i = 0; i < 10; i++) await Revoke(browser);
        using var refused = await fourth.PostAsync(Path, null);

        Assert.Equal(HttpStatusCode.TooManyRequests, refused.StatusCode);
        Assert.NotNull(refused.Headers.RetryAfter);
    }

    [Fact]
    public async Task ARevokedCookieStaysRefusedHoweverOftenItIsReplayed()
    {
        await using var site = new AccountSite();
        using var phone = site.Browser();
        using var arrived = await site.Return(phone, Maya, "sign-up");
        var session = arrived.Headers.GetValues("Set-Cookie").Single(c => c.StartsWith("__Host-oggio-session="))
            .Split(';')[0];
        Assert.Matches("=[0-9A-F]{64}$", session);
        using var mac = await Device(site, Maya);
        await Revoke(mac);

        for (var i = 0; i < 3; i++)
        {
            using var thief = site.Browser();
            thief.DefaultRequestHeaders.Add("Cookie", session);
            Assert.Equal(HttpStatusCode.Unauthorized, (await thief.GetAsync("/api/account")).StatusCode);
        }
    }

    [Fact]
    public async Task AThousandRequestsInAMinuteWriteTheLastUseAtMostOnce()
    {
        await using var site = new AccountSite();
        using var mac = await Device(site, Maya, "sign-up");
        async Task<DateTimeOffset> Written()
        {
            await using var db = site.Database();
            return db.AccountSessions.Single().LastActiveAt;
        }
        var writes = new HashSet<DateTimeOffset> { await Written() };
        site.Clock.Advance(TimeSpan.FromMinutes(5));

        for (var i = 0; i < 1000; i++)
        {
            // Past the read limit a request is refused, but only after its session was resumed.
            site.Clock.Advance(TimeSpan.FromMilliseconds(60));
            using var answer = await mac.GetAsync("/api/account");
            Assert.Contains(answer.StatusCode, new[] { HttpStatusCode.OK, HttpStatusCode.TooManyRequests });
            if (i % 50 == 0) writes.Add(await Written());
        }
        writes.Add(await Written());

        Assert.Equal(2, writes.Count);
    }

    [Fact]
    public async Task AHundredCallsMeetTheServerBudget()
    {
        await using var site = new AccountSite();
        using var mac = await Device(site, Maya, "sign-up");
        var samples = new List<double>();
        for (var i = 0; i < 110; i++)
        {
            if (i % 9 == 0) site.Clock.Advance(TimeSpan.FromMinutes(1));
            var started = System.Diagnostics.Stopwatch.GetTimestamp();
            await Revoke(mac);
            if (i >= 10) samples.Add(System.Diagnostics.Stopwatch.GetElapsedTime(started).TotalMilliseconds);
        }
        samples.Sort();
        if (Environment.GetEnvironmentVariable("OGGIO_PERF") == "1")
            Assert.True(samples[94] <= 100, $"revoke p95 {samples[94]:F1} ms exceeds 100 ms.");
    }
}
