// Acceptance Test
// Traces to: L2-153, L2-160, L2-165, L2-069, L2-219
// Description: Follow household answers, plans, cookies and concurrent edits across account sign-up, sign-out and household-only deletion.
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Oggio.Infrastructure;
namespace Oggio.Tests;

public sealed class AccountHouseholdTests
{
    private static readonly GooglePerson Maya = new("family-member", "maya@example.test");
    private static readonly GooglePerson Rae = new("another-member", "rae@example.test", "Rae");

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task ANewAccountCannotClaimAnotherAccountsHouseholdAfterSignOut(bool lent)
    {
        await using var site = new AccountSite();
        using var home = site.Browser();
        await site.SignIn(home, Maya, "sign-up");
        await AccountSignInTests.Finish(home);
        using var phone = site.Browser();
        var shared = lent ? phone : home;
        if (lent) await site.SignIn(shared, Maya);
        var original = await shared.GetStringAsync("/api/household");
        (await shared.PostAsync("/api/auth/sign-out", null)).EnsureSuccessStatusCode();
        Assert.Equal(original, await shared.GetStringAsync("/api/household"));

        using var registered = await site.Return(shared, Rae, "sign-up");
        Assert.Equal("/setup/about", registered.Headers.Location?.OriginalString);
        Assert.DoesNotContain(registered.Headers.GetValues("Set-Cookie"), cookie => cookie.StartsWith("__Host-oggio="));
        await using var db = site.Database();
        Assert.Equal(2, await db.Accounts.Select(a => a.HouseholdId).Distinct().CountAsync());
        Assert.Equal(2, await db.Families.CountAsync());
        (await shared.DeleteAsync("/api/household")).EnsureSuccessStatusCode();
        (await shared.PostAsync("/api/auth/sign-out", null)).EnsureSuccessStatusCode();
        Assert.Equal(original, await shared.GetStringAsync("/api/household"));
        Assert.Equal("/today", await site.SignIn(shared, Maya));
    }

    [Fact]
    public async Task TwoConcurrentRegistrationsCanOnlyAssignAnAnonymousHouseholdOnce()
    {
        await using var site = new AccountSite();
        using var first = site.Browser();
        using var opened = await first.PostAsync("/api/household", null);
        using var second = site.Browser();
        second.DefaultRequestHeaders.Add("Cookie", Assert.Single(opened.Headers.GetValues("Set-Cookie")).Split(';')[0]);
        (await first.PutAsJsonAsync("/api/steps/about", new { name = "Ben", home = "solo" })).EnsureSuccessStatusCode();
        Assert.Equal(await first.GetStringAsync("/api/household"), await second.GetStringAsync("/api/household"));
        Assert.Equal("/sign-in?state=no-account", await site.SignIn(first, Maya));
        Assert.Equal("/sign-in?state=no-account", await site.SignIn(second, Rae));
        async Task<string?> Register(HttpClient browser)
        {
            var pendingVersion = await AccountSite.PendingVersion(browser);
            using var accepted = await browser.PostAsJsonAsync("/api/auth/pending/accept", new { pendingVersion });
            var response = await accepted.EnsureSuccessStatusCode().Content.ReadFromJsonAsync<JsonElement>();
            return response.GetProperty("next").GetString();
        }
        var paths = await Task.WhenAll(Register(first), Register(second));
        Assert.Equal(["/setup/about", "/setup/faith"], paths.Order());
        await using var db = site.Database();
        Assert.Equal(2, await db.Accounts.Select(a => a.HouseholdId).Distinct().CountAsync());
        Assert.Equal(2, await db.Families.CountAsync());
    }

    [Fact]
    public async Task ACreationLimitDoesNotLeaveAnAccountOrPreventAFreshSignUp()
    {
        await using var site = new AccountSite();
        for (var i = 0; i < 10; i++)
        {
            using var other = site.Browser();
            (await other.PostAsync("/api/household", null)).EnsureSuccessStatusCode();
        }
        using var browser = site.Browser();
        using var refused = await site.Return(browser, Maya, "sign-up");
        Assert.Equal(HttpStatusCode.TooManyRequests, refused.StatusCode);
        Assert.NotNull(refused.Headers.RetryAfter);
        await using var db = site.Database();
        Assert.Equal(0, await db.Accounts.CountAsync());
        Assert.Equal(0, await db.AccountSessions.CountAsync());
        Assert.Equal(10, await db.Families.CountAsync());
        site.Clock.Advance(TimeSpan.FromMinutes(1));
        Assert.Equal("/setup/about", await site.SignIn(browser, Maya, "sign-up"));
    }

