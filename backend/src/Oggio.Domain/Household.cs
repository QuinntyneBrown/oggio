namespace Oggio.Domain;

// A group edit keeps today's selected occurrences and travel settings until local midnight.
// No names, coordinates, faith, event descriptions or personalised reasons are copied.
public sealed record SelectedOccurrence(DateTimeOffset Start, string Key, int Minutes);
public sealed record TodaySelection(DateOnly Date, string Zone, string Mode, int Limit, int CheckedCount,
    int OptionCount, SelectedOccurrence[] Events)
{
    public bool Active(DateTimeOffset now) =>
        Date == DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(now, TimeZoneInfo.FindSystemTimeZoneById(Zone)).DateTime);
}

public record Household(Dictionary<string, string[]> Answers, Place? Home = null)
{
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public TodaySelection? Today { get; init; }
    public string? ResumeKey { get; init; }
    public bool ReturnToHousehold { get; init; }
    public Commitment[] Plans { get; init; } = [];
    public Place ReadyHome() => Home is not null && ResumeKey is null
        ? Home
        : throw new ArgumentException("Finish setup first.");

    public string? Answer(string key) => Answers.GetValueOrDefault(key)?.FirstOrDefault();

    public bool HasMember(string name) => Answers.Any(pair =>
        (pair.Key == "name" || pair.Key.EndsWith("-name", StringComparison.Ordinal)) && pair.Value.Contains(name));

    public int TravelLimit()
    {
        if (int.TryParse(Answer("travel"), out var minutes)) return minutes;

        // Existing households used a fixed walk or a named driving band.
        if (Answer("cars") == "None") return 20;
        return Answer("drive") switch
        {
            "15 minutes" => 15,
            "30 minutes" => 30,
            "60 minutes" => 60,
            "90+ minutes" => 120,
            _ => 0
        };
    }
}
