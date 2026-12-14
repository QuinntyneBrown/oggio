namespace Oggio.Domain;

public record OutingDay(DateOnly Date, Pick[] Picks, int CheckedCount, int TravelLimit, string TravelMode,
    string? PlanLabel = null, int OptionCount = 0, int? RecheckAfterSeconds = null, bool AwaitingCalendars = false)
{
    public string Confidence => Picks.FirstOrDefault()?.Confidence ?? "No picks";
}
