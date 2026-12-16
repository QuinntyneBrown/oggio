// Acceptance Test
// Traces to: L2-207, L2-218, L2-219
// Description: Closing an account removes it, its household and everything recorded about it, in one go, and a retry is safe.
using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Oggio.Api.Email;
using Oggio.Infrastructure;

namespace Oggio.Tests;

public sealed class DeleteAccountTests
{
    private static readonly GooglePerson Maya = new("delete-maya", "maya@example.test");
    private static readonly GooglePerson Omar = new("delete-omar", "omar@example.test", "Omar Haddad");

    private static async Task<HttpClient> Family(AccountSite site, GooglePerson person, string mode = "sign-up")
    {
        var browser = site.Browser();
        await site.SignIn(browser, person, mode);
        (await browser.PostAsync("/api/household", null)).EnsureSuccessStatusCode();
        return browser;
    }

    private static Task<HttpResponseMessage> Delete(HttpClient browser, string? key)
    {
        var request = new HttpRequestMessage(HttpMethod.Delete, "/api/account");
        if (key != null) request.Headers.Add("Idempotency-Key", key);
        return browser.SendAsync(request);
    }

    private static async Task<int[]> Rows(FamilyDb db) =>
    [
        await db.Accounts.CountAsync(), await db.AccountSessions.CountAsync(), await db.PushSubscriptions.CountAsync(),
        await db.EmailSends.CountAsync(), await db.PushSends.CountAsync(), await db.Exports.CountAsync(),
        await db.PendingIdentities.CountAsync(), await db.HouseholdKeys.CountAsync(), await db.Families.CountAsync(),
    ];

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task RecoveryKeepsOnlyTheDeletedIdAndTimeForThirtyFiveDays(bool retry)
    {
        await using var site = new AccountSite();
        using var maya = await Family(site, Maya);
        await using var db = site.Database();
        var id = (await db.Accounts.SingleAsync()).Id;
        var deleted = site.Clock.GetUtcNow();
        using var result = await Delete(maya, retry ? Guid.NewGuid().ToString() : null);
        Assert.Equal(HttpStatusCode.NoContent, result.StatusCode);
        var job = site.Services.GetRequiredService<ExportJob>();
        site.Clock.Set(deleted.AddDays(1));
        await job.Run(default);
        var marker = await db.DeletionKeys.AsNoTracking().SingleAsync();
        Assert.Equal($"account:{id:N}", marker.KeyHash);
        Assert.Equal(deleted, marker.DeletedAt);
        site.Clock.Set(deleted.AddDays(35).AddSeconds(-1));
        await job.Run(default);
        Assert.True(await db.DeletionKeys.AnyAsync());
        site.Clock.Set(deleted.AddDays(35));
        await job.Run(default);
        Assert.False(await db.DeletionKeys.AnyAsync());
    }

    [Fact]
    public async Task EverythingOfOneAccountGoesAndAnotherKeepsItsOwn()
    {
        await using var site = new AccountSite();
        using var omar = await Family(site, Omar);
        using var mine = await Family(site, Maya);
        using var laptop = site.Browser();
        await site.SignIn(laptop, Maya);
        Guid id;
        int[] others;
        await using (var db = site.Database())
        {
            others = await Rows(db);
            id = db.Accounts.Single(x => x.Email == Maya.Email).Id;
            db.Exports.Add(new ExportRow { Id = Guid.NewGuid(), AccountId = id, Status = "ready", RequestedAt = site.Clock.GetUtcNow(), TokenHash = new string('A', 64), File = [1] });
            db.EmailSends.Add(new EmailSendRow { AccountId = id, Kind = "morning", LocalDate = "2026-12-18", State = "sent" });
            db.PushSends.Add(new PushSendRow { AccountId = id, LocalDate = "2026-12-18", PickKey = "k", Count = 1 });
            var session = db.AccountSessions.First(x => x.AccountId == id).Id;
            db.PushSubscriptions.Add(new PushSubscriptionRow { Id = new string('B', 64), SessionId = session, Endpoint = "https://push.test/1", P256Dh = "p", Auth = "a", CreatedAt = site.Clock.GetUtcNow() });
            await db.SaveChangesAsync();
        }

        using var answer = await Delete(mine, Guid.NewGuid().ToString());

        Assert.Equal(HttpStatusCode.NoContent, answer.StatusCode);
        Assert.True(answer.Headers.CacheControl!.NoStore);
        var cookies = answer.Headers.GetValues("Set-Cookie").ToArray();
        foreach (var name in new[] { "__Host-oggio-session=;", "__Host-oggio-account=;", "__Host-oggio=;" })
            Assert.Contains(cookies, cookie => cookie.StartsWith(name) && cookie.Contains("max-age=0"));
        await using var after = site.Database();
        Assert.Equal([1, 1, 0, 0, 0, 0, 0], (await Rows(after)).Take(7));
        Assert.Equal(1, await after.Families.CountAsync());
        Assert.Equal(Omar.Email, after.Accounts.Single().Email);
        Assert.True(others[0] == 2);
        Assert.Equal(HttpStatusCode.Unauthorized, (await laptop.GetAsync("/api/account")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await laptop.GetAsync("/api/household")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await omar.GetAsync("/api/household")).StatusCode);
    }

