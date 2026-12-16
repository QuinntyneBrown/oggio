// Acceptance Test
// Traces to: L2-005, L2-007, L2-009, L2-012, L2-013, L2-019, L2-021, L2-022, L2-023, L2-030, L2-083
// Description: Follow the current household path, check progress, and retain only the coarse location.
using Oggio.Domain;
using Oggio.Application.Households;
namespace Oggio.Tests;

public class SetupTests
{
    private static readonly Catalog Data = new(["Swimming", "Music"], new() { ["Toronto"] = new(43.65, -79.38, "America/Toronto") });
    private static Household Answer(params HouseholdEdit[] answers) =>
        answers.Aggregate(new Household([]), (family, answer) => Onboarding.SaveGroup(family, answer, Data));

    private static readonly HouseholdEdit.About Solo = new("Ada", "solo");
    private static readonly HouseholdEdit.About Kids = new("Ada", "kids");
    private static readonly HouseholdEdit.About Family = new("Maya", "family");
    private static readonly HouseholdEdit.Partner Partner = new(new("Luca", 38, ["Swimming"]));
    private static readonly HouseholdEdit.Faith Skip = new(null);
    private static readonly HouseholdEdit.Location Toronto = new(["Toronto"]);

    [Fact]
    public void ProgressCountsApplicableQuestionsWithoutUnlockingUnansweredGroups()
    {
        var start = Onboarding.SetupView(Answer(), Data);
        Assert.Equal(7, start.Total);
        Assert.Equal("First, who's this for?", start.Steps[0].Question);
        Assert.Equal(12.5, start.Steps[0].Percent);
        Assert.Equal(2, start.Steps.Count);
        var family = Answer(Family, Partner);
        var firstChild = Onboarding.SetupView(family, Data);
        Assert.Equal(14, firstChild.Total);
        Assert.Equal(9, firstChild.Steps.Count);
        Assert.Equal("Who's at home?", firstChild.Steps[1].Question);
        Assert.Equal("What’s your child’s first name?", firstChild.Steps[5].Question);
        Assert.Equal(40, firstChild.Steps[5].Percent);
        family.Answers["child1-name"] = ["Leo"];
        family.Answers["child1-age"] = ["8"];
        family.Answers["child1-interests"] = ["Swimming"];
        family.Answers["child1-more"] = ["Yes"];
        var secondChild = Onboarding.SetupView(family, Data);
        Assert.Equal(18, secondChild.Total);
        Assert.Equal(6, secondChild.Steps[0].Percent);
        Assert.Equal("What’s your next child’s first name?", secondChild.Steps[9].Question);
        Assert.DoesNotContain(secondChild.Steps, step => step.Key == "faith");
        var finish = Onboarding.SetupView(Answer(Solo, Skip, Toronto, new HouseholdEdit.Driving(1, 25)), Data);
        Assert.Equal("Toronto", finish.PlaceName);
        Assert.Equal(finish.Total, finish.Steps.Count);
        Assert.Equal("Anything you do every week?", finish.Steps.Last().Question);
        Assert.Equal(87.5, finish.Steps.Last().Percent);
    }

    [Fact]
    public void AsksWalkersForTravelTimeAndCoarsensLocation()
    {
        var family = Answer(Solo, Skip, Toronto) with { ResumeKey = "travel" };
        family.Answers["cars"] = ["None"];
        var path = Onboarding.SetupView(family, Data);
        Assert.Equal("driving", path.Next);
        Assert.Equal("Furthest you'll travel", path.Steps.Last().Question);
        Assert.Null(path.Steps.Last().Values);
        var saved = Onboarding.SaveGroup(family, new HouseholdEdit.Driving(0, 5), Data);
        Assert.Equal(5, saved.TravelLimit());
        Assert.Equal("commitments", Onboarding.SetupView(saved, Data).Next);
        Assert.Equal("America/Toronto", family.Home?.Zone);
        Assert.Equal("43.65", family.Answers["location"][0]);
        Assert.Empty(family.Answers["faith"]);
        Assert.Equal("location", Onboarding.SetupView(Answer(Solo, new HouseholdEdit.Faith("Something else")), Data).Next);
    }

