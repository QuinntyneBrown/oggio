namespace Oggio.Domain;

public record Pick(string Title, string When, string Venue, int Minutes, string Travel, string Price, string Url,
    string Reason, bool VerifiedToday, string Confidence, string? ImagePath = null, string? AfterPlan = null,
    string? Audience = null, string? Provider = null,
    string? Id = null, Guid? TodayPlanId = null, string? Ages = null, PublicScore? Score = null)
{
    public bool InTodaysPlans => TodayPlanId != null;
}
