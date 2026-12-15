// Acceptance Test
// Traces to: L2-044, L2-054
// Description: Verify feed coverage follows each reader's own bounds and never infers coverage from a region.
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
    [InlineData("local-venue")]
    [InlineData("local-schema")]
    [InlineData("local-kakiout")]
    [InlineData("local-month")]
    public void ChecksBothNewLocationsAndEveryExplicitException(string format)
    {
        var area = Board("new") with { Format = format, NewVenues = new(45, 45.9, -60, -59.1) };
        var distant = area with { NewVenues = new(45, 45.9, -58, -57.1) };
        var withBranch = distant with { Venues = Board("branch", 45).Venues };
        var invalid = area with { NewVenues = new(47, 45, -61, -60) };
        var northern = area with { NewVenues = new(45.9, 46, -60, -59.1) };
        var inside = Walk with { Origin = new(45.4, -59.5, "UTC") };
        Assert.Equal([area, withBranch, invalid],
            CalendarReach.Select([area, distant, withBranch, invalid, northern], [Walk]));
        Assert.Single(CalendarReach.Select([area], [inside]));
        Assert.Equal([area, distant], CalendarReach.Select([area, distant],
            [inside, Walk with { Origin = new(45.2, -57.5, "UTC") }]));
    }

    [Fact]
    public void UsesTheReadersOwnCoverageForOpenCityFeeds()
    {
        var east = Board("east") with { Format = "613cal" };
        var west = Board("west") with { Format = "shared-events" };
        var away = Walk with { Origin = new(48, -95, "UTC") };
        var nearEast = Walk with { Origin = new(45.4, -75.7, "UTC") };
        var nearWest = Walk with { Origin = new(43.7, -79.4, "UTC") };
        Assert.Empty(CalendarReach.Select([east, west], [away]));
        Assert.Equal([east], CalendarReach.Select([east, west], [nearEast]));
        Assert.Equal([west], CalendarReach.Select([east, west], [nearWest]));
        Assert.Equal([east, west], CalendarReach.Select([east, west], [away, nearEast, nearWest]));
    }

    [Theory]
    [InlineData(85.0, 179.99, -180, -179.6)]
    [InlineData(-85.0, -179.995, 179.6, 180)]
    [InlineData(0.0, -60.002, -60, -59.5)]
    [InlineData(63.0, -60.02, -60, -59.5)]
    public void AReachablePointAlwaysKeepsItsAreaAcrossLatitudesAndTheDateLine(
        double latitude, double longitude, double west, double east)
    {
        var area = new VenueBounds(latitude - .2, latitude + .2, west, east);
        var source = Board("calendar") with { Format = "local-schema", NewVenues = area };
        var origin = new Place(latitude, longitude, "UTC");
        var travel = new StraightLine(LocalData.Load());
        foreach (var x in new[] { west, (west + east) / 2, east })
        foreach (var y in new[] { area.South, latitude, area.North })
        foreach (var walk in new[] { true, false })
        {
            Assert.True(source.AcceptsLocation("New venue", y, x));
            var item = new Listing("Show", default, default, "New venue", y, x,
                "https://example.org/event", null, 0, 12, [], null);
            var family = Walk with { Origin = origin, Minutes = travel.Minutes(origin, item, walk), Walk = walk };
            Assert.Single(CalendarReach.Select([source], [family]));
        }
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
