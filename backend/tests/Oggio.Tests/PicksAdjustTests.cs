// Acceptance Test
// Traces to: L2-044, L2-049
// Description: Fit the entire round trip around the household's weekly plans.
using Oggio.Application.Outings;
using Oggio.Domain;
using Oggio.Infrastructure;
namespace Oggio.Tests;

public class PicksAdjustTests
{
    private static readonly Household Family = new(new() { ["travel"] = ["30"], ["child1-age"] = ["4"] },
        new(43.65, -79.38, "America/Toronto"));
    private static readonly DateOnly Saturday = new(2026, 7, 11);
    private static readonly DateTimeOffset Now = At(10, 50);
    private static readonly Listing Storytime = Outing(At(14), At(15), Now);

    private static DateTimeOffset At(int hour, int minute = 0) =>
        new(Saturday, new TimeOnly(hour, minute), TimeSpan.FromHours(-4));

    private static Listing Outing(DateTimeOffset start, DateTimeOffset end, DateTimeOffset verified) =>
        new("Storytime", start, end, "Library", 43.65, -79.38, "https://example.org", 0, 4, 12, [], verified);

    [Fact]
    public void RequiresTheRightLocalDatePositiveDurationAndEveryChildWithinTheAgeRange()
    {
        Pick[] Rank(Listing item, int minutes = 30) => Ranking.ForDay(Family, Saturday, Now, [new(item, minutes)]);

        Assert.Single(Rank(Storytime));
        Assert.Empty(Rank(Storytime, 31));
        Assert.Empty(Rank(Storytime with { MinAge = 6 }));
        Assert.Empty(Rank(Storytime with { End = Storytime.Start }));
        Assert.Empty(Rank(Storytime with { End = Storytime.Start.AddMinutes(-1) }));
        Assert.Empty(Rank(Storytime with { Start = Storytime.Start.AddDays(1), End = Storytime.End.AddDays(1) }));
    }

    [Fact]
    public void CanLeaveAtTenFiftyForAnElevenOClockOutingOnlyIfReachable()
    {
        var eleven = Outing(At(11), At(12), Now);
        var picks = Ranking.ForDay(Family, Saturday, Now, [new(eleven, 15), new(eleven, 10)]);
        Assert.Equal(10, Assert.Single(picks).Minutes);
    }

    [Fact]
    public void OnlyTodayRequiresVerificationSinceLocalMidnightAndNoLaterThanNow()
    {
        var yesterday = At(0).AddMinutes(-1).ToUniversalTime();
        var stale = Storytime with { VerifiedAt = yesterday };
        var futureCheck = Storytime with { VerifiedAt = Now.AddMinutes(1) };
        Assert.Empty(Ranking.ForDay(Family, Saturday, Now, [new(stale, 10), new(futureCheck, 10)]));
        var tomorrow = stale with { Start = stale.Start.AddDays(1), End = stale.End.AddDays(1) };
        Assert.Single(Ranking.ForDay(Family, Saturday.AddDays(1), Now, [new(tomorrow, 10)]));
    }

    [Fact]
    public void APlanEndingAtTwoRulesOutATwoOClockPickButLeavesLaterOptions()
    {
        var family = Family with { Plans = [new(Guid.NewGuid(), "Piano", "Saturday", "13:00", "14:00")] };
        var later = Storytime with { Title = "Music", Start = Storytime.Start.AddMinutes(25) };
        var picks = Ranking.ForDay(family, Saturday, Now, [new(Storytime, 10), new(later, 10)]);
        Assert.Equal("Music", Assert.Single(picks).Title);
    }

    [Theory]
    [InlineData("13:39", "15:21", true)]
    [InlineData("13:40", "15:21", false)]
    [InlineData("13:39", "15:20", false)]
    public void AllowsOneMinuteToWalkToStorytimeAndTwentyToEachLesson(string priorEnd, string nextStart, bool fits)
    {
        var family = new Household(new() { ["cars"] = ["None"], ["travel"] = ["5"] }, new(43.66, -79.38, "America/Toronto"))
        {
            Plans = [
                new(Guid.NewGuid(), "Piano", "Saturday", "13:00", priorEnd, Where: "Toronto"),
                new(Guid.NewGuid(), "Swim", "Saturday", nextStart, "16:00", Where: "Toronto")]
        };
        var nearby = Storytime with { Latitude = 43.66 };
        var day = Schedule.Build(family, [nearby], new StraightLine(LocalData.Load()), Now, 1)[0];
        Assert.Equal(fits, day.Picks.Length == 1);
    }

