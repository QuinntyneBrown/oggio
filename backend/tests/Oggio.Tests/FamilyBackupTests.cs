using Oggio.Application.Outings;
using Oggio.Domain;

namespace Oggio.Tests;

public class FamilyBackupTests
{
    private static readonly DateTimeOffset Now = new(2031, 11, 1, 12, 0, 0, TimeSpan.Zero);
    private static readonly Listing Main = new("Café club", Now.AddHours(2), Now.AddHours(3),
        "West wing", 44, -79, "https://example.org/first", 0, 6, 12, ["Play"], Now);
    private static readonly Listing Other = Main with
    {
        Title = "Games", Venue = "Park", Latitude = 44.02, Start = Main.Start.AddMinutes(15),
        End = Main.End.AddMinutes(15), Url = "https://example.org/second"
    };
    private static FamilyOption Trip(Listing e) => new(e, 20, ["Play"], "Checked", null);
    private static FamilyResult Plans(params FamilyOption[] options) => new("a", "America/Toronto", default, default, options);

    [Fact]
    public void AReachableBackupCanBeBelowTheShortlistAndLeavesAllRanksIntact()
    {
        var plan = Plans(Trip(Main), Trip(Other with { Title = "Too soon", Start = Other.Start.AddSeconds(-1) }),
            Trip(Other with { Title = "Out of time", RegisterBy = Other.Start.AddMinutes(-20) }), Trip(Other));
        var before = plan.Shortlist().ToArray();
        var answer = FamilyBackup.Find(plan, Now, 15);
        Assert.NotNull(answer);
        Assert.Equal(4, answer.Rank);
        Assert.Equal(Main.Start.AddMinutes(-20), answer.DecisionAt);
        Assert.Equal(Other.Start.AddMinutes(-20), answer.LeaveBy);
        Assert.Same(plan.Options[3], answer.Option);
        Assert.Equal(before, plan.Shortlist());
        Assert.Null(FamilyBackup.Find(plan, Now, 16));
        Assert.Null(FamilyBackup.Find(plan, Now, 15, _ => false));
    }

    [Fact]
    public void RechecksMustBeCurrentAndADifferentNameDoesNotMakeADifferentSite()
    {
        foreach (var rejected in new[]
        {
            Other with { Venue = "West-Wing" }, Other with { Title = " CAFE   club " },
            Other with { Latitude = Main.Latitude + .0002 }, Other with { VerifiedAt = null },
            Other with { VerifiedAt = Now - Verification.MaxAge }, Other with { UnknownEnd = true },
            Other with { PublisherUpdatedAt = Now.AddDays(-3) }, Other with { HoursUncertain = true },
            Other with { StartConflict = new("https://example.org/", Now) },
            Other with { Facility = new("https://example.org/", false, Notice.Alert, Now) },
            Other with { Facility = new("https://example.org/", false, Notice.ClosureReported, Now) },
            Other with { Facility = new("https://example.org/", true, Notice.Unknown, null) }
        })
            Assert.Null(FamilyBackup.Find(Plans(Trip(Main), Trip(rejected)), Now, 0));
        var lesson = Trip(Other) with { EarlierPart = new("Part 1", Now, Main.Url) };
        Assert.Null(FamilyBackup.Find(Plans(Trip(Main), lesson), Now, 0));
        Assert.Null(FamilyBackup.Find(Plans(), Now, 0));
        Assert.Null(FamilyBackup.Find(Plans(Trip(Main)), Now, 0));
        Assert.Throws<ArgumentOutOfRangeException>(() => FamilyBackup.Find(Plans(), Now, -1));
        Assert.Throws<ArgumentOutOfRangeException>(() => FamilyBackup.Find(Plans(), Now, 241));
    }

    [Fact]
    public void LeaveTimesIncludeTravelPaddingAndArrivalTimeAcrossTheRepeatedHour()
    {
        var decision = new DateTimeOffset(2031, 11, 2, 5, 50, 0, TimeSpan.Zero);
        var nextLeave = decision.AddMinutes(20);
        var a = Trip(Main with { Start = decision.AddMinutes(40), End = decision.AddMinutes(95) })
            with { Trip = new(25, decision, decision.AddMinutes(120)) };
        var b = Trip(Other with { Start = nextLeave.AddMinutes(45), End = nextLeave.AddMinutes(95) })
            with { Trip = new(30, nextLeave, nextLeave.AddMinutes(125)) };
        Assert.Null(FamilyBackup.Find(Plans(a, b), Now, 21));
        var match = FamilyBackup.Find(Plans(a, b), Now, 20);
        Assert.NotNull(match);
        Assert.Equal(TimeSpan.FromHours(-4), match.DecisionAt.Offset);
        Assert.Equal(TimeSpan.FromHours(-5), match.LeaveBy.Offset);
        Assert.Equal(TimeSpan.FromMinutes(20), match.LeaveBy - match.DecisionAt);
    }
}
