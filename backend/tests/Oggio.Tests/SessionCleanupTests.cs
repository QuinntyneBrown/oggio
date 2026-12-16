// Acceptance Test
// Traces to: L2-180, L2-200
// Description: A session that ended or expired more than seven days ago is deleted, and no other one is.
using Microsoft.Extensions.DependencyInjection;
using Oggio.Api.Accounts;
using Oggio.Infrastructure;

namespace Oggio.Tests;

public sealed class SessionCleanupTests
{
    [Fact]
    public async Task EndedAndExpiredSessionsGoAfterSevenDays()
    {
        await using var site = new AccountSite();
        using var maya = site.Browser();
        await site.SignIn(maya, new("cleanup-maya", "maya@example.test"), "sign-up");
        var now = site.Clock.GetUtcNow();
        AccountSessionRow Row(string id, int signedIn, int used, int? ended, Guid account) => new()
        {
            Id = id.PadRight(64, '0'), AccountId = account, Device = "Chrome on Mac",
            SignedInAt = now.AddDays(-signedIn), LastActiveAt = now.AddDays(-used),
            EndedAt = ended == null ? null : now.AddDays(-ended.Value),
        };
        await using (var db = site.Database())
        {
            var account = db.Accounts.Single().Id;
            db.AccountSessions.AddRange(
                Row("ENDED-OLD", 20, 9, 8, account), Row("ENDED-NEW", 20, 9, 6, account),
                Row("IDLE-OLD", 50, 38, null, account), Row("IDLE-NEW", 50, 36, null, account),
                Row("LONG-OLD", 98, 1, null, account), Row("LONG-NEW", 96, 1, null, account));
            await db.SaveChangesAsync();
        }

        await using (var scope = site.Services.CreateAsyncScope())
            await scope.ServiceProvider.GetRequiredService<AccountStore>().PurgeSessions(default);

        await using var after = site.Database();
        var left = after.AccountSessions.Select(x => x.Id).ToList().Select(x => x.TrimEnd('0')).ToList();
        Assert.Equal(4, left.Count);
        Assert.DoesNotContain("ENDED-OLD", left);
        Assert.DoesNotContain("IDLE-OLD", left);
        Assert.DoesNotContain("LONG-OLD", left);
        Assert.Contains("ENDED-NEW", left);
        Assert.Contains("IDLE-NEW", left);
        Assert.Contains("LONG-NEW", left);
    }

    // L2-180 criterion 5.
    [Fact]
    public async Task SigningOutMeetsTheServerBudget()
    {
        await using var site = new AccountSite();
        var samples = new List<double>();
        for (var i = 0; i < 25; i++)
        {
            site.Clock.Set(site.Clock.GetUtcNow().AddMinutes(1));
            using var browser = site.Browser();
            await site.SignIn(browser, new("out-maya", "maya@example.test"), i == 0 ? "sign-up" : "sign-in");
            var watch = System.Diagnostics.Stopwatch.StartNew();
            (await browser.PostAsync("/api/auth/sign-out", null)).EnsureSuccessStatusCode();
            samples.Add(watch.Elapsed.TotalMilliseconds);
        }
        // The first five warm the server.
        var measured = samples.Skip(5).Order().ToList();
        if (Environment.GetEnvironmentVariable("OGGIO_PERF") == "1")
            Assert.True(measured[18] <= 500, $"sign-out p95 {measured[18]:F1} ms exceeds 500 ms.");
    }
}