    [Fact]
    public void KeepsLegacyDriveLimitUntilTheSliderIsSaved()
    {
        var old = Answer(Solo, Skip, Toronto) with { ResumeKey = null };
        old.Answers["cars"] = ["One"];
        old.Answers["drive"] = ["90+ minutes"];
        old.Answers["commitments"] = [];
        var journey = Onboarding.SetupView(old, Data);
        Assert.Null(journey.Next);
        Assert.Equal("60", Assert.Single(journey.Steps.Single(s => s.Key == "travel").Values!));
        Assert.Equal(120, old.TravelLimit());

        var changed = Onboarding.SaveGroup(old, new HouseholdEdit.Driving(1, 35), Data);
        Assert.Equal(35, changed.TravelLimit());
        Assert.DoesNotContain("drive", changed.Answers.Keys);
        Assert.Equal("commitments", Onboarding.SetupView(changed, Data).Next);
    }

    [Fact]
    public void CollectsPartnerAndRepeatedChildrenAndForgetsRemovedPeople()
    {
        var family = Answer(Family, Partner,
            new HouseholdEdit.Children([new("Mia", 6, ["Swimming", "Music"]), new("Ben", 2, ["Music"])]),
            Skip, new HouseholdEdit.Location(["43.653231", "-79.381091", "America/Toronto"]), new HouseholdEdit.Driving(1, 30));
        Assert.Equal(43.65, family.Home?.Latitude);
        Assert.Equal(-79.38, family.Home?.Longitude);
        Assert.Contains("Ben", Onboarding.SetupView(family, Data).Steps.Single(s => s.Key == "child2-interests").Question);
        Assert.Equal(2, family.Answers["child1-interests"].Length);
        var single = Onboarding.SaveGroup(family, Kids, Data);
        Assert.DoesNotContain("partner-name", single.Answers.Keys);
        var none = Onboarding.SaveGroup(single, Solo, Data);
        Assert.DoesNotContain(none.Answers.Keys, k => k.StartsWith("child", StringComparison.Ordinal));
    }

    [Fact]
    public void RefusesBadAgesTypedInterestsAndUnknownLocations()
    {
        Assert.Throws<InvalidAnswers>(() => Answer(Family, new HouseholdEdit.Partner(new("B", -1, []))));
        Assert.Throws<InvalidAnswers>(() => Answer(Kids, new HouseholdEdit.Children([new("B", 18, [])])));
        Assert.Throws<InvalidAnswers>(() => Answer(Kids, new HouseholdEdit.Children([new("B", 4, ["anything"])])));
        Assert.Throws<InvalidAnswers>(() => Answer(Solo, Skip, new HouseholdEdit.Location(["Atlantis"])));
        Assert.Throws<InvalidAnswers>(() => Answer(Solo, Skip, new HouseholdEdit.Location(["-91", "0", "America/Toronto"])));
    }

    [Fact]
    public async Task PersistsTheGroupBeforeReturningTheFollowingQuestion()
    {
        var store = new FakeHouseholds();
        store.Families["id"] = Answer();
        var handler = new EditGroupHandler(store, Data, new FakeListings(), new Infrastructure.StraightLine(Data), TimeProvider.System, new NoScores());
        var result = await handler.Handle(new("id", Solo, Setup: true), default);
        Assert.Equal("faith", result.Next);
        Assert.Equal("Ada", store.Families["id"].Answer("name"));
        Assert.Equal("Just me", store.Families["id"].Answer("home"));
    }

