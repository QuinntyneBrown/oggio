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
        var handler = new GetTodayHandler(homes, listings, listings, clock);
        var result = await handler.Handle(new("family"), default);
        Assert.Equal(new DateOnly(2026, 7, 11), result.Date);
        Assert.Equal(12, Assert.Single(result.Picks).Minutes);
        clock.Advance(TimeSpan.FromHours(5));
        Assert.Empty((await handler.Handle(new("family"), default)).Picks);
    }
}
