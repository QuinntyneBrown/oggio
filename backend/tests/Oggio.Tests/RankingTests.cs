using Oggio.Domain;
namespace Oggio.Tests;

public class RankingTests
{
    private static readonly DateTimeOffset Now = new(2026, 7, 11, 12, 0, 0, TimeSpan.Zero);
    private static readonly DateOnly Today = new(2026, 7, 11);
    private static readonly Household Family = new(new()
    {
        ["child1-name"] = ["Mia"],
        ["child1-age"] = ["6"],
        ["child1-interests"] = ["Swimming"],
        ["child2-age"] = ["3"],
        ["cars"] = ["One"],
        ["drive"] = ["30 minutes"]
    }, new(43, -79, "America/Toronto"));
    private static readonly Listing Swim = new("Pool", Now.AddHours(5), Now.AddHours(6), "Park", 43, -79, "https://example.org", 0, 0, 12, ["Swimming"], Now);
    private static Pick[] Rank(params Candidate[] candidates) => Ranking.ForDay(Family, Today, Now, candidates);
    [Fact]
    public void RewardsInterestCostAndProximityAndCapsAtTwo()
    {
        var results = Rank(new(Swim with { Title = "Distant" }, 28), new(Swim with { Title = "Other", Interests = ["Art"] }, 1), new(Swim, 10), new(Swim with { Price = 25, Title = "Paid" }, 10));
        Assert.Equal(2, results.Length);
        Assert.Equal("Pool", results[0].Title);
        Assert.Contains("Mia", results[0].Reason);
        Assert.Contains("swimming", results[0].Reason);
        Assert.True(results[0].VerifiedToday);
        Assert.Contains("1:00", results[0].When);
    }
    [Fact]
    public void ExcludesUnreachableUnsuitableStaleOrPast()
    {
        var results = Rank(new(Swim, 31), new(Swim with { MinAge = 4 }, 10), new(Swim with { MaxAge = 5 }, 10),
          new(Swim with { VerifiedAt = Now.AddDays(-1) }, 10), new(Swim with { VerifiedAt = null }, 10), new(Swim with { Start = Now.AddMinutes(5) }, 10));
        Assert.Empty(results);
    }
    [Theory]
    [InlineData("12:20", "12:50", 0)]
    [InlineData("14:05", "15:00", 0)]
    [InlineData("13:05", "13:15", 0)]
    [InlineData("14:20", "15:00", 1)]
    public void ReservesBothTravelLegs(string start, string end, int expected)
    {
        var busy = Family with { Plans = [new(Guid.NewGuid(), "Lesson", "Saturday", start, end)] };
        var results = Ranking.ForDay(busy, Today, Now, [new(Swim, 20)]);
        Assert.Equal(expected, results.Length);
    }
    [Fact]
    public void WalkingHasItsOwnLimit()
    {
        var noCar = Family with { Answers = new() { ["cars"] = ["None"] } };
        var result = Assert.Single(Ranking.ForDay(noCar, Today, Now, [new(Swim, 15), new(Swim, 25)]));
        Assert.Equal("walk", result.Travel);
    }

    [Theory]
    [InlineData("None", "walk")]
    [InlineData("One", "drive")]
    public void AppliesSelectedTravelLimitToBothModes(string cars, string mode)
    {
        var family = Family with { Answers = new() { ["cars"] = [cars], ["travel"] = ["60"] } };
        var result = Assert.Single(Ranking.ForDay(family, Today, Now, [new(Swim, 60), new(Swim, 61)]));
        Assert.Equal(mode, result.Travel);
        Assert.Equal(60, result.Minutes);
    }
}
