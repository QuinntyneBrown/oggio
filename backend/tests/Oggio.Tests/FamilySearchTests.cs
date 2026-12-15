// Acceptance Test
// Traces to: L2-044, L2-051
// Description: Verify merged, verified and dated listings obey each child's price, day, clock and travel limits.
// Synthetic fixtures deliberately cross local midnight and a daylight saving change.
using Oggio.Application.Outings;
using Oggio.Domain;
using Oggio.Infrastructure;

namespace Oggio.Tests;

public class FamilySearchTests
{
    private static readonly Catalog Data = LocalData.Load();
    private static readonly Place Home = new(43, -79, "America/Toronto");
    private static readonly FamilyQuery Family = new("one", Home, 1, [5, 9], false, 35,
        [DayOfWeek.Sunday], new(10, 0), new(15, 0), AdmissionPreference.Free, ["Skating", "Books"]);
    private static readonly DateTimeOffset Now = new(2028, 3, 5, 1, 0, 0, TimeSpan.Zero);

    private static Listing At(DateTimeOffset start) =>
        new("Skate", start, start.AddHours(1), "Arena", Home.Latitude, Home.Longitude, "https://example.org/ice",
            0, 5, 9, [], null, ChildRequired: true);

    [Fact]
    public void CorroboratingAccentVariantsTakeOnlyOneSlotWithoutLosingEitherPublisher()
    {
        var first = At(Now) with { Title = "L'été Quartet" };
        var other = first with { Title = "L'ete Quartet", Url = "https://board.example/show" };
        var third = first with { Title = "Two ensembles" };
        var fourth = first with { Title = "Evening quintet" };
        FamilyResult Results(params Listing[] events) => new("a", Home.Zone, default, default,
            events.Select(e => new FamilyOption(e, 1, [], "Early look", null)).ToArray());
        var matches = SearchTopics.Include([first, other, third, fourth], Data);
        var result = Results(matches);
        Assert.Equal(4, result.Options.Length);
        Assert.Equal([first.Title, third.Title, fourth.Title], result.Shortlist().Select(o => o.Event.Title));
        Assert.All(result.Options.Where(o => o.Event.Title != third.Title), o => Assert.Contains("Live music", o.Event.Interests));
        Assert.Single(Results(first, first with { Title = "L'e\u0301te\u0301  quartet", Venue = "Other" }).Shortlist());
        foreach (var different in new[]
        {
            other with { Venue = "Other" }, other with { Price = 1 }, other with { MinAge = 6 },
            other with { MaxAge = 10 }, other with { End = first.End.AddMinutes(2) },
            other with { Start = Now.AddMinutes(1) }, other with { UnknownEnd = true },
            other with { Title = "L-ete Quartet" }
        })
            Assert.Equal(2, Results(first, different).Shortlist().Count());
    }

    [Fact]
    public void OlderAvailabilityKeepsFuturePlanningButCannotConfirmToday()
    {
        var start = new DateTimeOffset(2028, 3, 5, 15, 0, 0, TimeSpan.Zero);
        var instant = start.AddHours(-2);
        var row = At(start) with { VerifiedAt = instant, PublisherUpdatedAt = instant - Verification.MaxAge };
        FamilyOption[] Search(Listing item) => FamilySearch.Find([Family], [item],
            new StraightLine(Data), instant, Data).Single().Options;
        Assert.Empty(Search(row));
        Assert.Single(Search(row with { PublisherUpdatedAt = instant.AddMinutes(-1) }));
        Assert.Single(Search(row with { PublisherUpdatedAt = null }));
        var future = row with { Start = start.AddDays(7), End = start.AddDays(7).AddHours(1) };
        Assert.Equal("Check availability", Assert.Single(Search(future)).Confidence);
    }