    [Theory]
    [InlineData("St. John’s", "St. John's", "America/St_Johns")]
    [InlineData("St John's", "St. John's", "America/St_Johns")]
    [InlineData("Saint John", "Saint John", "America/Moncton")]
    [InlineData("Halifax Regional Municipality", "Halifax", "America/Halifax")]
    [InlineData("Trois-Rivieres", "Trois-Rivières", "America/Toronto")]
    [InlineData("Quebec City", "Québec", "America/Toronto")]
    [InlineData("Mt. Brydges", "Mount Brydges", "America/Toronto")]
    [InlineData("Dorchester", "Dorchester", "America/Toronto")]
    [InlineData("London, ON", "London", "America/Toronto")]
    [InlineData("Edmonton", "Edmonton", "America/Edmonton")]
    [InlineData("Regina", "Regina", "America/Regina")]
    [InlineData("St Boniface", "Saint-Boniface", "America/Winnipeg")]
    [InlineData("Victoria", "Victoria", "America/Vancouver")]
    [InlineData("M2N 1A1", "North York", "America/Toronto")]
    public void CalendarCitiesAndAliasesResolveOfflineToTheCorrectTimeZone(string name, string canonical, string zone)
    {
        var catalog = Infrastructure.LocalData.Load();
        var place = Place.Resolve([name], catalog);
        Assert.Equal(catalog.Places[canonical], place);
        Assert.Equal(zone, place.Zone);
        Assert.Equal(canonical, place.NearestCity(catalog));
    }

    [Fact]
    public void PostalAreasDistinguishNeighbourhoodsWithoutKeepingAStreetAddress()
    {
        var catalog = Infrastructure.LocalData.Load();
        var home = Place.Resolve(["l5a 1a1"], catalog);
        Assert.Equal(new Place(43.59, -79.61, "America/Toronto"), home);
        Assert.Equal(home, Place.Find("L5A", catalog));
        Assert.NotEqual(home, Place.Find("L5N", catalog));
        Assert.Equal("Mississauga", home.NearestCity(catalog));
    }

    [Fact]
    public void CatalogPlacesKeepTheirProvinceAndCoarsePrecision()
    {
        var catalog = Infrastructure.LocalData.Load();
        Assert.All(catalog.PlaceAliases.Values, key => Assert.True(catalog.Places.ContainsKey(key)));
        foreach (var (name, point) in catalog.Places)
        {
            Assert.True(TimeZoneInfo.TryFindSystemTimeZoneById(point.Zone, out _));
            Assert.Equal(Math.Round(point.Latitude, 2), point.Latitude);
            Assert.Equal(Math.Round(point.Longitude, 2), point.Longitude);
            if (name.Length > 3) Assert.Equal(point, Place.Find(name, catalog));
        }
        Assert.Equal(new Place(45.4, -75.84, "America/Toronto"), Place.Find("Aylmer", catalog));
        Assert.Equal(new Place(51.21, -114.47, "America/Edmonton"), Place.Find("Cochrane", catalog));
        Assert.Equal(new Place(49.16, -123.16, "America/Vancouver"), Place.Find("Richmond", catalog));
        Assert.Null(Place.Find("Springfield", catalog));
        Assert.Null(Place.Find("M", catalog));
    }

    [Fact]
    public void NamesTheNearestCityForTheSidebarWithoutRetainingTypedLocationText()
    {
        var data = new Catalog([], new()
        {
            ["K1"] = new(45.42, -75.70, "America/Toronto"),
            ["Toronto"] = new(43.65, -79.38, "America/Toronto"),
            ["Ottawa"] = new(45.42, -75.70, "America/Toronto")
        });
        var family = Answer(Solo, Skip, new HouseholdEdit.Location(["45.43", "-75.71", "America/Toronto"]),
            new HouseholdEdit.Driving(1, 30), new HouseholdEdit.Commitments());
        Assert.Equal("Ottawa", Onboarding.SetupView(family, data).PlaceName);
        Assert.Equal(["45.43", "-75.71", "America/Toronto"], family.Answers["location"]);
    }
}
