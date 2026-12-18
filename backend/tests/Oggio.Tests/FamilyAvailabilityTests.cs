// Acceptance Test
// Traces to: L2-024, L2-044, L2-390
// Description: Verify notice, travel buffers and household availability rules narrow the search at exact local boundaries.
using System.Text;
using Oggio.Application.Outings;
using Oggio.Domain;
using Oggio.Infrastructure;

namespace Oggio.Tests;

public class FamilyAvailabilityTests
{
    private static readonly Catalog Data = LocalData.Load();
    private static readonly Place Home = new(43, -79, "America/Toronto");
    private static readonly FamilyQuery Family = new("one", Home, 1, [3, 9], false, 5, Enum.GetValues<DayOfWeek>(),
        TimeOnly.MinValue, TimeOnly.MaxValue, AdmissionPreference.Free, ["Books"]);
    private static readonly DateTimeOffset Start = new(2028, 3, 5, 15, 0, 0, TimeSpan.Zero);
    private static readonly Listing Event = new("Reading", Start, Start.AddHours(1), "Park",
        Home.Latitude, Home.Longitude, "https://example.org/books", 0, 0, 17, ["Books"], null);

    private static FamilyAvailability Read(string input)
    {
        using var json = new MemoryStream(Encoding.UTF8.GetBytes(input));
        return FamilyAvailability.Read(json, [Family]);
    }

    private static FamilyOption[] Find(FamilyAvailability? plan, Listing? item = null, FamilyQuery? query = null,
        DateTimeOffset? now = null) => Assert.Single(FamilySearch.Find([query ?? Family], [item ?? Event],
            new StraightLine(Data), now ?? Start.AddDays(-1), Data, availability: plan)).Options;

    [Fact]
    public void MeasuresNoticeAtDepartureAndBeforeTheRegistrationDeadline()
    {
        var plan = Read("""{"rules":[],"minimumNoticeMinutes":1440}""");
        Assert.Equal(1440, Read(plan.Json()).MinimumNoticeMinutes);
        var first = Start.AddMinutes(-4);
        var now = first.AddDays(-1);
        var option = Assert.Single(Find(plan, now: now));
        Assert.Equal(first, option.Trip!.LeaveBy);
        Assert.Empty(Find(plan, now: now.AddTicks(1)));
        Assert.Empty(Find(plan with { ArriveEarlyMinutes = 1 }, now: now));
        Assert.Empty(Find(plan with { TravelBufferPercent = 1 }, now: now));
        Assert.Empty(Find(plan, Event with { RegisterBy = first }, now: now));
        Assert.Single(Find(plan, Event with { RegisterBy = first.AddSeconds(1) }, now: now));
        Assert.Single(Find(null, Event with { RegisterBy = first }, now: now));
        Assert.DoesNotContain("minimumNoticeMinutes", new FamilyAvailability([], 15).Json());
    }

    [Theory]
    [InlineData(3, 12, -4, 1)]
    [InlineData(11, 5, -5, -1)]
    public void UsesElapsedNoticeThroughClockChanges(int month, int day, int offset, int shift)
    {
        var plan = Read("""{"rules":[],"minimumNoticeMinutes":1440}""");
        var departure = new DateTimeOffset(2028, month, day, 10, 0, 0, TimeSpan.FromHours(offset));
        var at = departure.AddMinutes(4);
        var listing = Event with { Start = at, End = at.AddHours(1) };
        var yesterday = new DateTimeOffset(2028, month, day - 1, 10, 0, 0, TimeSpan.FromHours(offset - shift));
        Assert.Equal(shift < 0, Find(plan, listing, now: yesterday).Length == 1);
        Assert.Single(Find(plan, listing, now: departure.AddHours(-24)));
    }

