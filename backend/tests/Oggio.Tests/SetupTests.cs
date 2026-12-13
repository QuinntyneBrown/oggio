// Acceptance Test
// Traces to: L2-019, L2-021, L2-083
using Oggio.Domain;
using Oggio.Application.Households;
namespace Oggio.Tests;

public class SetupTests
{
    private static readonly Catalog Data = new(["Swimming", "Music"], new() { ["Toronto"] = new(43.65, -79.38, "America/Toronto") });
    private static Household Answer(params string[] answers)
    {
        var family = new Household([]);
        foreach (var text in answers)
        {
            var key = Onboarding.View(family, Data).Next;
            Assert.NotNull(key);
            family = Onboarding.Save(family, key, text.Split(','), Data);
        }
        return family;
    }
    [Fact]
    public void AsksWalkersForTravelTimeAndCoarsensLocation()
    {
        var family = Answer("Ada", "On my own", "No", "", "Toronto", "None");
        var path = Onboarding.View(family, Data);
        Assert.Equal("travel", path.Next);
        Assert.Equal("Furthest you'll travel", path.Steps.Last().Question);
        Assert.Null(path.Steps.Last().Values);
        var saved = Onboarding.Save(family, "travel", ["5"], Data);
        Assert.Equal(5, saved.TravelLimit());
        Assert.Equal("commitments", Onboarding.View(saved, Data).Next);
        Assert.Equal("America/Toronto", family.Home?.Zone);
        Assert.Equal("43.65", family.Answers["location"][0]);
        Assert.Empty(family.Answers["faith"]);
        Assert.Equal("location", Onboarding.View(Answer("A", "On my own", "No", "Other"), Data).Next);
    }
    [Fact]
    public void KeepsLegacyDriveLimitUntilTheSliderIsSaved()
    {
        var old = Answer("Ada", "On my own", "No", "", "Toronto", "One") with { ResumeKey = null };
        old.Answers["drive"] = ["90+ minutes"];
        old.Answers["commitments"] = [];
        var journey = Onboarding.View(old, Data);
        Assert.Null(journey.Next);
        Assert.Equal("60", Assert.Single(journey.Steps.Single(s => s.Key == "travel").Values!));
        Assert.Equal(120, old.TravelLimit());

        var changed = Onboarding.Save(old, "travel", ["35"], Data);
        Assert.Equal(35, changed.TravelLimit());
        Assert.DoesNotContain("drive", changed.Answers.Keys);
        Assert.Equal("commitments", Onboarding.View(changed, Data).Next);
    }
    [Fact]
    public void CollectsPartnerAndRepeatedChildrenAndForgetsRemovedPeople()
    {
        var family = Answer("Ada", "With a partner", "Jo", "34", "Music", "Yes", "Mia", "6", "Swimming,Music", "Yes", "Ben", "2", "Music", "No", "", "43.653231,-79.381091,America/Toronto", "One", "30");
        Assert.Equal(43.65, family.Home?.Latitude);
        Assert.Equal(-79.38, family.Home?.Longitude);
        Assert.Contains("Ben", Onboarding.View(family, Data).Steps.Single(s => s.Key == "child2-interests").Question);
        Assert.Equal(2, family.Answers["child1-interests"].Length);
        var single = Onboarding.Save(family, "partner", ["On my own"], Data);
        Assert.DoesNotContain("partner-name", single.Answers.Keys);
        var none = Onboarding.Save(single, "kids", ["No"], Data);
        Assert.DoesNotContain(none.Answers.Keys, k => k.StartsWith("child", StringComparison.Ordinal));
    }
    [Fact]
    public void RefusesBadAgesTypedInterestsAndUnknownLocations()
    {
        Assert.Throws<ArgumentException>(() => Answer("A", "With a partner", "B", "-1"));
        Assert.Throws<ArgumentException>(() => Answer("A", "On my own", "Yes", "B", "18"));
        Assert.Throws<ArgumentException>(() => Answer("A", "On my own", "Yes", "B", "4", "anything"));
        Assert.Throws<ArgumentException>(() => Answer("A", "On my own", "No", "", "Atlantis"));
        Assert.Throws<ArgumentException>(() => Answer("A", "On my own", "No", "", "-91,0,America/Toronto"));
    }
    [Fact]
    public async Task PersistsEachAnswerBeforeReturningTheFollowingQuestion()
    {
        var store = new FakeHouseholds();
        store.Families["id"] = Answer("Ada");
        var result = await new SaveStepHandler(store, Data).Handle(new("id", "partner", ["On my own"]), default);
        Assert.Equal("kids", result.Next);
        Assert.Equal("On my own", store.Families["id"].Answers["partner"][0]);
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
        var family = Answer("Ada", "On my own", "No", "", "45.43,-75.71,America/Toronto", "One", "30", "");
        Assert.Equal("Ottawa", Onboarding.View(family, data).PlaceName);
        Assert.Equal(["45.43", "-75.71", "America/Toronto"], family.Answers["location"]);
    }
}
