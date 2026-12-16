// Acceptance Test
// Traces to: L2-212, L2-222
// Description: A hundred exports asked at once go out at a bounded rate that leaves mail for the morning, and the largest household builds quickly.
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Oggio.Api.Accounts;
using Oggio.Api.Email;
using Oggio.Domain;
using Oggio.Infrastructure;

namespace Oggio.Tests;

public sealed class ExportLoadTests
{
    private sealed class Sink : IMailSender
    {
        public int Sent;
        public Task Send(Mail mail, CancellationToken token)
        {
            Interlocked.Increment(ref Sent);
            return Task.CompletedTask;
        }
    }

    private static (AccountSite, Sink) Site()
    {
        var sink = new Sink();
        return (new()
        {
            Settings = new()
            {
                ["Email:Delivery"] = "true", ["Export:Enabled"] = "true",
                ["Email:UnsubscribeKey"] = Convert.ToBase64String(Enumerable.Repeat((byte)9, 32).ToArray()),
            },
            Configure = services => services.AddSingleton<IMailSender>(sink),
        }, sink);
    }

    private static AccountRow Account(int n, DateTimeOffset at, string? household = null) => new()
    {
        Id = Guid.NewGuid(), Subject = $"load-{n}", Email = $"load{n}@example.test", Name = "Load Family",
        HouseholdId = household, CreatedAt = at, LastSignInAt = at,
    };

    [Fact]
    public async Task AHundredExportsLeaveMailForTheMorningAndAllGoWithinTenMinutes()
    {
        var (site, sink) = Site();
        await using var _ = site;
        var start = site.Clock.GetUtcNow();
        await using (var db = site.Database())
        {
            foreach (var account in Enumerable.Range(0, 100).Select(n => Account(n, start)))
            {
                db.Accounts.Add(account);
                db.Exports.Add(new ExportRow { Id = Guid.NewGuid(), AccountId = account.Id, Status = "pending", RequestedAt = start });
            }
            await db.SaveChangesAsync();
        }
        var job = site.Services.GetRequiredService<ExportJob>();
        using var mailScope = site.Services.CreateScope();
        var allowance = mailScope.ServiceProvider.GetRequiredService<MailAllowance>();

        await job.Run(default);
        await job.Run(default);

        // Running again in the same minute sends no more, and most of the minute is still free.
        Assert.Equal(20, sink.Sent);
        var free = 0;
        while (await allowance.TryTake()) free++;
        Assert.Equal(80, free);
        for (var minute = 1; minute <= 5; minute++)
        {
            site.Clock.Set(start.AddMinutes(minute));
            await job.Run(default);
        }
        Assert.Equal(100, sink.Sent);
    }

    [Fact]
    public async Task TheLargestHouseholdBuildsWithinFiveSecondsAndFiveMegabytes()
    {
        var (site, _) = Site();
        await using var __ = site;
        var now = site.Clock.GetUtcNow();
        var long60 = new string('é', 60);
        var answers = new Dictionary<string, string[]> { ["name"] = [long60], ["travel"] = ["60"] };
        for (var child = 1; child <= 10; child++)
        {
            answers[$"child{child}-name"] = [long60];
            answers[$"child{child}-age"] = ["12"];
        }
        var household = new Household(answers, new(43.65, -79.38, "America/Toronto"))
        {
            Plans = [.. Enumerable.Range(0, 30).Select(_ => new Commitment(Guid.NewGuid(), long60, "Monday", "17:00", "18:00", "Everyone", new string('é', 80)))],
            Saved = [.. Enumerable.Range(0, 50).Select(n => new SavedEvent($"listing-{n}", now))],
            SitterBookings = [.. Enumerable.Range(0, 20).Select(n => new SitterBooking(new DateOnly(2026, 12, 18).AddDays(-n), now))],
        };
        var key = new string('C', 64);
        var account = Account(1, now, key);
        await using (var db = site.Database())
        {
            db.Families.Add(new() { Id = key, Data = JsonSerializer.Serialize(household) });
            db.Accounts.Add(account);
            await db.SaveChangesAsync();
        }

        await using var scope = site.Services.CreateAsyncScope();
        var watch = System.Diagnostics.Stopwatch.StartNew();
        var (_, content) = await scope.ServiceProvider.GetRequiredService<ExportBuilder>().Build(account.Id, now, default);
        watch.Stop();

        Assert.True(content.Length is > 10_000 and < 5 * 1024 * 1024, $"{content.Length} bytes");
        Assert.True(watch.Elapsed < TimeSpan.FromSeconds(5), $"{watch.Elapsed.TotalMilliseconds:F0} ms");
    }
}
