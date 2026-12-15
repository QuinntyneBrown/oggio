// Acceptance Test
// Traces to: L2-019, L2-021
// Description: Verify whole areas match and keep their local time zone, and invalid points are rejected without being echoed.
using System.Text;
using Oggio.Application.Outings;
using Oggio.Domain;

namespace Oggio.Tests;

public class FamilyOriginsTests
{
    private const string Header = "id\thome\tfamily\tadults\tages\tmode\tminutes\tdays\tearliest\tlatest\tadmission\tinterests\tgoal";
    private static string Row(int number, string home) =>
        $"g{number}\t{home}\tName\t2\t6\twalk\t25\t*\t10:00\t19:00\tany\tBooks\tRead";
    private static readonly Place Centre = new(49.26, -123.12, "America/Vancouver");
    private static Catalog Data() => new(["Books"], new() { ["V6B"] = Centre, ["Vancouver"] = Centre });

    [Fact]
    public void MatchesWholeAreaOnlyAndKeepsTheLocalTimeZone()
    {
        var catalog = Data();
        using var stream = new MemoryStream(Encoding.UTF8.GetBytes("""
            [{"home":"v6b1a1","latitude":49.28077,"longitude":-123.1107},
             {"home":"Vancouver","latitude":49.286,"longitude":-123.135}]
            """));
        var lines = new[] { Header, Row(1, "V6B 1A1"), Row(2, "V6B 1A2"), Row(3, "v6b1a1"), Row(4, "VANCOUVER") };
        var queries = FamilyQuery.Read(lines, catalog, stream);
        Assert.Equal(new Place(49.281, -123.111, Centre.Zone), queries[0].Origin);
        Assert.Same(queries[0].Origin, queries[2].Origin);
        Assert.Same(Centre, queries[1].Origin);
        Assert.Equal(new Place(49.286, -123.135, Centre.Zone), queries[3].Origin);
        Assert.Equal([true, false, true, true], queries.Select(q => q.LocalOrigin));
        Assert.All(FamilyQuery.Read(lines, catalog), query =>
        {
            Assert.Same(Centre, query.Origin);
            Assert.False(query.LocalOrigin);
        });
    }

    [Theory]
    [InlineData("null")]
    [InlineData("[]")]
    [InlineData("[null]")]
    [InlineData("{}")]
    [InlineData("""[{"home":null,"latitude":49,"longitude":-123}]""")]
    [InlineData("""[{"home":"V6B 1A1","latitude":49}]""")]
    [InlineData("""[{"home":"V6B 1A1","latitude":49,"longitude":-123,"zone":"UTC"}]""")]
    [InlineData("""[{"home":"V6B 1A1","latitude":49,"latitude":49,"longitude":-123}]""")]
    [InlineData("""[{"home":"V6B 1A1","latitude":"49","longitude":-123}]""")]
    [InlineData("""[{"home":"V6B 1A1","latitude":1e600,"longitude":-123}]""")]
    [InlineData("""[{"home":"V6B 1A1","latitude":39,"longitude":-123}]""")]
    [InlineData("""[{"home":"V6B 1A1","latitude":49,"longitude":-123},{"home":"v6b1a1","latitude":49,"longitude":-123}]""")]
    [InlineData("""[{"home":"V6B","latitude":49,"longitude":-123}]""")]
    [InlineData("""[{"home":"unknown","latitude":49,"longitude":-123}]""")]
    public void RejectsInvalidOrUnusedPointsWithoutEchoingThem(string json)
    {
        using var stream = new MemoryStream(Encoding.UTF8.GetBytes(json));
        var error = Assert.Throws<ArgumentException>(() => FamilyQuery.Read([Header, Row(1, "V6B 1A1")], Data(), stream));
        Assert.DoesNotContain("49", error.Message);
        Assert.DoesNotContain("V6B", error.Message);
        Assert.DoesNotContain("123", error.Message);
        Assert.DoesNotContain("unknown", error.Message);
    }
}
