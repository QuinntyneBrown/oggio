namespace Oggio.Domain;

// Private match details stay in the recommendation path, never in a search result.
public sealed record RankedOuting(Listing Event, int Minutes, double Score, bool VerifiedToday, string Confidence,
    string? MatchName, string? MatchInterest, Guid? TodayPlanId = null);
