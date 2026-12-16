// Acceptance Test
// Traces to: L2-032, L2-035, L2-044, L2-047
// Description: Today uses the home date, rechecks briefly at startup and at midnight, and counts distinct nearby listings.
using Oggio.Application.Outings;
using Oggio.Domain;
namespace Oggio.Tests;

public class TodayTests
{
    [Fact]
    public async Task UsesHomeDateEvenWhenUtcIsTomorrow()
    {
        var now = new DateTimeOffset(2026, 7, 12, 0, 0, 0, TimeSpan.Zero);
        var clock = new Clock(now);
        var homes = new FakeHouseholds();
        homes.Families["family"] = new(new() { ["drive"] = ["30 minutes"] }, new(43, -79, "America/Toronto"));
        var listings = new FakeListings(new Listing("Music", now.AddHours(1), now.AddHours(2), "Park", 43, -79, "https://example.org", 0, 0, 99, ["Music"], now));
        var handler = new GetTodayHandler(homes, listings, listings, clock, new([], []), new NoScores());
        var result = await handler.Handle(new("family"), default);
        Assert.Equal(new DateOnly(2026, 7, 11), result.Date);
        Assert.Equal(12, Assert.Single(result.Picks).Minutes);
        Assert.Equal(48 * 60 + 1, result.RecheckAfterSeconds);
        clock.Advance(TimeSpan.FromHours(5));
        Assert.Empty((await handler.Handle(new("family"), default)).Picks);
    }

    [Fact]
    public void StartupRecheckIsBriefAndStillObservesMidnight()
    {
        var family = new Household(new() { ["travel"] = ["15"] }, new(43, -79, "America/Toronto"));
        var now = DateTimeOffset.Parse("2026-07-11T18:00:00Z");
        var days = Schedule.Build(family, [], new FakeListings(), now, 7, awaitingCalendars: true);
        Assert.True(days[0].AwaitingCalendars);
        Assert.Equal(20, days[0].RecheckAfterSeconds);
        Assert.All(days.Skip(1), day => Assert.False(day.AwaitingCalendars));
        var late = DateTimeOffset.Parse("2026-07-12T03:59:57Z");
        Assert.Equal(4, Schedule.Build(family, [], new FakeListings(), late, 7, awaitingCalendars: true)[0].RecheckAfterSeconds);
    }

    [Fact]
    public void RechecksTheHomeDayAtMidnightEvenWithNoEvents()
    {
        var family = new Household(new() { ["travel"] = ["15"] }, new(43, -79, "America/Toronto"));
        foreach (var time in new[] { "2026-07-12T03:59:45Z", "2026-12-14T04:59:45Z" })
        {
            var days = Schedule.Build(family, [], new FakeListings(), DateTimeOffset.Parse(time), 7);
            Assert.Equal(16, days[0].RecheckAfterSeconds);
            Assert.All(days.Skip(1), day => Assert.Null(day.RecheckAfterSeconds));
        }
    }

    [Fact]
    public void CountsDistinctNearbyListingsOnTheHomeDateBeforeFiltering()
    {
        var now = DateTimeOffset.Parse("2026-07-12T00:00:00Z");
        var family = new Household(new() { ["travel"] = ["15"] }, new(43, -79, "America/Toronto"));
        var item = new Listing("Music", now.AddHours(1), now.AddHours(2), "Park", 43, -79, "https://example.org", 0, 0, 99, [], null);
        Listing[] listings = [item, item with { Title = " MUSIC " }, item with { Title = "Another show" },
            item with { Start = item.Start.AddDays(1), End = item.End.AddDays(1) }];
        var days = Schedule.Build(family, listings, new FakeListings(), now, 3);
        Assert.Empty(days[0].Picks);
        Assert.Equal([2, 1, 0], days.Select(d => d.CheckedCount));
        family.Answers["travel"] = ["10"];
        Assert.Equal(0, Schedule.Build(family, listings, new FakeListings(), now, 1)[0].CheckedCount);
    }
}