    [Fact]
    public async Task ARetryWithTheSameKeyAnswersAsDoneAndNoOtherKeyDoes()
    {
        await using var site = new AccountSite();
        using var maya = await Family(site, Maya);
        var key = Guid.NewGuid().ToString();
        (await Delete(maya, key)).EnsureSuccessStatusCode();

        Assert.Equal(HttpStatusCode.NoContent, (await Delete(maya, key)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await Delete(maya, Guid.NewGuid().ToString())).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await Delete(maya, null)).StatusCode);
        site.Clock.Set(site.Clock.GetUtcNow().AddHours(24));
        Assert.Equal(HttpStatusCode.Unauthorized, (await Delete(maya, key)).StatusCode);
        await using var db = site.Database();
        Assert.DoesNotContain(key, db.DeletionKeys.Select(x => x.KeyHash).ToList());
    }

    [Fact]
    public async Task TheSameGooglePersonStartsAfresh()
    {
        await using var site = new AccountSite();
        using var maya = await Family(site, Maya);
        Guid first;
        string old;
        await using (var db = site.Database()) (first, old) = (db.Accounts.Single().Id, db.Families.Single().Id);
        (await Delete(maya, Guid.NewGuid().ToString())).EnsureSuccessStatusCode();

        using var again = site.Browser();
        await site.SignIn(again, Maya, "sign-up");

        await using var after = site.Database();
        var account = after.Accounts.Single();
        Assert.NotEqual(first, account.Id);
        // A new account opens a new, unanswered household: nothing of the old one returns.
        Assert.NotEqual(old, account.HouseholdId);
        Assert.DoesNotContain(after.Families.ToList(), family => family.Id == old);
        Assert.False(account.EmailPick || account.WeeklyLookAhead);
    }

    [Fact]
    public async Task AFailureRemovesNothing()
    {
        await using var site = new AccountSite();
        using var maya = await Family(site, Maya);
        await using (var broken = site.Database()) await broken.Database.ExecuteSqlRawAsync("DROP TABLE DeletionKeys");

        using var answer = await Delete(maya, Guid.NewGuid().ToString());

        Assert.Equal(HttpStatusCode.ServiceUnavailable, answer.StatusCode);
        await using var db = site.Database();
        Assert.Equal((1, 1, 1), (await db.Accounts.CountAsync(), await db.AccountSessions.CountAsync(), await db.Families.CountAsync()));
    }

    [Fact]
    public async Task ItTakesNoBodyAndNoForeignOrigin()
    {
        await using var site = new AccountSite();
        using var maya = await Family(site, Maya);
        var body = new HttpRequestMessage(HttpMethod.Delete, "/api/account") { Content = JsonContent.Create(new { id = 1 }) };
        Assert.Equal(HttpStatusCode.RequestEntityTooLarge, (await maya.SendAsync(body)).StatusCode);
        var foreign = new HttpRequestMessage(HttpMethod.Delete, "/api/account");
        foreign.Headers.Add("Origin", "https://elsewhere.test");
        Assert.Equal(HttpStatusCode.Forbidden, (await maya.SendAsync(foreign)).StatusCode);
        await using var db = site.Database();
        Assert.Equal(1, await db.Accounts.CountAsync());
    }
}
