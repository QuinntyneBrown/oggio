// Acceptance Test
// Traces to: L2-024, L2-033, L2-041, L2-044, L2-045, L2-046, L2-047, L2-048, L2-049, L2-051
// Description: Rank eligible outings using local travel, plans, faith, interests, age and verification.
using Oggio.Domain;
namespace Oggio.Tests;

public class RankingTests
{
    [Fact]
    public void FaithUsesWholeKeywordsOnceAndTheLocalRoundTrip()
    {
        var sunday = new DateTime(2026, 7, 12);
        var preference = new FaithPreference(["Catholic", "Easter"], "Sunday", new(9, 0), new(12, 0));
        var noon = sunday.AddHours(12);
        Assert.Equal(10, preference.Adjustment("CATHOLIC: Easter fair", noon, noon.AddHours(2)));
        Assert.Equal(0, preference.Adjustment("Eastern fair", noon, noon.AddHours(2)));
        Assert.Equal(-15, preference.Adjustment("Games", noon.AddMinutes(-1), noon.AddHours(2)));
        Assert.Equal(-5, preference.Adjustment("Easter", sunday.AddHours(8), sunday.AddHours(9).AddMinutes(1)));
        Assert.Equal(0, preference.Adjustment("Games", sunday.AddHours(8), sunday.AddHours(9)));
    }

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
    [Theory]
    [InlineData(0, 1.111949, 7, 20)]
    [InlineData(60, 0.55597463, 6, 11)]
    public void TravelIncludesTheDistanceAllowanceAndRoundsUpAfterApplyingTheMode(double latitude, double km, int drive, int walk)
    {
        var model = new Infrastructure.StraightLine(Infrastructure.LocalData.Load());
        var origin = new Place(latitude, 0, "UTC");
        var listing = Swim with { Latitude = latitude, Longitude = 0.01 };
        Assert.Equal(km, origin.KilometresTo(listing.Latitude, listing.Longitude), 5);
        Assert.Equal(drive, model.Minutes(origin, listing, false));
        Assert.Equal(walk, model.Minutes(origin, listing, true));
    }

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
    [InlineData("14:20", "15:00", 0)]
    [InlineData("14:35", "15:00", 1)]
    [InlineData("11:00", "12:25", 1)]
    [InlineData("11:00", "12:26", 0)]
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

    [Fact]
    public void IncludesTheScoreThresholdAndExcludesJustBelowIt()
    {
        Assert.Equal(98, Ranking.Score(1, 0, 30, 0, 0));
        var unknown = Swim with { Interests = [], Price = null };
        Assert.Equal(35, Ranking.Score(0, 27, 30, null, 0));
        Assert.Equal(27, Assert.Single(Rank(new(unknown, 27), new(unknown, 28))).Minutes);
    }

    [Fact]
    public void ResolvesTiesByStartThenOrdinalTitleAndReturnsTwoRepeatably()
    {
        Candidate[] events = new[] { "c", "a", "Z", "b" }.Select(title => new Candidate(Swim with { Title = title }, 10))
            .Append(new(Swim with { Start = Swim.Start.AddMinutes(-1) }, 10)).ToArray();
        var first = Rank(events);
        Assert.Equal(["Pool", "Z"], first.Select(p => p.Title));
        Assert.Equal(first, Rank(events));
        Assert.Equal(first, Rank(events.Reverse().ToArray()));
    }

    [Fact]
    public void UnverifiedAndOlderListingsCanAppearOnlyInTheForecast()
    {
        Listing[] entries = [Swim with { VerifiedAt = null }, Swim with { Title = "Old", VerifiedAt = Now.AddDays(-1) }];
        Assert.Empty(Rank(entries.Select(x => new Candidate(x, 10)).ToArray()));
        var tomorrow = entries.Select(x => new Candidate(x with { Start = x.Start.AddDays(1), End = x.End.AddDays(1) }, 10));
        Assert.Equal(2, Ranking.ForDay(Family, Today.AddDays(1), Now, tomorrow).Length);
    }

    [Fact]
    public void AChildsLatePlanCanBlockAnOutingOnTheFollowingDay()
    {
        var family = Family with { Plans = [new(Guid.NewGuid(), "Trip", "Saturday", "23:00", "23:59", "Mia")] };
        var midnight = Swim with { Start = Now.AddHours(16.2), End = Now.AddHours(17) };
        Assert.Empty(Ranking.ForDay(family, Today.AddDays(1), Now, [new(midnight, 2)]));
    }

    [Theory]
    [InlineData("Toronto", 1)]
    [InlineData("", 0)]
    [InlineData("Unknown", 0)]
    public void ReservesTravelToTheResolvedPlanOrFifteenMinutes(string where, int count)
    {
        var family = Family with { Plans = [new(Guid.NewGuid(), "Lesson", "Saturday", "14:10", "15:00", "Mia", where)] };
        var travel = new Infrastructure.StraightLine(new Catalog([], new() { ["Toronto"] = Family.Home! }));
        var day = Application.Outings.Schedule.Build(family, [Swim], travel, Now, 1)[0];
        Assert.Equal(count, day.Picks.Length);
    }

    [Theory]
    [InlineData("Mia", "11:00", " It starts after Mia’s Ballet.")]
    [InlineData("Everyone", "11:30", " It starts after Ballet.")]
    [InlineData("Everyone", "10:59", "")]
    public void ExplainsTheMostRecentSameDayPlanWithinTwoHours(string who, string end, string suffix)
    {
        var family = Family with { Plans = [
            new(Guid.NewGuid(), "Ballet", "Saturday", "10:00", end, who),
            new(Guid.NewGuid(), "Soccer", "Sunday", "11:00", "12:00"),
            new(Guid.NewGuid(), "Piano", "Saturday", "09:00", "10:00")] };
        var pick = Assert.Single(Ranking.ForDay(family, Today, Now, [new(Swim, 9)]));
        Assert.Equal(suffix.Length == 0 ? null : "Ballet", pick.AfterPlan);
        Assert.Equal("Mia loves swimming, a 9-minute drive away." + suffix, pick.Reason);
    }

    [Fact]
    public void BoundsReasonsAndRemovesMarkup()
    {
        var title = "<b>" + new string('x', 53) + "</b>";
        var plan = new Commitment(Guid.NewGuid(), title, "Saturday", "09:00", "11:00", new string('y', 40));
        var text = Assert.Single(Ranking.ForDay(Family with { Plans = [plan] }, Today, Now, [new(Swim, 30)])).Reason;
        Assert.DoesNotContain('<', text);
        Assert.EndsWith("…", text);
        Assert.Equal(135, text.Length);
    }

    [Theory]
    [InlineData("/images/park.webp", "/images/park.webp")]
    [InlineData("https://example.org/park.webp", null)]
    [InlineData("//example.org/photo", null)]
    public void OnlyUsesLocalListingPhotos(string image, string? expected)
    {
        Assert.Equal(expected, Assert.Single(Rank(new Candidate(Swim with { ImagePath = image }, 10))).ImagePath);
    }
}