    [Fact]
    public void ARequiredRegistrationDeadlineIsExclusiveEvenOnAnUnmergedSnapshot()
    {
        var item = At(new(2028, 3, 12, 19, 0, 0, TimeSpan.Zero)) with { RegisterBy = Now };
        FamilyOption[] Options(DateTimeOffset instant) => FamilySearch.Find([Family],
            [item], new StraightLine(Data), instant, Data).Single().Options;
        Assert.Single(Options(Now.AddSeconds(-1)));
        Assert.Empty(Options(Now));
        Assert.Empty(Options(Now.AddDays(1)));
    }

    [Fact]
    public void EnforcesEachChildPriceDayLocalClockAndTravelAcrossTheSpringChange()
    {
        var first = At(new(2028, 3, 5, 15, 0, 0, TimeSpan.Zero));
        var last = At(new(2028, 3, 12, 19, 0, 0, TimeSpan.Zero));
        var results = FamilySearch.Find([Family, Family with { Id = "two", Ages = [5, 10] }],
            [first, first, last, At(first.Start.AddMinutes(-1)), At(last.Start.AddMinutes(1)),
                At(first.Start.AddDays(1)), At(last.Start.AddDays(7)),
                first with { Title = "Paid skate", Price = 1 }, first with { Title = "Private skate", Price = null },
                first with { Title = "Far skate", Latitude = 45 }, first with { Title = "Older skate", MinAge = 6 },
                first with { Title = "Younger skate", MaxAge = 8 }, first with { Title = "Badminton" }],
            new StraightLine(Data), Now, Data);
        Assert.Equal(new DateOnly(2028, 3, 4), results[0].From);
        Assert.Equal(new DateOnly(2028, 3, 17), results[0].Through);
        Assert.Equal([first.Start, last.Start], results[0].Options.Select(o => o.Event.Start));
        Assert.All(results[0].Options, o => Assert.Equal(["Skating"], o.Interests));
        Assert.Empty(results[1].Options);
    }

    [Fact]
    public void AGroupForTheChildsAgeCanBeatAnExtraInterestButNotAnExcessiveTrip()
    {
        var start = new DateTimeOffset(2028, 3, 5, 15, 0, 0, TimeSpan.Zero);
        var infant = At(start.AddHours(1)) with
        {
            Title = "Caregiver circle", Interests = ["Play"], MinAge = 0, MaxAge = 0, BirthToMonths = 12
        };
        var longer = infant with { Title = "Activity room", BirthToMonths = 18, Start = start, End = start.AddHours(1) };
        var broad = longer with
        {
            Title = "Group", MaxAge = 6, BirthToMonths = null, Interests = ["Play", "Books"], Category = "Play, Books"
        };
        var distant = infant with { Title = "Nursery", Latitude = 43.08 };
        var query = Family with { Ages = [0], Interests = ["Play", "Books"] };
        var result = FamilySearch.Find([query, query with { Id = "older", Ages = [1] }],
            [broad, longer, distant, infant], new StraightLine(Data), Now, Data);
        Assert.Equal([infant.Title, longer.Title, broad.Title, distant.Title],
            result[0].Options.Select(o => o.Event.Title));
        Assert.Equal(broad.Title, Assert.Single(result[1].Options).Event.Title);
    }

    [Fact]
    public void GivesAnExactSiblingRangeOneTopicWithoutOverridingTheFirstInterest()
    {
        var day = new DateTimeOffset(2028, 3, 5, 15, 0, 0, TimeSpan.Zero);
        var exact = At(day.AddHours(1)) with { Title = "Exact", Interests = ["Skating"] };
        var wide = At(day) with { Title = "General", Interests = ["Skating", "Books"], MinAge = 4, MaxAge = 10 };
        var second = At(day) with { Title = "Other", Interests = ["Books"] };
        var rows = FamilySearch.Find([Family, Family with { Id = "siblings", Ages = [6, 8] }],
            [second, wide, exact], new StraightLine(Data), Now, Data);
        Assert.Equal([exact.Title, wide.Title, second.Title], rows[0].Options.Select(o => o.Event.Title));
        Assert.Equal([wide.Title, exact.Title, second.Title], rows[1].Options.Select(o => o.Event.Title));
    }

