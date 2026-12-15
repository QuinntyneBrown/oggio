// Acceptance Test
// Traces to: L2-024
// Description: Verify mapped walking routes feed the travel-time model.
using System.Text.Json;
using Oggio.Application.Outings;
using Oggio.Domain;
using Oggio.Infrastructure;

namespace Oggio.Tests;

public class MappedWalksTests
{
    private static readonly Place Home = new(0, 0, "UTC");
    private static readonly StraightLine Usual = new(new(["Books"], []));
    private static readonly Listing Visit = new("Reading club", DateTimeOffset.UnixEpoch.AddHours(12),
        DateTimeOffset.UnixEpoch.AddHours(13), "Library", 0, 0.01, "https://library.example",
        0, 0, 120, ["Books"], DateTimeOffset.UnixEpoch);
    private static readonly FamilyQuery Family = new("example", Home, 1, [9], true, 60,
        Enum.GetValues<DayOfWeek>(), TimeOnly.MinValue, TimeOnly.MaxValue, AdmissionPreference.Any, ["Books"])
        { LocalOrigin = true };

    private static string Link(string[] ids, double[][] path, string kind = "footway", object? access = null,
        object? flags = null) => JsonSerializer.Serialize(new
        {
            type = "Feature",
            properties = new
            {
                subtype = "road", @class = kind, access_restrictions = access, road_flags = flags,
                connectors = ids.Select((id, i) => new { connector_id = id, at = i / (double)(ids.Length - 1) })
            },
            geometry = new { type = "LineString", coordinates = path }
        });

    private static readonly string Around = Link(["south", "north", "far"], [[0, 0], [0, 0.01], [0.01, 0.01]]);
    private static readonly string Return = Link(["far", "east"], [[0.01, 0.01], [0.01, 0]]);
    private static string Cut(string kind = "path", object? access = null, object? flags = null) =>
        Link(["south", "east"], [[0, 0], [0.01, 0]], kind, access, flags);
    private static MappedWalks Read(params string[] rows) => MappedWalks.Read(rows, Usual, [Family]);

    [Fact]
    public void UsesConnectedPathsBothWaysAndKeepsTheSlowerEstimate()
    {
        var map = MappedWalks.Read([Return, Around], Usual, [Family, Family with { Origin = new(0, 0.01, "UTC") }]);
        var direct = Usual.Minutes(Home, Visit, true);
        Assert.Equal(20, direct);
        Assert.Equal(46, map.Minutes(Home, Visit, true));
        Assert.Equal(new WalkEstimate(20, 46), map.Estimate(Home, Visit));
        Assert.Equal(46, map.Minutes(new(0, 0.01, "UTC"), Visit with { Longitude = 0 }, true));
        Assert.Equal(Usual.Minutes(Home, Visit, false), map.Minutes(Home, Visit, false));
        var shortPath = Read(Cut());
        Assert.Equal(new WalkEstimate(20, 16), shortPath.Estimate(Home, Visit));
        Assert.Equal(direct, shortPath.Minutes(Home, Visit, true));
    }

    [Fact]
    public void AnInteriorJunctionCanJoinTwoPathsButCrossingCoordinatesAloneCannot()
    {
        var branch = Link(["north", "east"], [[0, 0.01], [0.01, 0]]);
        Assert.Equal(37, Read(Around, branch).Minutes(Home, Visit, true));
        var separate = Link(["above", "east"], [[0, 0.01], [0.01, 0]]);
        var gap = Read(Around, separate);
        Assert.Equal(new WalkEstimate(20, null), gap.Estimate(Home, Visit));
        Assert.Equal(20, gap.Minutes(Home, Visit, true));
        Assert.Null(gap.Estimate(Home, Visit with { Latitude = 1 }).PathMinutes);
    }

    [Fact]
    public void DoesNotInventShortcutsThroughRestrictedOrUnfinishedSegments()
    {
        foreach (var shortcut in new[]
        {
            Cut("motorway"), Cut("steps"), Cut("residential"), Cut("cycleway"),
            Cut(access: new[] { new { access_type = "denied" } }),
            Cut(access: new[] { new { access_type = "denied", when = new { mode = new[] { "foot" } } } }),
            Cut(access: new[] { new { access_type = "allowed", when = new { recognized = new[] { "as_private" } } } }),
            Cut(access: new[] { new { access_type = "allowed", when = new { during = "day" } } }),
            Cut("cycleway", new[] { new { access_type = "allowed", when = new { mode = new[] { "foot" } }, between = new[] { 0.0, 0.5 } } }),
            Cut(flags: new[] { new { values = new[] { "is_indoor" } } }),
            Cut(flags: new[] { new { values = new[] { "is_under_construction" } } })
        }) Assert.Equal(46, Read(Around, Return, shortcut).Minutes(Home, Visit, true));
        var shared = Cut("cycleway", new[] { new { access_type = "allowed", when = new { mode = new[] { "foot" } } } });
        Assert.Equal(20, Read(Around, Return, shared).Minutes(Home, Visit, true));
    }

    [Fact]
    public void DetoursApplyToEligibilityAndTimeLeftToReachTheSession()
    {
        var map = Read("\u001e" + Around, Return);
        var far = Family with { Id = "short", Minutes = 40 };
        var driver = far with { Id = "drive", Walk = false };
        var now = Visit.Start.AddMinutes(-50);
        var data = new Catalog(["Books"], []);
        var results = FamilySearch.Find([far, Family, driver], [Visit], map, now, data);
        Assert.Empty(results[0].Options);
        Assert.Equal(46, Assert.Single(results[1].Options).Minutes);
        Assert.Equal(Usual.Minutes(Home, Visit, false), Assert.Single(results[2].Options).Minutes);
        Assert.Empty(FamilySearch.Find([Family], [Visit], map, now.AddMinutes(5), data)[0].Options);
        var early = new FamilyAvailability([], ArriveEarlyMinutes: 5);
        Assert.Empty(FamilySearch.Find([Family], [Visit], map, now, data, availability: early)[0].Options);
    }

    [Fact]
    public void DoesNotBridgeLargeEndpointGapsOrMarkAnUnrelatedPlaceAsMapped()
    {
        var disconnected = Read(Link(["east", "west"], [[0.002, 0], [0.01, 0]]));
        Assert.Null(disconnected.Estimate(Home, Visit).PathMinutes);
        Assert.Equal(20, disconnected.Minutes(Home, Visit, true));
        var other = Read(Around, Return);
        Assert.Null(other.Estimate(new(0, 0.0001, "UTC"), Visit).PathMinutes);
        var closer = Read(Link(["east", "west"], [[0.0005, 0], [0.0095, 0]]));
        Assert.Equal(16, closer.Estimate(Home, Visit).PathMinutes);
    }

    [Fact]
    public void RejectsUnusableAndConflictingMapsWithoutQuotingPrivateData()
    {
        foreach (var rows in new[] { Array.Empty<string>(), ["{private"], ["null"], [Cut("motorway")],
            [Cut().Replace("\"at\":1", "\"at\":0.3")], [Cut().Replace("\"path\"", "null")],
            [Cut().Replace("\"south\"", "\"\"")], [Cut().Replace("\"type\":\"Feature\"", "\"type\":\"Feature\",\"type\":\"Feature\"")],
            [Cut().Replace("0.01", "192")], [Around, Link(["north", "east"], [[1, 1], [0.01, 0]])] })
            Assert.DoesNotContain("private", Assert.Throws<ArgumentException>(() => Read(rows)).Message);
        Assert.Throws<ArgumentException>(() => MappedWalks.Read([Cut()], Usual, [Family with { LocalOrigin = false }]));
    }
}
