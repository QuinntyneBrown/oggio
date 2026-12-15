// Acceptance Test
// Traces to: L2-062
// Description: A listing without a published end reads "end unlisted" and blocks the rest of its local day for weekly plans.
using Oggio.Domain;
using Oggio.Infrastructure.Discovery;
namespace Oggio.Tests;

public class UnlistedEndTests
{
    private static readonly DateTimeOffset Now = new(2026, 7, 11, 12, 0, 0, TimeSpan.Zero);
    private static readonly DateOnly Today = new(2026, 7, 11);
    private const string Zone = "America/Toronto";
    private static readonly Listing Known = new("Pool", Now.AddHours(5), Now.AddHours(6), "Park", 43, -79, "https://example.org", 0, 0, 12, ["Swimming"], Now);
    private static readonly Listing Unlisted = Known with { End = Facts.NextMidnight(Known.Start, Zone)!.Value, UnknownEnd = true };

    private static Pick[] Rank(Listing listing, params Commitment[] plans)
    {
        var family = new Household(new() { ["child1-name"] = ["Mia"], ["child1-age"] = ["6"], ["child1-interests"] = ["Swimming"], ["cars"] = ["One"], ["drive"] = ["30 minutes"] },
            new(43, -79, Zone)) { Plans = plans };
        return Ranking.ForDay(family, Today, Now, [new(listing, 10)]);
    }

    private static Commitment Plan(string day, string start, string end) => new(Guid.NewGuid(), "Piano", day, start, end);

    [Fact]
    public void TheTimeReadsEndUnlistedAndANormalListingShowsItsEnd()
    {
        Assert.Equal("1:00 PM · end unlisted", Assert.Single(Rank(Unlisted)).When);
        Assert.Equal("1:00 PM – 2:00 PM", Assert.Single(Rank(Known)).When);
    }

    [Fact]
    public void ThePlaceholderEndIsLocalMidnightOfTheSameDay()
    {
        var local = TimeZoneInfo.ConvertTimeBySystemTimeZoneId(Unlisted.End, Zone);
        Assert.Equal(new DateTime(2026, 7, 12), local.DateTime);
    }

    [Fact]
    public void ALaterPlanOnTheSameDayExcludesAnUnlistedEndButNotAKnownOne()
    {
        var evening = Plan("Saturday", "20:00", "21:00");
        Assert.Empty(Rank(Unlisted, evening));
        Assert.Single(Rank(Known, evening));
    }

    [Fact]
    public void APlanOnTheNextDayDoesNotAffectIt() =>
        Assert.Single(Rank(Unlisted, Plan("Sunday", "09:00", "10:00")));
}
