// Acceptance Test
// Traces to: L2-044
// Description: Verify a batch of household queries is accepted whole or rejected with only the line and field.
using Oggio.Application.Outings;
using Oggio.Infrastructure;

namespace Oggio.Tests;

public class FamilyQueryTests
{
    private const string Header = "id\thome\tfamily\tadults\tages\tmode\tminutes\tdays\tearliest\tlatest\tadmission\tinterests\tgoal";
    private const string Row = "abc1\tOttawa\tPrivate\t1\t7,7\twalk\t12\tTue,Sat\t09:30\t10:00\tprefer-free\tskating, Books\tMore private information";

    [Fact]
    public void AcceptsOtherLocationsAndKeepsTwinsAndInterestOrder()
    {
        var query = Assert.Single(FamilyQuery.Read([Header, Row], LocalData.Load()));
        Assert.Equal([7, 7], query.Ages);
        Assert.Equal(["Skating", "Books"], query.Interests);
        Assert.Equal([DayOfWeek.Tuesday, DayOfWeek.Saturday], query.Days);
        Assert.Equal(AdmissionPreference.PreferFree, query.Admission);
        Assert.Equal(new TimeOnly(9, 30), query.Earliest);
        Assert.True(query.Walk);
    }

    [Theory]
    [InlineData(0, "ABC1")]
    [InlineData(1, "unknown address")]
    [InlineData(3, "0")]
    [InlineData(4, "7,")]
    [InlineData(4, "18")]
    [InlineData(5, "fly")]
    [InlineData(6, "0")]
    [InlineData(7, "Sun,7")]
    [InlineData(8, "10:30")]
    [InlineData(9, "25:00")]
    [InlineData(10, "perhaps")]
    [InlineData(11, "any")]
    public void RejectsTheEntireBatchWithOnlyLineAndFieldInTheError(int field, string value)
    {
        var cells = Row.Split('\t');
        cells[0] = "abc2";
        cells[field] = value;
        var error = Assert.Throws<ArgumentException>(() =>
            FamilyQuery.Read([Header, Row, string.Join('\t', cells)], LocalData.Load()));
        Assert.Contains("line 3", error.Message);
        Assert.DoesNotContain("Private", error.Message);
        Assert.DoesNotContain(value, error.Message);
    }
}
