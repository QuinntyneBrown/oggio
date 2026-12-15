// Acceptance Test
// Traces to: L2-007, L2-030
// Description: Verify resubmitting after Back steps resumes the next answered question and that optional plans complete setup.
using Oggio.Domain;
namespace Oggio.Tests;

public class RevisitTests
{
    [Fact]
    public void ResubmittingAfterTwoBackStepsResumesTheFollowingAnsweredQuestion()
    {
        var data = new Catalog(["Music"], new());
        var current = new Household(new() { ["name"] = ["Ada"], ["partner"] = ["On my own"], ["kids"] = ["No"] });
        var edited = Onboarding.Save(current, "name", ["Ava"], data);
        Assert.Equal("home", Onboarding.View(edited, data).Next);
        Assert.Equal("Just me", edited.Answer("home"));
        Assert.Equal("No", current.Answer("kids"));
        Assert.Equal("Ada", current.Answer("name"));
    }
    [Fact]
    public void FinishingOptionalPlansCompletesSetup()
    {
        var data = new Catalog(["Music"], new());
        var current = new Household(new() { ["name"] = ["Ada"], ["partner"] = ["On my own"], ["kids"] = ["No"], ["faith"] = [], ["location"] = ["43", "-79", "America/Toronto"], ["cars"] = ["None"] }, new(43, -79, "America/Toronto"));
        Assert.Equal("commitments", Onboarding.View(current, data).Next);
        Assert.Null(Onboarding.View(Onboarding.Save(current, "commitments", [], data), data).Next);
    }
}
