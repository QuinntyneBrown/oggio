// Acceptance Test
// Traces to: L2-241
// Description: A plan added for today from a pick changes nothing about the morning email.
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Oggio.Domain;
using static Oggio.Tests.MorningEmailTests;

namespace Oggio.Tests;

public sealed class MorningEmailTodayPlanTests
{
    [Fact]
    public async Task ATodayPlanOverThePickDoesNotTakeItOutOfTheEmail()
    {
        await using var morning = await new Morning().Start();
        await morning.Listings("Family swim");
        var start = morning.Site.Clock.GetUtcNow();
        await using (var db = morning.Site.Database())
        {
            var row = await db.Families.SingleAsync();
            var family = JsonSerializer.Deserialize<Household>(row.Data)!;
            // The whole of the 18th, so it covers every start of the swim.
            var day = new DateOnly(2026, 12, 18);
            var plan = new TodayPlan(Guid.NewGuid(), "Away all day", "Elsewhere", day,
                new(2026, 12, 18, 6, 0, 0, TimeSpan.FromHours(-5)), new(2026, 12, 18, 23, 0, 0, TimeSpan.FromHours(-5)),
                "event", "https://example.org/away", 0);
            row.Data = JsonSerializer.Serialize(family with { TodayPlans = [plan] });
            await db.SaveChangesAsync();
        }

        await morning.RunAt(new(2026, 12, 18, 7, 0, 0, TimeSpan.FromHours(-5)));

        Assert.Contains("Family swim", Assert.Single(morning.Outbox.Sent).Subject);
    }
}
