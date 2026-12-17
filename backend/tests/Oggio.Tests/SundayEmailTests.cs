// Acceptance Test
// Traces to: L2-186, L2-190
// Description: The Sunday look-ahead leaves once at 18:00 local with Ahead's own Monday to Sunday, apart from the morning email.
using System.Net;
using System.Net.Http.Json;
using Oggio.Api.Email;
using Oggio.Domain;
using static Oggio.Tests.MorningEmailTests;

namespace Oggio.Tests;

public class SundayEmailTests
{
    /// <summary>A family with only the weekly switch on, turned on the Thursday before.</summary>
    private static async Task<Morning> Weekly()
    {
        var family = new Morning();
        await family.Start();
        await family.Change(new { emailPick = false, weeklyLookAhead = true });
        return family;
    }

    [Fact]
    public async Task OneLookAheadLeavesOnSundayAtSixWithAheadsOwnWeek()
    {
        await using var family = await Weekly();
        await family.Week(20, "Family swim", 22, 25);

        await family.RunAt(At(20, 17, 59));
        Assert.Empty(family.Outbox.Sent);
        await family.RunAt(At(20, 18, 0));
        await family.RunAt(At(20, 18, 1));
        await family.RunAt(At(20, 18, 40));

        var mail = Assert.Single(family.Outbox.Sent);
        var ahead = (await family.Browser.GetFromJsonAsync<OutingDay[]>("/api/forecast?days=30"))!
            .Skip(1).Take(7).ToArray();
        Assert.Equal(new DateOnly(2026, 12, 21), ahead[0].Date);
        Assert.Equal($"Your week ahead: {ahead.Count(d => d.Picks.Length > 0)} good days", mail.Subject);
        var at = 0;
        foreach (var day in ahead)
        {
            var line = day.Picks.FirstOrDefault() is { } pick
                ? $"{day.Date.DayOfWeek} {day.Date.Day} December: {pick.Title}, {pick.Venue} ({day.Confidence})"
                : $"{day.Date.DayOfWeek} {day.Date.Day} December: A day at home";
            var found = mail.Text.IndexOf(line, at, StringComparison.Ordinal);
            Assert.True(found >= 0, line + "\n" + mail.Text);
            at = found + line.Length;
        }
        Assert.Contains("See the week: https://oggio.ca/ahead", mail.Text);
        Assert.Contains(">See the week</a>", mail.Html);
        Assert.Contains("You get this because you turned on Oggio’s Sunday look-ahead.", mail.Text);
        Assert.Contains("/unsubscribe?t=", mail.Text);
        Assert.True(mail.Headers.ContainsKey("List-Unsubscribe-Post"));
        // No names and no times of day: the week is still firming up.
        foreach (var absent in new[] { "Maya", "Leo", " AM", " PM" })
        {
            Assert.DoesNotContain(absent, mail.Text);
            Assert.DoesNotContain(absent, mail.Subject);
        }
    }

    [Theory]
    [InlineData(2026, 11, 1, -5)]
    [InlineData(2027, 3, 14, -4)]
    public void SixIsLocalOnTheSundaysTheClocksChange(int year, int month, int day, int offset)
    {
        var due = MorningEmailJob.SendAt(new(year, month, day), new(18, 0), TimeZoneInfo.FindSystemTimeZoneById("America/Toronto"));

        Assert.Equal(new DateTimeOffset(year, month, day, 18, 0, 0, TimeSpan.FromHours(offset)), due);
    }

    [Fact]
    public async Task AWeekWithNoPickSendsNothing()
    {
        await using var family = await Weekly();

        await family.RunAt(At(20, 18, 0));

        Assert.Empty(family.Outbox.Sent);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(5)]
    public async Task SwitchedOnAtOrAfterSixItWaitsForTheNextSunday(int minutes)
    {
        await using var family = await Weekly();
        await family.Change(new { weeklyLookAhead = false });
        family.Site.Clock.Set(At(20, 18, minutes));
        await family.Change(new { weeklyLookAhead = true });
        await family.Week(20, "Family swim", 22);

        await family.RunAt(At(20, 18, 6));

        Assert.Empty(family.Outbox.Sent);
        await family.Week(27, "Family swim", 29);
        await family.RunAt(At(27, 18, 0));
        Assert.Single(family.Outbox.Sent);
    }

    [Fact]
    public async Task TurnedOffNothingFollowsAndTheMorningEmailIsUntouched()
    {
        await using var family = await Weekly();
        await family.Change(new { emailPick = true });
        await family.Week(20, "Family swim", 20, 22);
        await family.Change(new { weeklyLookAhead = false });

        await family.RunAt(At(20, 7, 0));
        await family.RunAt(At(20, 18, 0));

        Assert.StartsWith("Today:", Assert.Single(family.Outbox.Sent).Subject);
    }

    [Fact]
    public async Task ATemporaryFailureIsRetriedOnceAWeekOnly()
    {
        await using var family = await Weekly();
        await family.Week(20, "Family swim", 22);
        family.Outbox.Failures = 1;

        await family.RunAt(At(20, 18, 0));
        await family.RunAt(At(20, 18, 10));
        await family.RunAt(At(20, 18, 20));

        Assert.Single(family.Outbox.Sent);
    }
}
