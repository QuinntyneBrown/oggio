namespace Oggio.Domain;

public record OutingDay(DateOnly Date, Pick[] Picks, int CheckedCount, string? PlanLabel = null)
{
    public string Confidence => Picks.FirstOrDefault()?.Confidence ?? "No picks";
}