    [Theory]
    [InlineData("", 15, 15)]
    [InlineData("Studio Mouvement", 15, 15)]
    [InlineData("M2 Pool", 15, 15)]
    [InlineData("M12", 15, 15)]
    [InlineData("M5V 3L9", 4, 1)]
    [InlineData("North York", 34, 227)]
    [InlineData("M2N", 34, 227)]
    [InlineData("m2n 1a1", 34, 227)]
    public void ReservesTheTripToACatalogPlaceOrFifteenMinutes(string where, int drive, int walk)
    {
        var catalog = LocalData.Load();
        var home = catalog.Places["Toronto"];
        var travel = new StraightLine(catalog);
        Assert.Equal(drive, travel.PlanBuffer(home, where, false));
        Assert.Equal(walk, travel.PlanBuffer(home, where, true));
    }

    [Theory]
    // Saturday return at 23:55 can touch Sunday's reserved time.
    [InlineData("2026-07-11T23:00-04:00", "2026-07-11T23:45-04:00", "00:10", "01:00", true)]
    [InlineData("2026-07-11T23:00-04:00", "2026-07-11T23:45-04:00", "00:09", "01:00", false)]
    // The return leg itself ends on Sunday at 00:08.
    [InlineData("2026-07-11T23:00-04:00", "2026-07-11T23:58-04:00", "00:23", "01:00", true)]
    [InlineData("2026-07-11T23:00-04:00", "2026-07-11T23:58-04:00", "00:22", "01:00", false)]
    // The spring clock skips from 01:59 to 03:00. Each buffer still lasts 15 minutes.
    [InlineData("2026-03-08T01:00-05:00", "2026-03-08T01:45-05:00", "03:10", "04:00", true)]
    [InlineData("2026-03-08T01:00-05:00", "2026-03-08T01:45-05:00", "03:09", "04:00", false)]
    [InlineData("2026-03-08T03:20-04:00", "2026-03-08T04:00-04:00", "01:00", "01:55", true)]
    [InlineData("2026-03-08T03:19-04:00", "2026-03-08T04:00-04:00", "01:00", "01:55", false)]
    [InlineData("2026-03-08T01:00-05:00", "2026-03-08T01:45-05:00", "02:15", "02:45", true)]
    [InlineData("2026-03-08T01:00-05:00", "2026-03-08T01:45-05:00", "02:15", "03:45", false)]
    // The fall clock repeats 01:00. Either occurrence can conflict with a trip.
    [InlineData("2026-11-01T01:00-04:00", "2026-11-01T01:45-04:00", "02:05", "03:00", true)]
    [InlineData("2026-11-01T01:45-04:00", "2026-11-01T01:05-05:00", "01:40", "01:45", false)]
    [InlineData("2026-11-01T01:45-04:00", "2026-11-01T01:05-05:00", "01:15", "01:20", false)]
    [InlineData("2026-11-01T01:57-04:00", "2026-11-01T01:02-05:00", "01:27", "01:32", true)]
    public void ReservesElapsedMinutesAcrossMidnightAndClockChanges(string start, string end,
        string planStart, string planEnd, bool fits)
    {
        var family = Family with { Plans = [new(Guid.NewGuid(), "Lesson", "Sunday", planStart, planEnd)] };
        var local = DateTimeOffset.Parse(start);
        var now = local.AddMinutes(-30);
        var outing = Outing(local, DateTimeOffset.Parse(end), now);
        var picks = Ranking.ForDay(family, DateOnly.FromDateTime(local.Date), now, [new(outing, 10)]);
        Assert.Equal(fits, picks.Length == 1);
    }
}
