// Acceptance Test
// Traces to: L2-198, L2-199, L2-201
// Description: The sessions list shows the signed-in account's own devices, this one first, and nothing that identifies a person.
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace Oggio.Tests;

public class SessionListTests
{
    private const string Path = "/api/account/sessions";
    private const string Mac = "Mozilla/5.0 (Macintosh; Intel Mac OS X 10_15_7) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/130.0 Safari/537.36";
    private const string Phone = "Mozilla/5.0 (iPhone; CPU iPhone OS 18_0 like Mac OS X) AppleWebKit/605.1.15 (KHTML, like Gecko) Version/18.0 Mobile/15E148 Safari/604.1";
    private static readonly GooglePerson Maya = new("list-maya", "maya.rossi@example.test");
    private static readonly GooglePerson Omar = new("list-omar", "omar.haddad@example.test");

    private static async Task<HttpClient> Device(AccountSite site, GooglePerson person, string agent, string intent = "sign-in")
    {
        var browser = site.Browser();
        browser.DefaultRequestHeaders.UserAgent.ParseAdd(agent);
        await site.SignIn(browser, person, intent);
        return browser;
    }

    private static async Task<JsonElement[]> List(HttpClient browser) =>
        [.. (await browser.GetFromJsonAsync<JsonElement>(Path)).GetProperty("sessions").EnumerateArray()];

    [Fact]
    public async Task TenDevicesBreakActivityTiesBySignInAndIgnoreACallerSuppliedCurrentDevice()
    {
        await using var site = new AccountSite();
        using var current = await Device(site, Maya, Mac, "sign-up");
        using var first = await Device(site, Maya, Phone);
        site.Clock.Advance(TimeSpan.FromSeconds(30));
        using var second = await Device(site, Maya, "Mozilla/5.0 (Linux) Chrome/100 Brave/1.8");
        for (var i = 0; i < 7; i++)
        {
            site.Clock.Advance(TimeSpan.FromSeconds(10));
            using var other = await Device(site, Maya, "Mozilla/5.0 (iPad) AppleWebKit/605.1.15");
        }

        site.Clock.Advance(TimeSpan.FromMinutes(6));
        (await first.GetAsync("/api/account")).EnsureSuccessStatusCode();
        (await second.GetAsync("/api/account")).EnsureSuccessStatusCode();
        var expected = await List(current);
        Assert.Equal(10, expected.Length);
        Assert.Equal("Chrome on Mac", expected[0].GetProperty("name").GetString());
        Assert.Equal("Brave on Linux", expected[1].GetProperty("name").GetString());
        Assert.Equal("Safari on iPhone", expected[2].GetProperty("name").GetString());
        Assert.Equal(expected[1].GetProperty("lastActiveAt").GetString(), expected[2].GetProperty("lastActiveAt").GetString());
        Assert.All(expected[3..], row => Assert.Equal("phone", row.GetProperty("kind").GetString()));

        using var request = new HttpRequestMessage(HttpMethod.Get, Path + "?current=false&account=another")
        {
            Content = JsonContent.Create(new { account = "another", current = false })
        };
        using var response = await current.SendAsync(request);
        response.EnsureSuccessStatusCode();
        var data = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(expected.Select(row => row.GetRawText()),
            data.GetProperty("sessions").EnumerateArray().Select(row => row.GetRawText()));
    }

    [Fact]
    public async Task OwnDevicesAreListedThisOneFirstThenByActivityWithNothingElse()
    {
        await using var site = new AccountSite();
        using var mac = await Device(site, Maya, Mac, "sign-up");
        site.Clock.Advance(TimeSpan.FromHours(1));
        using var phone = await Device(site, Maya, Phone);
        using var other = await Device(site, Omar, Mac, "sign-up");
        site.Clock.Advance(TimeSpan.FromHours(1));

        var seen = await List(mac);

        Assert.Equal(["Chrome on Mac", "Safari on iPhone"], seen.Select(d => d.GetProperty("name").GetString()));
        Assert.Equal(["computer", "phone"], seen.Select(d => d.GetProperty("kind").GetString()));
        Assert.Equal([true, false], seen.Select(d => d.GetProperty("current").GetBoolean()));
        Assert.All(seen, d => Assert.Equal(["name", "kind", "place", "lastActiveAt", "current"],
            d.EnumerateObject().Select(x => x.Name)));
        // The request itself refreshed this browser; the other keeps its sign-in time.
        Assert.Equal(TimeSpan.FromHours(1), seen[0].GetProperty("lastActiveAt").GetDateTimeOffset() -
            seen[1].GetProperty("lastActiveAt").GetDateTimeOffset());
        Assert.Equal("Safari on iPhone", (await List(phone))[0].GetProperty("name").GetString());
    }

