// Acceptance Test
// Traces to: L2-044
// Description: Keep outings clear of a plan added for today, and relax only the child rules for an evening without children.
using Oggio.Domain;
namespace Oggio.Tests;

public class TodayPlanRuleTests
{
    private static readonly DateOnly Saturday = new(2026, 7, 11);
    private static readonly DateTimeOffset Now = At(9);
    private static readonly Household Family = new(new() { ["travel"] = ["30"], ["child1-age"] = ["4"] },
        new(43.65, -79.38, "America/Toronto"));
    private static readonly Listing Swim = Outing("Swim", At(11), At(12));

    private static DateTimeOffset At(int hour, int minute = 0, int day = 0) =>
        new(Saturday.AddDays(day), new TimeOnly(hour, minute), TimeSpan.FromHours(-4));

    private static Listing Outing(string title, DateTimeOffset start, DateTimeOffset end) =>
        new(title, start, end, "Library", 43.65, -79.38, "https://example.org/" + title, 0, 0, 12, [], Now);

    private static TodayPlan Plan(Listing item, int minutes = 10, DateOnly? date = null) =>
        new(Guid.NewGuid(), item.Title, item.Venue, date ?? Saturday, item.Start, item.End, TodayPlan.EventIdOf(item), item.Url, minutes);

    private static string[] Fits(Household family, params Candidate[] candidates) =>
        [.. Ranking.Eligible(family, Saturday, Now, candidates, null, null).Select(x => x.Event.Title)];

    [Fact]
    public void AnOutingThatOverlapsATodayPlanIsExcludedButThePlannedOutingStays()
    {
        var family = Family with { TodayPlans = [Plan(Swim)] };
        var crafts = Outing("Crafts", At(11, 30), At(12, 30));
        Assert.Equal(["Swim", "Crafts"], Fits(Family, new(Swim, 10), new(crafts, 10)));
        Assert.Equal(["Swim"], Fits(family, new(Swim, 10), new(crafts, 10)));
    }

    [Theory]
    // The family is home from the swim at 12:10 and can leave again that minute.
    [InlineData(12, 20, true)]
    [InlineData(12, 19, false)]
    // The trip out to the swim starts at 10:50, so an earlier outing must be home by then.
    [InlineData(9, 40, true)]
    [InlineData(9, 41, false)]
    public void ReservesTheTripToAndFromThePlannedOuting(int hour, int minute, bool fits)
    {
        var family = Family with { TodayPlans = [Plan(Swim)] };
        var other = Outing("Crafts", At(hour, minute), At(hour, minute).AddHours(1));
        Assert.Equal(fits, Fits(family, new Candidate(other, 10)).Length == 1);
    }

    [Fact]
    public void APlanFromAnotherDateBlocksNothing()
    {
        var yesterday = Family with { TodayPlans = [Plan(Swim, date: Saturday.AddDays(-1))] };
        var crafts = Outing("Crafts", At(11, 30), At(12, 30));
        Assert.Equal(["Crafts"], Fits(yesterday, new Candidate(crafts, 10)));

        // Sunday is judged with Sunday's weekly plans, not with Saturday's one-off plan.
        var sunday = Family with
        {
            TodayPlans = [Plan(Swim)],
            Plans = [new(Guid.NewGuid(), "Lunch", "Sunday", "13:00", "14:00")]
        };
        var morning = Outing("Morning", At(11, 30, day: 1), At(12, 30, day: 1)) with { VerifiedAt = null };
        var midday = Outing("Midday", At(12, 30, day: 1), At(13, 30, day: 1)) with { VerifiedAt = null };
        var fits = Ranking.Eligible(sunday, Saturday.AddDays(1), Now, [new(morning, 10), new(midday, 10)], null, null);
        Assert.Equal("Morning", Assert.Single(fits).Event.Title);
    }

    [Fact]
    public void AnEveningWithoutTheChildrenSkipsOnlyTheChildRules()
    {
        var family = Family with { TodayPlans = [Plan(Swim)] };
        var show = Outing("Late show", At(19), At(21)) with { MinAge = 16, MaxAge = 120 };
        var far = show with { Title = "Far show" };
        var clash = show with { Title = "Matinee", Start = At(11, 30), End = At(12, 30) };
        Candidate[] candidates = [new(show, 10), new(far, 31), new(clash, 10)];

        Assert.Empty(Ranking.Eligible(family, Saturday, Now, candidates, null, null));
        var evening = Ranking.Eligible(family, Saturday, Now, candidates, null, null, childrenStayHome: true);
        Assert.Equal("Late show", Assert.Single(evening).Event.Title);

        // A session that needs a child is not ruled out for a household without one either.
        var adults = new Household(new() { ["travel"] = ["30"] }, Family.Home);
        var tots = show with { ChildRequired = true };
        Assert.Empty(Ranking.Eligible(adults, Saturday, Now, [new(tots, 10)], null, null));
        Assert.Single(Ranking.Eligible(adults, Saturday, Now, [new(tots, 10)], null, null, childrenStayHome: true));
    }
}