    [Fact]
    public async Task AFailedSessionWriteRollsBackTheProfileAndNewHousehold()
    {
        await using var site = new AccountSite();
        using var browser = site.Browser();
        await using var db = site.Database();
        await db.Database.ExecuteSqlRawAsync("DROP TABLE AccountSessions");
        using var failed = await site.Return(browser, Maya, "sign-up");
        Assert.Equal(HttpStatusCode.InternalServerError, failed.StatusCode);
        Assert.False(failed.Headers.Contains("Set-Cookie"));
        Assert.Equal(0, await db.Accounts.CountAsync());
        Assert.Equal(0, await db.Families.CountAsync());
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task AFailedRestartCannotLeaveAnOrphanOrReplaceAnotherBrowsersFirstSave(bool raced)
    {
        await using var site = new AccountSite();
        using var browser = site.Browser();
        await site.SignIn(browser, Maya, "sign-up");
        (await browser.DeleteAsync("/api/household")).EnsureSuccessStatusCode();
        await using var db = site.Database();
        // Simulate an account update that cannot be persisted, or a concurrent winner.
        if (raced)
        {
            await db.Database.ExecuteSqlRawAsync("""
                CREATE TRIGGER race AFTER INSERT ON Families BEGIN
                    UPDATE Accounts SET HouseholdId = 'first-save';
                END;
                """);
        }
        else
        {
            await db.Database.ExecuteSqlRawAsync("""
                CREATE TRIGGER refuse BEFORE UPDATE OF HouseholdId ON Accounts BEGIN
                    SELECT RAISE(ABORT, 'unavailable');
                END;
                """);
        }
        using var failed = await browser.PostAsync("/api/household", null);
        Assert.Equal(raced ? HttpStatusCode.Conflict : HttpStatusCode.InternalServerError, failed.StatusCode);
        Assert.False(failed.Headers.Contains("Set-Cookie"));
        Assert.Equal(0, await db.Families.CountAsync());
        Assert.Null((await db.Accounts.SingleAsync()).HouseholdId);
    }

    [Theory]
    [InlineData(false, "/setup/commitments")]
    [InlineData(true, "/today")]
    public async Task OptionalSignUpKeepsAllSevenGroupsAndTheWeeklyPlan(bool complete, string destination)
    {
        await using var site = new AccountSite();
        using var browser = site.Browser();
        (await browser.PostAsync("/api/household", null)).EnsureSuccessStatusCode();
        async Task Save(string key, object answer)
        {
            using var saved = await browser.PutAsJsonAsync("/api/steps/" + key, answer);
            saved.EnsureSuccessStatusCode();
        }
        await Save("about", new { name = "Ada", home = "family" });
        await Save("partner", new { name = "Luca", age = 38, interests = new[] { "Cooking" } });
        await Save("children", new { children = new[] { new { name = "Leo", age = 8, interests = new[] { "Swimming" } } } });
        await Save("faith", new { faith = (string?)null });
        await Save("location", new { place = "Toronto" });
        await Save("driving", new { cars = 1, minutes = 25 });
        var plan = new { name = "Choir", day = "Monday", start = "09:00", end = "10:00", who = "Leo" };
        (await browser.PostAsJsonAsync("/api/commitments", plan)).EnsureSuccessStatusCode();
        if (complete) await Save("commitments", new { });
        var state = await browser.GetStringAsync("/api/household");
        var plans = await browser.GetStringAsync("/api/commitments");
        Assert.Contains("Choir", plans);
        await using var db = site.Database();
        var before = await db.Families.AsNoTracking().SingleAsync();
        Assert.Equal(0, await db.Accounts.CountAsync());
        Assert.Equal(0, await db.AccountSessions.CountAsync());
        Assert.Equal(0, await db.AuthAttempts.CountAsync());
        Assert.Equal(0, await db.PendingIdentities.CountAsync());
        Assert.Equal(0, site.Google.Calls);

        using var signedIn = await site.Return(browser, Maya, "sign-up");
        Assert.Equal(destination, signedIn.Headers.Location?.OriginalString);
        var account = await db.Accounts.SingleAsync();
        Assert.Equal(before.Id, account.HouseholdId);
        Assert.Equal(before.Data, (await db.Families.AsNoTracking().SingleAsync()).Data);
        Assert.Equal(["client_id", "client_secret", "code", "code_verifier", "grant_type", "redirect_uri"],
            Assert.Single(site.Google.Exchanges).Keys.Order());
        Assert.Equal(state, await browser.GetStringAsync("/api/household"));
        Assert.Equal(plans, await browser.GetStringAsync("/api/commitments"));
        (await browser.PostAsync("/api/auth/sign-out", null)).EnsureSuccessStatusCode();
        Assert.Equal(HttpStatusCode.Unauthorized, (await browser.GetAsync("/api/account")).StatusCode);
        Assert.Equal(state, await browser.GetStringAsync("/api/household"));
        Assert.Equal(plans, await browser.GetStringAsync("/api/commitments"));
    }

    [Fact]
    public async Task OverlappingGroupedWritesFromTwoSignedInBrowsersReturn409AndKeepTheFirstSave()
    {
        await using var site = new AccountSite();
        using var home = site.Browser();
        await site.SignIn(home, Maya, "sign-up");
        var race = new BeforeSave();
        await using var paused = site.WithWebHostBuilder(builder => builder.ConfigureServices(services =>
            services.ConfigureDbContext<FamilyDb>(options => options.AddInterceptors(race))));
        using var phone = paused.CreateClient(new() { BaseAddress = new Uri(AccountSite.Origin), AllowAutoRedirect = false });
        await site.SignIn(phone, Maya);
        race.Write = async () =>
        {
            using var won = await home.PutAsJsonAsync("/api/steps/about", new { name = "Ada", home = "family" });
            won.EnsureSuccessStatusCode();
        };
        using var lost = await phone.PutAsJsonAsync("/api/steps/about", new { name = "Ben", home = "solo" });
        Assert.Equal(HttpStatusCode.Conflict, lost.StatusCode);
        foreach (var browser in new[] { home, phone })
        {
            var state = await browser.GetFromJsonAsync<JsonElement>("/api/household");
            Assert.Equal("partner", state.GetProperty("next").GetString());
            Assert.Equal("Ada", state.GetProperty("steps")[0].GetProperty("values")[0].GetString());
        }
    }

    // Let the first browser save after the phone reads its version, before SQLite receives its write.
    private sealed class BeforeSave : SaveChangesInterceptor
    {
        public Func<Task>? Write { get; set; }

        public override async ValueTask<InterceptionResult<int>> SavingChangesAsync(DbContextEventData eventData,
            InterceptionResult<int> result, CancellationToken cancellationToken = default)
        {
            if (Write != null) await Write();
            return result;
        }
    }

    [Theory]
    [InlineData(true, false)]
    [InlineData(false, false)]
    [InlineData(false, true)]
    public async Task DeletingTheAccountsHouseholdNeverOpensOrReplacesTheBrowsersOtherHousehold(bool deleteHere, bool signInAgain)
    {
        await using var site = new AccountSite();
        using var home = site.Browser();
        await site.SignIn(home, Maya, "sign-up");
        await AccountSignInTests.Finish(home);
        using var phone = site.Browser();
        (await phone.PostAsync("/api/household", null)).EnsureSuccessStatusCode();
        (await phone.PutAsJsonAsync("/api/steps/about", new { name = "Ben", home = "solo" })).EnsureSuccessStatusCode();
        var original = await phone.GetStringAsync("/api/household");
        Assert.Equal("/today", await site.SignIn(phone, Maya));
        Assert.Equal(await home.GetStringAsync("/api/household"), await phone.GetStringAsync("/api/household"));

        using var deleted = await (deleteHere ? phone : home).DeleteAsync("/api/household");
        Assert.Equal(HttpStatusCode.NoContent, deleted.StatusCode);
        foreach (var browser in new[] { home, phone })
        {
            Assert.Equal(HttpStatusCode.OK, (await browser.GetAsync("/api/account")).StatusCode);
            Assert.Equal(HttpStatusCode.Unauthorized, (await browser.GetAsync("/api/household")).StatusCode);
        }
        await using (var db = site.Database())
        {
            Assert.Null((await db.Accounts.SingleAsync()).HouseholdId);
            Assert.Single(await db.Families.ToListAsync());
            Assert.Equal(2, await db.AccountSessions.CountAsync(s => s.EndedAt == null));
        }

        // A deliberate restart opens a fresh household on the account, never Ben's answers.
        if (signInAgain)
        {
            (await phone.PostAsync("/api/auth/sign-out", null)).EnsureSuccessStatusCode();
            Assert.Equal(original, await phone.GetStringAsync("/api/household"));
            Assert.Equal("/setup/about", await site.SignIn(phone, Maya));
        }
        using var restart = await phone.PostAsync("/api/household", null);
        var fresh = await restart.EnsureSuccessStatusCode().Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("about", fresh.GetProperty("next").GetString());
        Assert.Equal(await home.GetStringAsync("/api/household"), await phone.GetStringAsync("/api/household"));
        (await phone.PostAsync("/api/auth/sign-out", null)).EnsureSuccessStatusCode();
        Assert.Equal(original, await phone.GetStringAsync("/api/household"));
    }
}