    [Fact]
    public void OptionalScheduleChecksOnlyNarrowTheBaseSearchAndKeepTripLimits()
    {
        var now = Start.AddDays(-1);
        var plan = Read("""{"rules":[],"requireScheduleCheck":true}""");
        Assert.True(Read(plan.Json()).RequireScheduleCheck);
        var checkedEvent = Event with { VerifiedAt = now.AddMinutes(-1) };
        var current = Assert.Single(Find(plan, checkedEvent));
        Assert.NotNull(current.Trip);
        Assert.Equal(checkedEvent.Url, current.Event.Url);
        Assert.Single(Find(plan, checkedEvent with { PublisherUpdatedAt = now - Verification.MaxAge + TimeSpan.FromTicks(1) }));
        // A schedule check of any age counts (L2-390).
        Assert.Single(Find(plan, checkedEvent with { VerifiedAt = now - Verification.MaxAge }));
        Assert.Single(Find(plan, checkedEvent with { VerifiedAt = now.AddDays(-30) }));
        Assert.Empty(Find(plan with { Rules = [new(HomeBy: new(10, 0))] }, checkedEvent));
        foreach (var option in new[]
        {
            Event,
            checkedEvent with { VerifiedAt = now.AddTicks(1) },
            checkedEvent with { PublisherUpdatedAt = now - Verification.MaxAge },
            checkedEvent with { PublisherUpdatedAt = now.AddTicks(1) },
            checkedEvent with { StartConflict = new("https://example.org/schedule", Start.AddMinutes(30)) },
            checkedEvent with { Facility = new("https://example.org/updates", true, Notice.ClosureReported, now) },
            checkedEvent with { Facility = new("https://example.org/updates", false, Notice.Alert, now) }
        })
        {
            Assert.Single(Find(null, option));
            Assert.Empty(Find(plan, option));
        }
    }

    [Fact]
    public void IncludesExactLocalBoundariesAndRoundsExtraTravelUpInBothDirections()
    {
        var plan = Read("""
            {"rules":[{"readyAt":"09:45","homeBy":"11:05","days":["Sunday"]}],
             "travelBufferPercent":1,"arriveEarlyMinutes":10}
            """);
        Assert.Equal(plan.Json(), Read(plan.Json()).Json());
        var choice = Assert.Single(Find(plan));
        Assert.Equal(4, choice.Minutes);
        var trip = Assert.IsType<FamilyTrip>(choice.Trip);
        Assert.Equal(5, trip.TravelMinutes);
        Assert.Equal("09:45 -05:00", trip.LeaveBy.ToString("HH:mm zzz"));
        Assert.Equal("11:05 -05:00", trip.HomeAt?.ToString("HH:mm zzz"));
        Assert.Empty(Find(plan with { ArriveEarlyMinutes = 11 }));
        Assert.Empty(Find(plan, Event with { End = Event.End.AddSeconds(1) }));
        Assert.Empty(Find(plan, query: Family with { Minutes = 4 }));
        Assert.Null(Assert.Single(Find(null)).Trip);
    }

    [Fact]
    public void DoesNotEstimateReturnFromPlaceholderEndOrAllowAMissedDeparture()
    {
        var open = Event with { UnknownEnd = true };
        Assert.Empty(Find(new([new(HomeBy: new(22, 0))]), open));
        var plan = new FamilyAvailability([new(ReadyAt: new(8, 0))], ArriveEarlyMinutes: 15);
        Assert.Null(Assert.IsType<FamilyTrip>(Assert.Single(Find(plan, open)).Trip).HomeAt);
        var today = open with { VerifiedAt = Start.AddHours(-1) };
        Assert.Single(Find(plan, today, now: Start.AddMinutes(-19)));
        Assert.Empty(Find(plan, today, now: Start.AddMinutes(-18)));
    }

    [Fact]
    public void IntersectsAllApplicableLimitsAndRespectsHouseholdsAgesAndLocalHolidays()
    {
        var plan = Read("""
            {"rules":[{"readyAt":"15:00","days":["sunday"],"minAge":6,"families":["ONE"],
                       "except":[{"from":"2028-03-12","through":"2028-03-19"}]},
                      {"homeBy":"18:00","maxAge":4}]}
            """);
        Assert.Empty(Find(plan));
        Assert.Single(Find(plan, query: Family with { Id = "two" }));
        Assert.Single(Find(plan, query: Family with { Ages = [3] }));
        Assert.Single(Find(plan, Event with { Start = Start.AddDays(1), End = Event.End.AddDays(1) }));
        foreach (var offset in new[] { 7, 14 })
        {
            var holiday = Event with { Start = Start.AddDays(offset), End = Event.End.AddDays(offset) };
            Assert.Single(Find(plan, holiday, now: holiday.Start.AddDays(-1)));
            Assert.Empty(Find(plan, holiday with { End = holiday.End.AddHours(6) }, now: holiday.Start.AddDays(-1)));
        }
    }

