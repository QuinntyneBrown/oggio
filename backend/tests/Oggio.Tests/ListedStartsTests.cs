// Acceptance Test
// Traces to: L2-056, L2-057
// Description: Verify the listed starts reader keeps only explicit, corroborated facts and rejects ambiguous, conflicting or restricted evidence.
using Oggio.Infrastructure.Discovery;

namespace Oggio.Tests;

public class ListedStartsTests
{
    private static readonly DateTimeOffset First = new(2032, 12, 29, 14, 30, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset Last = new(2033, 1, 5, 21, 0, 0, TimeSpan.Zero);
    private const string Dates = "December 29 and 31; January 1, 3, and 5, 2033";
    private const string Times = "Tours run at 9:30 a.m. and 2 p.m.";
    private const string Zone = "America/Toronto";

    [Fact]
    public void UsesOnlyExplicitDatesAndTimesAcrossTheYear()
    {
        var events = ListedStarts.Read(Dates, Times, First, Last, Zone);
        Assert.Equal(10, events.Length);
        Assert.Equal(First, events[0]);
        Assert.Equal(Last.AddHours(-2), events[^1]);
        Assert.Equal([29, 31, 1, 3, 5], events.Select(e => e.Day).Distinct());
        Assert.Equal([14, 19], events.Select(e => e.Hour).Distinct());
        Assert.Equal(5, ListedStarts.Read(Dates, "Classes start at 9:30 AM", First, Last, Zone).Length);
    }

    [Fact]
    public void KeepsWallTimesAcrossDstAndRejectsImpossibleLocalStarts()
    {
        var start = new DateTimeOffset(2032, 3, 13, 15, 0, 0, TimeSpan.Zero);
        var result = ListedStarts.Read("March 13 and 14, 2032", "Sessions at 10 am",
            start, start.AddHours(25), Zone);
        Assert.Equal(TimeSpan.FromHours(23), result[1] - result[0]);
        Assert.Empty(ListedStarts.Read("March 13 and 14, 2032", "Sessions at 2:30 am",
            start.AddHours(-7.5), start.AddHours(25), Zone));
    }

    [Theory]
    [InlineData("December 29, 31; January 1 and 5, 2034")]
    [InlineData("December 29 and 31; January 5")]
    [InlineData("December 29, 99; January 5, 2033")]
    [InlineData("December 29, 31, 31; January 5, 2033")]
    [InlineData("December 29, 31; January 1 and 4, 2033")]
    [InlineData("December 29 to January 5, 2033")]
    [InlineData("December 29; December 31; January 5, 2033")]
    [InlineData("December 30; January 5, 2033")]
    [InlineData("December 29, except weekends; January 5, 2033")]
    public void RejectsIncompleteAndConflictingSchedules(string dates) =>
        Assert.Empty(ListedStarts.Read(dates, Times, First, Last, Zone));

    [Theory]
    [InlineData("Shows start at 9:30 until 1 pm")]
    [InlineData("Performances at 9:30 am and 9:30 am")]
    [InlineData("Performances at 9:30 am and 5 pm")]
    [InlineData("Tours run at 10 am")]
    [InlineData("Sessions at 9:30 am except Mondays")]
    [InlineData("Sessions at 9:30 am and noon")]
    public void RequiresEveryStartToAgreeWithTheProgrammeBounds(string hours) =>
        Assert.Empty(ListedStarts.Read(Dates, hours, First, Last, Zone));
}