    [Fact]
    public void PrefersNearbyAgeSpecificSessionsOverIncidentalExtraTopics()
    {
        var start = new DateTimeOffset(2028, 3, 5, 15, 0, 0, TimeSpan.Zero);
        var infant = At(start) with { Title = "Baby play", MinAge = 0, MaxAge = 0, Interests = ["Play"] };
        var broad = infant with { Title = "Family play", MaxAge = 17, Interests = ["Play", "Books"] };
        var distant = infant with { Title = "Baby stories and play", Latitude = 43.08, Interests = ["Play", "Books"] };
        var query = Family with { Ages = [0], Interests = ["Play", "Books"] };
        var result = FamilySearch.Find([query, query with { Id = "two", Ages = [0, 6] }],
            [broad, distant, infant], new StraightLine(Data), Now, Data);
        Assert.Equal(3, result[0].Options.Length);
        Assert.Equal(infant.Title, result[0].Options[0].Event.Title);
        Assert.Equal(broad.Title, Assert.Single(result[1].Options).Event.Title);
    }

    [Fact]
    public void PrefersAConfirmedFamilySessionOverGeneralHoursWithTheSameTrip()
    {
        var early = At(new(2028, 3, 5, 15, 0, 0, TimeSpan.Zero)) with
        {
            MinAge = 0, MaxAge = 120, ChildRequired = false, VerifiedAt = Now
        };
        var shared = early with
        {
            Title = "Family skate", Start = early.Start.AddHours(1), End = early.End.AddHours(1),
            ChildRequired = true, VerifiedAt = null
        };
        var results = FamilySearch.Find([Family], [early, shared], new StraightLine(Data), Now, Data);
        Assert.Equal(shared.Title, results.Single().Options.First().Event.Title);
    }

    [Fact]
    public void DistinguishesTwoExplicitInterestsFromOneOrTwoIncidentalTags()
    {
        var one = At(new(2028, 3, 5, 15, 0, 0, TimeSpan.Zero)) with
        {
            Title = "Practice", Category = "Sports", Interests = ["Football"], MinAge = 0,
            MaxAge = 120, ChildRequired = false
        };
        var words = one with { Title = "An afternoon", Interests = ["Football", "Live sports"] };
        var game = words with { Title = "League fixture", Category = "Live sports · Football", Price = null };
        var fan = Family with { Interests = ["Football", "Live sports"], Admission = AdmissionPreference.Any };
        var results = FamilySearch.Find([fan, fan with { Admission = AdmissionPreference.PreferFree }],
            [one, words, game], new StraightLine(Data), Now, Data);
        Assert.Equal([game.Title, words.Title, one.Title], results[0].Options.Select(x => x.Event.Title));
        Assert.Equal(words.Title, results[1].Options[0].Event.Title);
    }

    [Fact]
    public void PlansForTheWholeGroupWithTheTightestApplicableRatio()
    {
        var rules = new SupervisionPolicy(new("https://example.org/admission"), [new(4, 2), new(8, 4)]);
        Assert.Equal(0, rules.PlanFor([10, 11]));
        Assert.Equal(1, rules.PlanFor([4, 5, 11]));
        Assert.Equal(1, rules.PlanFor([5, 6, 8, 8]));
        Assert.Equal(2, rules.PlanFor([5, 6, 8, 8, 7]));
        var show = At(new(2028, 3, 5, 15, 0, 0, TimeSpan.Zero)) with
        {
            Supervision = rules, MinAge = 0, MaxAge = 17
        };
        var family = Family with { Ages = [4, 6, 7, 16] };
        var rows = FamilySearch.Find([family, family with { Adults = 2, Id = "two" }],
            [show], new StraightLine(Data), Now, Data);
        Assert.Empty(rows[0].Options);
        Assert.Equal(new SupervisionEstimate(2, rules.Evidence), Assert.Single(rows[1].Options).Supervision);
    }

