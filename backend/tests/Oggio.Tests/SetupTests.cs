// Acceptance Test
// Traces to: L2-005, L2-007, L2-009, L2-012, L2-013, L2-019, L2-021, L2-022, L2-023, L2-030, L2-083
// Description: Follow the current household path, check progress, and retain only the coarse location.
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
            family = Onboarding.Save(family, key, text.Length == 0 ? [] : key == "home" ? [text] : text.Split(','), Data);
        }
        return family;
    }

    [Fact]
    public void ProgressCountsApplicableQuestionsWithoutUnlockingUnansweredSteps()
    {
        var start = Onboarding.View(Answer(), Data);
        Assert.Equal(7, start.Total);
        Assert.Equal("First, who's this for?", Assert.Single(start.Steps).Question);
        Assert.Equal(12.5, start.Steps[0].Percent);
        var firstChild = Onboarding.View(Answer("Maya", "Me, a partner and kids", "Luca", "38", "Swimming"), Data);
        Assert.Equal(14, firstChild.Total);
        Assert.Equal(6, firstChild.Steps.Count);
        Assert.Equal("Who's at home?", firstChild.Steps[1].Question);
        Assert.Equal("What’s your child’s first name?", firstChild.Steps.Last().Question);
        Assert.Equal(40, firstChild.Steps.Last().Percent);
        var secondChild = Onboarding.View(Answer("Maya", "Me, a partner and kids", "Luca", "38", "Swimming",
            "Leo", "8", "Swimming", "Yes"), Data);
        Assert.Equal(18, secondChild.Total);
        Assert.Equal(6, secondChild.Steps[0].Percent);
        Assert.Equal("What’s your next child’s first name?", secondChild.Steps.Last().Question);
        var finish = Onboarding.View(Answer("Maya", "Just me", "", "Toronto", "One", "25"), Data);
        Assert.Equal("Toronto", finish.PlaceName);
        Assert.Equal(finish.Total, finish.Steps.Count);
        Assert.Equal("Anything you do every week?", finish.Steps.Last().Question);
        Assert.Equal(87.5, finish.Steps.Last().Percent);
    }

    [Fact]
    public void AsksWalkersForTravelTimeAndCoarsensLocation()
    {
        var family = Answer("Ada", "Just me", "", "Toronto", "None");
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
        Assert.Equal("location", Onboarding.View(Answer("A", "Just me", "Something else"), Data).Next);
    }
    [Fact]
    public void KeepsLegacyDriveLimitUntilTheSliderIsSaved()
    {
        var old = Answer("Ada", "Just me", "", "Toronto", "One") with { ResumeKey = null };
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
        var family = Answer("Ada", "Me, a partner and kids", "Jo", "34", "Music", "Mia", "6", "Swimming,Music", "Yes", "Ben", "2", "Music", "No", "", "43.653231,-79.381091,America/Toronto", "One", "30");
        Assert.Equal(43.65, family.Home?.Latitude);
        Assert.Equal(-79.38, family.Home?.Longitude);
        Assert.Contains("Ben", Onboarding.View(family, Data).Steps.Single(s => s.Key == "child2-interests").Question);
        Assert.Equal(2, family.Answers["child1-interests"].Length);
        var single = Onboarding.Save(family, "home", ["Me and my kids"], Data);
        Assert.DoesNotContain("partner-name", single.Answers.Keys);
        var none = Onboarding.Save(single, "home", ["Just me"], Data);
        Assert.DoesNotContain(none.Answers.Keys, k => k.StartsWith("child", StringComparison.Ordinal));
    }
    [Fact]
    public void RefusesBadAgesTypedInterestsAndUnknownLocations()
    {
        Assert.Throws<ArgumentException>(() => Answer("A", "Me and a partner", "B", "-1"));
        Assert.Throws<ArgumentException>(() => Answer("A", "Me and my kids", "B", "18"));
        Assert.Throws<ArgumentException>(() => Answer("A", "Me and my kids", "B", "4", "anything"));
        Assert.Throws<ArgumentException>(() => Answer("A", "Just me", "", "Atlantis"));
        Assert.Throws<ArgumentException>(() => Answer("A", "Just me", "", "-91,0,America/Toronto"));
    }
    [Fact]
    public async Task PersistsEachAnswerBeforeReturningTheFollowingQuestion()
    {
        var store = new FakeHouseholds();
        store.Families["id"] = Answer("Ada");
        var result = await new SaveStepHandler(store, Data).Handle(new("id", "home", ["Just me"]), default);
        Assert.Equal("faith", result.Next);
        Assert.Equal("Just me", store.Families["id"].Answers["home"][0]);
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
        var family = Answer("Ada", "Just me", "", "45.43,-75.71,America/Toronto", "One", "30", "");
        Assert.Equal("Ottawa", Onboarding.View(family, data).PlaceName);
        Assert.Equal(["45.43", "-75.71", "America/Toronto"], family.Answers["location"]);
    }
}