    [Fact]
    public async Task ABusyBrowserWritesItsLastUseAtMostEveryFiveMinutes()
    {
        await using var site = new AccountSite();
        using var mac = await Device(site, Maya, Mac, "sign-up");
        var signedIn = (await List(mac))[0].GetProperty("lastActiveAt").GetDateTimeOffset();
        async Task<TimeSpan> After(int seconds)
        {
            site.Clock.Advance(TimeSpan.FromSeconds(seconds));
            return (await List(mac))[0].GetProperty("lastActiveAt").GetDateTimeOffset() - signedIn;
        }

        Assert.Equal(TimeSpan.Zero, await After(299));
        Assert.Equal(TimeSpan.FromMinutes(5), await After(1));
        Assert.Equal(TimeSpan.FromMinutes(5), await After(299));
    }

    [Fact]
    public async Task SignedOutAndExpiredSessionsAreNotListed()
    {
        await using var site = new AccountSite();
        using var idle = await Device(site, Maya, Phone, "sign-up");
        using var gone = await Device(site, Maya, Phone);
        (await gone.PostAsync("/api/auth/sign-out", null)).EnsureSuccessStatusCode();
        site.Clock.Advance(TimeSpan.FromDays(30));
        using var mac = await Device(site, Maya, Mac);

        Assert.Single(await List(mac));
    }

    [Fact]
    public async Task AVisitorIsRefusedAndTheAnswerIsNeverCached()
    {
        await using var site = new AccountSite();
        using var visitor = site.Browser();
        using var refused = await visitor.GetAsync(Path);
        Assert.Equal(HttpStatusCode.Unauthorized, refused.StatusCode);
        Assert.Equal("application/problem+json", refused.Content.Headers.ContentType!.MediaType);
        Assert.False(refused.Headers.Contains("Set-Cookie"));

        using var mac = await Device(site, Maya, Mac, "sign-up");
        using var listed = await mac.GetAsync(Path + "?account=someone-else&current=false");
        Assert.True(listed.Headers.CacheControl!.NoStore);
        Assert.Contains("Cookie", listed.Headers.Vary);
    }

    [Fact]
    public async Task TheLogNamesNoDevice()
    {
        var log = new LoggingTests.Capture(_ => { });
        await using var site = new AccountSite(log: log);
        using var mac = await Device(site, Maya, Mac, "sign-up");

        await List(mac);

        var captured = string.Join("\n", log.Records.Select(r => r.Text + " " + string.Join(" ", r.Fields.Values))
            .Concat(log.Spans.SelectMany(span => span.TagObjects).Select(tag => $"{tag.Key}={tag.Value}")));
        Assert.DoesNotContain("Chrome on Mac", captured);
        Assert.DoesNotContain("Macintosh", captured);
    }

    [Trait("Category", "Scale")]
    [Fact]
    public async Task TwoHundredWarmReadsMeetTheServerBudget()
    {
        await using var site = new AccountSite();
        using var mac = await Device(site, Maya, Mac, "sign-up");
        var samples = new List<double>();
        for (var i = 0; i < 230; i++)
        {
            if (i % 50 == 0) site.Clock.Advance(TimeSpan.FromMinutes(1));
            var started = System.Diagnostics.Stopwatch.GetTimestamp();
            (await mac.GetAsync(Path)).EnsureSuccessStatusCode();
            if (i >= 30) samples.Add(System.Diagnostics.Stopwatch.GetElapsedTime(started).TotalMilliseconds);
        }
        samples.Sort();
        if (Environment.GetEnvironmentVariable("OGGIO_PERF") == "1")
            Assert.True(samples[189] <= 50, $"sessions p95 {samples[189]:F1} ms exceeds 50 ms.");
    }
}
