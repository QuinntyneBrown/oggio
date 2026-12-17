namespace Oggio.Domain;

public record OutingDay(DateOnly Date, Pick[] Picks, int CheckedCount, int TravelLimit, string TravelMode,
    string? PlanLabel = null, int OptionCount = 0, int? RecheckAfterSeconds = null, bool AwaitingCalendars = false)
{
    public Film[] Films { get; init; } = [];
    public bool FilmSearch { get; init; }
    public bool PlansFilledDay { get; init; }
    public string Confidence => Picks.FirstOrDefault()?.Confidence ?? "No picks";
}
