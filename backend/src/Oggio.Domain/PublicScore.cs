namespace Oggio.Domain;

// What a family may see of a score (L2-133). A reason is present only when the Oggio team set the number.
public sealed record PublicScore(int? Number, string? Reason = null);
public sealed record BreakdownFactor(string Label, int Weight, int Rating, string Reason);
public sealed record ScoreBreakdown(int? Number, int Sources, DateTimeOffset? UpdatedAt, string? Reason,
    BreakdownFactor[] Factors)
{
    public string Verdict => EventScore.Verdict(Number);
    public string? ReviewedBy => Reason == null ? null : "Reviewed by Oggio";
}
