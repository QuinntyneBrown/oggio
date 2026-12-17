namespace Oggio.Domain;

public record OutingDay(DateOnly Date, Pick[] Picks, int CheckedCount, int TravelLimit, string TravelMode,
    string? PlanLabel = null, int OptionCount = 0, int? RecheckAfterSeconds = null, bool AwaitingCalendars = false)
{
    public Film[] Films { get; init; } = [];
    public bool FilmSearch { get; init; }
    public bool PlansFilledDay { get; init; }
    /// <summary>Personalisation left out every outing that would otherwise have been picked (L2-309).</summary>
    public bool PersonalisationFilteredDay { get; init; }
    public string Confidence => Picks.FirstOrDefault()?.Confidence ?? "No picks";
}
