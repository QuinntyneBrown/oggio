// Acceptance Test
// Traces to: L2-154, L2-155, L2-156, L2-157, L2-162, L2-163
// Description: A Google attempt carries only a valid destination through cancellation, the sign-up choice and the saved setup question.
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
namespace Oggio.Tests;

public sealed class AccountReturnTests
{
    private static readonly GooglePerson Guest = new("guest-subject", "guest@example.test");
    private const string Target = "/ahead?range=30&where=North%20York#sunday";
    private const string Encoded = "%2Fahead%3Frange%3D30%26where%3DNorth%2520York%23sunday";

    [Fact]
    public async Task RetryAndTheNoAccountChoiceCarryOnlyTheDestinationFromTheAttempt()
    {
        await using var site = new AccountSite();
        using var browser = site.Browser();
        foreach (var mode in new[] { "sign-in", "sign-up" })
        {
            var sent = await AccountSite.Start(browser, mode, Target);
            using var cancelled = await browser.GetAsync("/auth/google/callback?error=access_denied&return=/plans&state=" + sent["state"]);
            Assert.Equal($"/{mode}?state=cancelled&return={Encoded}", cancelled.Headers.Location?.OriginalString);
            using var replay = await browser.GetAsync("/auth/google/callback?error=access_denied&return=/plans&state=" + sent["state"]);
            Assert.Equal("/sign-in?state=error", replay.Headers.Location?.OriginalString);
        }
        Assert.Equal(0, site.Google.Calls);
        site.Google.Status = HttpStatusCode.BadRequest;
        Assert.Equal("/sign-in?state=error&return=" + Encoded, await site.SignIn(browser, Guest, returnTo: Target));
        site.Google.Status = HttpStatusCode.OK;
        Assert.Equal("/sign-in?state=no-account&return=" + Encoded, await site.SignIn(browser, Guest, returnTo: Target));
        var calls = site.Google.Calls;
        var pendingVersion = await AccountSite.PendingVersion(browser);
        using var accepted = await browser.PostAsJsonAsync("/api/auth/pending/accept?return=/plans", new { pendingVersion });
        Assert.Equal("/setup/about?return=" + Encoded, (await accepted.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("next").GetString());
        Assert.Equal(calls, site.Google.Calls);
    }

    [Fact]
    public async Task AnotherBrowserResumesTheActualQuestionOrHouseholdEditWithTheDestinationIntact()
    {
        await using var site = new AccountSite();
        using var first = site.Browser();
        await site.SignIn(first, Guest, "sign-up");
        (await first.PutAsJsonAsync("/api/steps/about", new { name = "Ada", home = "solo" })).EnsureSuccessStatusCode();
        using var second = site.Browser();
        Assert.Equal("/setup/faith?return=" + Encoded, await site.SignIn(second, Guest, returnTo: Target));
        await AccountSignInTests.Finish(second);
        Assert.Equal(Target, await site.SignIn(first, Guest, returnTo: Target));
        (await first.PutAsJsonAsync("/api/steps/about?returnToHousehold=true", new { name = "Ada", home = "family" }))
            .EnsureSuccessStatusCode();
        Assert.Equal("/household/edit/partner?return=" + Encoded, await site.SignIn(second, Guest, returnTo: Target));
    }

    [Fact]
    public async Task PublicPagesCanOpenBeforeSetup()
    {
        await using var site = new AccountSite();
        using var browser = site.Browser();
        await site.SignIn(browser, Guest, "sign-up");
        foreach (var page in new[] { "/account#devices", "/share/event/0123456789abcdef", "/share/film/-33856", "/explore", "/terms", "/privacy", "/unavailable" })
            Assert.Equal(page, await site.SignIn(browser, Guest, returnTo: page));
    }

    [Fact]
    public async Task OnlyKnownPathsWithWellFormedQueriesAndFragmentsCanBeSavedOrFollowed()
    {
        await using var site = new AccountSite();
        using var browser = site.Browser();
        await site.SignIn(browser, Guest, "sign-up");
        await AccountSignInTests.Finish(browser);
        var longest = "/plans?" + new string('x', 249);
        foreach (var valid in new[] { longest, "/household/edit/children/10/name", "/setup/commitments", "/household/edit/location",
            "/ahead?range=90#december", "/forecast", "/commitments" })
            Assert.Equal(valid, await site.SignIn(browser, Guest, returnTo: valid));

        await using var db = site.Database();
        foreach (var bad in new[] { longest + "x", "/today/../sign-in", "/plans/missing", "/plans/", "/share", "/share/event/short", "/share/film/dune", "/share/film/--24", "/account/../auth/google/callback",
            "/setup/unknown", "/household/edit/children/11/name", "/household/edit/children/0/name", "/household/edit/missing",
            "/today/%2e%2e/sign-up", "/plans//elsewhere", "/%2Foutside.example", "/today/%252E%252E/sign-in",
            "/today?x=%5c", "/today#%0a", "/today?x=%zz", "/today?x=%FF", "/today?x=two words", "/today#%00" })
        {
            site.Clock.Advance(TimeSpan.FromMinutes(1));
            var sent = await AccountSite.Start(browser, returnTo: bad);
            Assert.Null((await db.AuthAttempts.AsNoTracking().SingleAsync(x => !x.Used)).ReturnTo);
            site.Google.Answer(Guest, sent["nonce"]);
            using var answer = await browser.GetAsync($"/auth/google/callback?code=fixture-{site.Google.Calls}&state={sent["state"]}");
            Assert.Equal("/today", answer.Headers.Location?.OriginalString);
        }
    }
}