    [Fact]
    public void AppliesTravelInElapsedTimeAcrossTheSpringClockChange()
    {
        var change = new DateTimeOffset(2028, 3, 12, 7, 1, 0, TimeSpan.Zero);
        var showing = Event with { Start = change, End = change.AddHours(1) };
        var plan = new FamilyAvailability([new(new(1, 57), new(4, 5))]);
        var trip = Assert.IsType<FamilyTrip>(Assert.Single(Find(plan, showing)).Trip);
        Assert.Equal("01:57 -05:00", trip.LeaveBy.ToString("HH:mm zzz"));
        Assert.Equal("04:05 -04:00", trip.HomeAt?.ToString("HH:mm zzz"));
    }

    [Fact]
    public void LocalDayLimitsExcludeTripsAcrossMidnight()
    {
        var midnight = Start.AddHours(-10);
        var early = Event with { Start = midnight, End = midnight.AddHours(1) };
        var late = Event with { Start = midnight.AddHours(23), End = midnight.AddDays(1) };
        Assert.Empty(Find(new([new(ReadyAt: TimeOnly.MinValue)]), early));
        Assert.Empty(Find(new([new(HomeBy: TimeOnly.MaxValue)]), late));
    }

    [Fact]
    public void RejectsStaleSourcesEvenWhenThereAreNoEligibleEvents()
    {
        var valid = new FamilyAvailability([new(new(9, 0))], Coverage: new(new(2028, 3, 4), new(2028, 3, 17)));
        Assert.Single(Find(valid));
        Assert.Throws<ArgumentException>(() => Find(valid, now: Start));
        Assert.Throws<ArgumentException>(() => Find(valid, now: Start.AddDays(-2)));
    }

    [Theory]
    [InlineData("null")]
    [InlineData("{}")]
    [InlineData("""{"rules":[]}""")]
    [InlineData("""{"rules":[],"requireScheduleCheck":false}""")]
    [InlineData("""{"rules":[],"requireScheduleCheck":"true"}""")]
    [InlineData("""{"rules":[],"requireScheduleCheck":1}""")]
    [InlineData("""{"rules":[],"requireScheduleCheck":true,"requireScheduleCheck":true}""")]
    [InlineData("""{"rules":[null]}""")]
    [InlineData("""{"rules":[{}]}""")]
    [InlineData("""{"rules":[{"readyAt":"9:10"}]}""")]
    [InlineData("""{"rules":[{"readyAt":"14:00","homeBy":"13:59"}]}""")]
    [InlineData("""{"rules":[{"homeBy":"24:00"}]}""")]
    [InlineData("""{"rules":[{"homeBy":"17:00","minAge":18}]}""")]
    [InlineData("""{"rules":[{"homeBy":"17:00","maxage":10}]}""")]
    [InlineData("""{"rules":[{"homeBy":"17:00","families":["other"]}]}""")]
    [InlineData("""{"rules":[{"homeBy":"17:00","families":["one","One"]}]}""")]
    [InlineData("""{"rules":[{"homeBy":"17:00","days":["Monday, Tuesday"]}]}""")]
    [InlineData("""{"rules":[{"homeBy":"17:00","days":[0]}]}""")]
    [InlineData("""{"rules":[{"homeBy":"17:00","days":["0"]}]}""")]
    [InlineData("""{"rules":[{"homeBy":"17:00","days":["Sunday","SUNDAY"]}]}""")]
    [InlineData("""{"rules":[{"homeBy":"17:00","except":[null]}]}""")]
    [InlineData("""{"rules":[{"homeBy":"17:00","except":[{"from":"2029-05-03","through":"2029-05-02"}]}]}""")]
    [InlineData("""{"rules":[],"travelBufferPercent":101}""")]
    [InlineData("""{"rules":[],"travelBufferPercent":50,"travelBufferPercent":80}""")]
    [InlineData("""{"rules":[],"arriveEarlyMinutes":-1}""")]
    [InlineData("""{"rules":[],"minimumNoticeMinutes":-1}""")]
    [InlineData("""{"rules":[],"minimumNoticeMinutes":43201}""")]
    [InlineData("""{"rules":[],"minimumNoticeMinutes":1.5}""")]
    [InlineData("""{"rules":[],"minimumNoticeMinutes":"60"}""")]
    public void FailsClosedOnAmbiguousOrInvalidPlans(string text) =>
        Assert.Throws<ArgumentException>(() => Read(text));
}