    private static readonly Listing Intro = At(new(2028, 3, 5, 15, 0, 0, TimeSpan.Zero)) with
    {
        Title = "Forest Makers 5+, Part 1 (Sketches)", Provider = "Studio",
        Url = "https://example.org/intro", Interests = ["Crafts"], VerifiedAt = Now
    };
    private static readonly Listing Workshop = Intro with
    {
        Title = "Forest Makers Part 2 (Sculpture)", Url = "https://example.org/clay",
        Start = Intro.Start.AddDays(7), End = Intro.End.AddDays(7), Interests = ["Crafts", "Painting"]
    };

    [Fact]
    public void SurfacesEarlierPartsOfTheSameProgrammeWithoutRequiringAttendance()
    {
        var queries = new[]
        {
            Family with { Interests = ["Crafts", "Painting"] },
            Family with { Id = "two", Interests = ["Painting", "Crafts"] },
            Family with { Id = "three", Interests = ["Painting"] }
        };
        var results = FamilySearch.Find(queries, [Workshop, Intro], new StraightLine(Data), Now, Data);
        Assert.Equal([Intro.Title, Workshop.Title], results[0].Options.Select(o => o.Event.Title));
        Assert.Equal(Workshop.Title, results[1].Options[0].Event.Title);
        Assert.Equal(Workshop.Title, Assert.Single(results[2].Options).Event.Title);
        Assert.Null(results[0].Options[0].EarlierPart);
        Assert.All(results, row => Assert.Equal(new EarlierPart(Intro.Title, Intro.Start, Intro.Url),
            row.Options.Single(o => o.Event.Title == Workshop.Title).EarlierPart));
    }

    [Fact]
    public void AvoidsLinkingUnrelatedAmbiguousOrWithdrawnSessions()
    {
        void Unlinked(params Listing[] others)
        {
            var family = Family with { Interests = ["Painting"] };
            var result = FamilySearch.Find([family], [Workshop, .. others], new StraightLine(Data), Now, Data);
            Assert.Null(Assert.Single(result[0].Options).EarlierPart);
        }
        Unlinked();
        Unlinked(Intro with { Provider = "Other" });
        Unlinked(Intro with { Venue = "Other hall" });
        Unlinked(Intro with { Latitude = 44 });
        Unlinked(Intro with { MinAge = 15, MaxAge = 18 });
        Unlinked(Intro with { Url = "https://other.example/intro" });
        Unlinked(Intro with { Title = "Forest Models Part 1" });
        Unlinked(Intro with { Title = "Forest Makers Part 10" });
        Unlinked(Intro with { HoursUncertain = true });
        Unlinked(Intro with { Start = Workshop.Start, End = Workshop.End });
        Unlinked(Intro with { Start = Now.AddDays(-2), End = Now.AddDays(-1) });
        Unlinked(Intro, Intro with { Start = Intro.Start.AddHours(3), End = Intro.End.AddHours(3) });
    }

    [Fact]
    public void PreservesSameDayConfirmationAndRanksFirstInterestBeforeFallbacks()
    {
        var now = Now.AddHours(12);
        var skate = At(now.AddHours(2)) with { VerifiedAt = now, Price = null };
        var query = Family with { Admission = AdmissionPreference.PreferFree };
        var result = Assert.Single(FamilySearch.Find([query],
            [skate with { Title = "Unchecked skate", VerifiedAt = null },
                skate with { Title = "Stories", Price = 0 }, skate,
                skate with { Title = "Afternoon skate", Price = 0, Start = skate.Start.AddMinutes(30) }],
            new StraightLine(Data), now, Data, 1));
        Assert.Equal(["Afternoon skate", "Skate", "Stories"], result.Options.Select(x => x.Event.Title));
    }
}
