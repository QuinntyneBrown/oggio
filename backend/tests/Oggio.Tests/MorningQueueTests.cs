// Acceptance Test
// Traces to: L2-183, L2-184, L2-193, L2-194, L2-196
// Description: Build all messages due together, hand off at most 100 a minute and recheck consent when a new worker resumes the queue.
using System.Diagnostics;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Oggio.Api.Email;
using Oggio.Infrastructure;
using Xunit.Abstractions;
using static Oggio.Tests.MorningEmailTests;

namespace Oggio.Tests;

public sealed class MorningQueueTests(ITestOutputHelper output)
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task ANewWorkerChecksTheLatestChoiceBeforeResuming(bool cancel)
    {
        await using var family = await new Morning().Start();
        await family.Listings("Family swim");
        var instant = At(18, 7, 0);
        family.Site.Clock.Set(instant);
        using var mailScope = family.Site.Services.CreateScope();
        var allowance = mailScope.ServiceProvider.GetRequiredService<MailAllowance>();
        while (await allowance.TryTake()) { }
        await family.RunAt(instant);
        await using var db = family.Site.Database();
        Assert.Equal("queued", (await db.EmailSends.AsNoTracking().SingleAsync()).State);

        if (cancel) await family.Change(new { emailPick = false });
        else await db.Accounts.ExecuteUpdateAsync(set => set.SetProperty(x => x.Email, "current@example.test"));
        family.Site.Clock.Advance(TimeSpan.FromMinutes(1));
        var next = ActivatorUtilities.CreateInstance<MorningEmailJob>(family.Site.Services);
        using (next)
        {
            await next.Run(default);
            await next.Run(default);
        }
        if (cancel) Assert.Empty(family.Outbox.Sent);
        else Assert.Equal("current@example.test", Assert.Single(family.Outbox.Sent).To);
        Assert.Equal(cancel ? "skipped" : "sent", (await db.EmailSends.AsNoTracking().SingleAsync()).State);
    }

    [Fact]
    [Trait("Category", "Scale")]
    public async Task SimultaneousMorningPicksArePreparedEvenWhenTheRelayIsFull()
    {
        var count = Environment.GetEnvironmentVariable("OGGIO_MAIL_LOAD") == "1" ? 10_000 : 102;
        await using var family = new Morning();
        await family.Start();
        await family.Listings("Family swim");
        await using var db = family.Site.Database();
        var template = await db.Families.AsNoTracking().SingleAsync();
        var consent = family.Site.Clock.GetUtcNow();
        for (var i = 1; i < count; ++i)
        {
            var key = Guid.NewGuid().ToString("N");
            db.Families.Add(new FamilyRow { Id = key, Data = template.Data, Version = Guid.NewGuid() });
            db.Accounts.Add(new AccountRow
            {
                Id = Guid.NewGuid(), Subject = $"fictional-{i}", Email = $"load-{i}@example.test",
                Name = "Ari", HouseholdId = key, CreatedAt = consent, LastSignInAt = consent,
                EmailPick = true, EmailPickConsentAt = consent,
            });
            if (i % 250 == 0)
            {
                await db.SaveChangesAsync();
                db.ChangeTracker.Clear();
            }
        }
        await db.SaveChangesAsync();
        db.ChangeTracker.Clear();

        var started = Stopwatch.StartNew();
        await family.RunAt(At(18, 7, 0));
        started.Stop();
        var sent = await db.EmailSends.CountAsync(x => x.State == "sent");
        var queued = await db.EmailSends.CountAsync(x => x.State == "queued");
        output.WriteLine($"Due {count}, handed off {sent}, queued {queued}, elapsed {started.Elapsed.TotalSeconds:F2} s");
        Assert.Equal(100, sent);
        Assert.Equal(100, family.Outbox.Sent.Select(m => m.To).Distinct().Count());
        Assert.Equal(count - sent, queued);
        Assert.True(started.Elapsed <= TimeSpan.FromMinutes(5), "Even the last build should finish within five minutes.");
    }
}
