// Acceptance Test
// Traces to: L2-048
// Description: Explain each outing with one household match and its own recent plan.
using Oggio.Domain;
namespace Oggio.Tests;

public class ReasonTextTests
{
    private static readonly Household Family = new(new()
    {
        ["child1-name"] = ["Leo"],
        ["child1-interests"] = ["Swimming", "Reading"],
        ["child2-name"] = ["Ada"],
        ["child2-interests"] = ["Reading"],
        ["travel"] = ["30"]
    }, new(43.65, -79.38, "America/Toronto"));

    private static Pick Rank(Household family, string instant, params string[] interests)
    {
        var start = DateTimeOffset.Parse(instant);
        var now = start.AddHours(-1);
        var local = TimeZoneInfo.ConvertTimeBySystemTimeZoneId(start, family.Home!.Zone);
        var listing = new Listing("Outing", start, start.AddHours(1), "Park", 43.65, -79.38,
            "https://example.org", 0, 0, 99, interests, now);
        return Assert.Single(Ranking.ForDay(family, DateOnly.FromDateTime(local.Date), now, [new(listing, 9)]));
    }

    [Fact]
    public void NamesOnlyTheFirstMatchingPersonAndInterest()
    {
        var pick = Rank(Family, "2026-07-11T15:00Z", "Reading", "Swimming");
        Assert.Equal("Leo loves swimming, a 9-minute drive away.", pick.Reason);
        Assert.Null(pick.AfterPlan);
    }

    [Theory]
    [InlineData("None", "walk")]
    [InlineData("One", "drive")]
    public void FallsBackToTheActualTripWhenNobodyMatches(string cars, string mode)
    {
        var family = Family with { Answers = new(Family.Answers) { ["cars"] = [cars] } };
        Assert.Equal($"A 9-minute {mode} that fits your schedule.", Rank(family, "2026-07-11T15:00Z", "Art").Reason);
    }

    [Theory]
    [InlineData("2026-07-12T02:00Z", "20:00", true)] // Saturday 22:00 in Toronto
    [InlineData("2026-07-12T02:01Z", "20:00", false)]
    [InlineData("2026-07-12T04:30Z", "23:30", false)] // Now Sunday at home
    public void ChecksTheLocalDateAndInclusiveTwoHourBoundary(string start, string end, bool follows)
    {
        var family = Family with { Plans = [new(Guid.NewGuid(), "Ballet", "Saturday", "19:00", end, "Ada")] };
        var pick = Rank(family, start);
        Assert.Equal(follows ? "Ballet" : null, pick.AfterPlan);
        Assert.Equal("A 9-minute drive that fits your schedule." + (follows ? " It starts after Ada’s Ballet." : ""), pick.Reason);
    }

    [Theory]
    [InlineData("2026-03-08T07:45Z", "01:00", "01:45", true)] // Only one elapsed hour
    [InlineData("2026-03-08T07:45Z", "02:00", "02:30", false)] // Entirely skipped
    [InlineData("2026-11-01T07:30Z", "00:00", "00:45", false)] // More than two elapsed hours
    public void UsesTheSameClockAsThePlanConflictCheck(string start, string from, string until, bool follows)
    {
        var family = Family with { Plans = [new(Guid.NewGuid(), "Choir", "Sunday", from, until)] };
        Assert.Equal(follows ? "Choir" : null, Rank(family, start).AfterPlan);
    }

    [Fact]
    public void KeepsUserTextPlainWithoutAddingSentencesOrLosingTheFullPlanTitle()
    {
        var family = Family with
        {
            Answers = new(Family.Answers) { ["child1-name"] = ["<b>Leo</b>"] },
            Plans = [new(Guid.NewGuid(), "“Art!”\r\n <i>Music</i>。", "Saturday", "09:00", "10:00", "Ada")]
        };
        var pick = Rank(family, "2026-07-11T15:00Z", "Swimming");
        Assert.Equal("Leo loves swimming, a 9-minute drive away. It starts after Ada’s “Art” Music.", pick.Reason);
        Assert.Equal("“Art!” Music。", pick.AfterPlan);
    }

    [Fact]
    public void SeparatesWordsWhenAPunctuationMarkIsTheOnlyBreak()
    {
        var family = Family with { Plans = [new(Guid.NewGuid(), "Art!Music?", "Saturday", "09:00", "10:00")] };
        var pick = Rank(family, "2026-07-11T15:00Z", "Swimming");
        Assert.Equal("Leo loves swimming, a 9-minute drive away. It starts after Art Music.", pick.Reason);
        Assert.Equal("Art!Music?", pick.AfterPlan);
    }

    [Fact]
    public void ShortensOnlyTheTitleWithoutCuttingACombiningCharacter()
    {
        var name = new string('A', 40);
        var title = string.Concat(Enumerable.Repeat("e\u0301", 30));
        var family = Family with
        {
            Answers = new(Family.Answers) { ["child1-name"] = [name] },
            Plans = [new(Guid.NewGuid(), title, "Saturday", "09:00", "10:00", "Leo")]
        };
        var pick = Rank(family, "2026-07-11T15:00Z", "Swimming");
        var prefix = $"{name} loves swimming, a 9-minute drive away. It starts after Leo’s ";
        var pairs = (135 - prefix.Length - 1) / 2;
        Assert.Equal(prefix + title[..(pairs * 2)] + "…", pick.Reason);
        Assert.Equal(title, pick.AfterPlan);
    }

    [Fact]
    public void KeepsAPlanReferenceWhenBothNamesReachFortyCharacters()
    {
        var name = new string('A', 40);
        var attendee = new string('B', 40);
        var family = Family with
        {
            Answers = new(Family.Answers) { ["child1-name"] = [name], ["child2-name"] = [attendee] },
            Plans = [new(Guid.NewGuid(), "Piano", "Saturday", "09:00", "10:00", attendee)]
        };
        var pick = Rank(family, "2026-07-11T15:00Z", "Swimming");
        Assert.StartsWith($"{name} loves swimming, a 9-minute drive away. It starts after B", pick.Reason);
        Assert.EndsWith("…’s Piano.", pick.Reason);
        Assert.Equal(135, pick.Reason.Length);
        Assert.Equal("Piano", pick.AfterPlan);
    }
}
