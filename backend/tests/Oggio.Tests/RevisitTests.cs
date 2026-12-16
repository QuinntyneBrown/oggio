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
        var current = new Household(new() { ["name"] = ["Ada"], ["partner"] = ["On my own"], ["kids"] = ["No"], ["faith"] = ["Catholic"] });
        var edited = Onboarding.SaveGroup(current, new HouseholdEdit.About("Ava", "solo"), data);
        Assert.Equal("faith", Onboarding.SetupView(edited, data).Next);
        Assert.Equal("Catholic", edited.Answer("faith"));
        Assert.Equal("Just me", edited.Answer("home"));
        Assert.Equal("No", current.Answer("kids"));
        Assert.Equal("Ada", current.Answer("name"));
    }
    [Fact]
    public void FinishingOptionalPlansCompletesSetup()
    {
        var data = new Catalog(["Music"], new());
        var current = new Household(new() { ["name"] = ["Ada"], ["partner"] = ["On my own"], ["kids"] = ["No"], ["faith"] = [], ["location"] = ["43", "-79", "America/Toronto"], ["cars"] = ["None"] }, new(43, -79, "America/Toronto"));
        Assert.Equal("commitments", Onboarding.SetupView(current, data).Next);
        Assert.Null(Onboarding.SetupView(Onboarding.SaveGroup(current, new HouseholdEdit.Commitments(), data), data).Next);
    }
}
