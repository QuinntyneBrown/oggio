namespace Oggio.Domain;

public record OutingDay(DateOnly Date, Pick[] Picks)
{
    public string Confidence => Picks.FirstOrDefault()?.Confidence ?? "No picks";
}
