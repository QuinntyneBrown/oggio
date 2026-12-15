using Oggio.Application.Discovery;
using Oggio.Application.Outings;
using Oggio.Domain;
using Oggio.Infrastructure;
using Oggio.Infrastructure.Discovery;

namespace Oggio.Tests;

public class CalendarReachTests
{
    private static readonly Place Centre = new(45, -60, "UTC");
    private static readonly FamilyQuery Walk = new("first", Centre, 1, [9], true, 30, [DayOfWeek.Wednesday],
        new(12, 0), new(16, 0), AdmissionPreference.Any, ["Books"]);

    private static Source Board(string name, params double[] latitudes) =>
        new("Elsewhere", "library-ical", new($"https://calendar.example/{name}"), "UTC", true, "https://example.org/terms",
            latitudes.Select((latitude, i) => (latitude, i)).ToDictionary(p => $"Branch {p.i}", p => new Venue(p.latitude, -60)));

    [Fact]
    public void KeepsTheWholeFeedIfAnyVenueFitsAnyTravellerIncludingALaterHousehold()
    {
        var many = Board("a", 47, 45.005, 46);
        var far = Board("b", 44, 44.5);
        var byCar = Board("c", 45.1);
        var other = Board("d", 44.25);
        var sources = new[] { many, far, byCar, other };
        Assert.Equal([many], CalendarReach.Select(sources, [Walk]));
        var drive = Walk with { Id = "second", Walk = false, Minutes = 29 };
        var nearby = Walk with { Id = "another", Origin = new(44.25, -60, "UTC") };
        Assert.Equal([many, byCar, other], CalendarReach.Select(sources, [Walk, drive with { Minutes = 5 }, nearby, drive]));
        Assert.Equal(3, many.Venues.Count);
        Assert.Throws<ArgumentException>(() => CalendarReach.Select(sources, []));
    }

    [Fact]
    public void NeverInfersCoverageFromARegionOrUnboundedReader()
    {
        var far = Board("far", 60);
        Source[] unrestricted = [Board("unknown"), far with { Format = "jsonld" },
            far with { Format = "future-format" }, far with { NewVenues = new(44.8, 45.2, -60.5, -59.5) }];
        Assert.Equal(unrestricted, CalendarReach.Select([far, ..unrestricted], [Walk]));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void UsesTheSameTravelModelWithRoomForPublisherCoordinatePrecision(bool walk)
    {
        var travel = new StraightLine(LocalData.Load());
        foreach (var latitude in new[] { -78d, 0, 42, 68 })
        foreach (var step in Enumerable.Range(1, 60))
        {
            var origin = Centre with { Latitude = latitude };
            var delta = step * (walk ? .00075 : .005);
            var source = Board("point", latitude + delta) with { Format = "local-venue" };
            var actual = new Listing("New show", default, default, "Branch 0",
                latitude + delta - .00199, -60, "https://example.org/show", null, 0, 12, [], null);
            Assert.True(source.AcceptsLocation(actual.Venue, actual.Latitude, actual.Longitude));
            var minutes = travel.Minutes(origin, actual, walk);
            var family = Walk with { Origin = origin, Minutes = minutes, Walk = walk };
            Assert.Same(source, Assert.Single(CalendarReach.Select([source], [family])));
        }
    }
}
