namespace Oggio.Domain;

public record Pick(string Title, string When, string Venue, int Minutes, string Travel, string Price, string Url,
    string Reason, bool VerifiedToday, string Confidence, string? ImagePath = null, string? AfterPlan = null,
    string? Audience = null, string? Provider = null);
