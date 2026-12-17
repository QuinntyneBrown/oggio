namespace Oggio.Domain;

public sealed record SavedEvent(string ListingId, DateTimeOffset SavedAt)
{
    public const int Limit = 50;
}

public sealed record SitterBooking(DateOnly Date, DateTimeOffset RecordedAt)
{
    public const int Limit = 20;
    public const int RetentionDays = 60;
}

// A group edit keeps today's selected occurrences and travel settings until local midnight.
// No names, coordinates, faith, event descriptions or personalised reasons are copied.
public sealed record SelectedOccurrence(DateTimeOffset Start, string Key, int Minutes);
public sealed record TodaySelection(DateOnly Date, string Zone, string Mode, int Limit, int CheckedCount,
    int OptionCount, SelectedOccurrence[] Events, Dictionary<Guid, int>? PlanBuffers = null)
{
    public bool Active(DateTimeOffset now) =>
        Date == DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(now, TimeZoneInfo.FindSystemTimeZoneById(Zone)).DateTime);
}

public sealed record PersonalisationUndo(Personalisation Before, string? Travel, TodaySelection? Today = null);

public record Household(Dictionary<string, string[]> Answers, Place? Home = null)
{
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public TodaySelection? Today { get; init; }
    public string? ResumeKey { get; init; }
    public bool ReturnToHousehold { get; init; }
    public Commitment[] Plans { get; init; } = [];
    // Explicit inputs only. These never belong to the browser's Journey or the Admin preview.
    public SavedEvent[] Saved { get; init; } = [];
    public SitterBooking[] SitterBookings { get; init; } = [];
    public SitterBooking[] ActiveBookings(DateOnly today) =>
        [.. SitterBookings.Where(item => today.DayNumber - item.Date.DayNumber < SitterBooking.RetentionDays)];
    // One-off plans made from picks. Each counts on its own date only and is dropped on a later save.
    public TodayPlan[] TodayPlans { get; init; } = [];
    // Remember only a removed ID and its local date for repeat deletes on the same day.
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public Dictionary<Guid, DateOnly>? RemovedTodayPlans { get; init; }
    // L2-305 to L2-315: what this household wants suggested. Null until they first change it.
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public Personalisation? Personalisation { get; init; }
    // L2-312: the personalisation and travel answer from before the last "Not interested", for Undo.
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public PersonalisationUndo? Undo { get; init; }
    public Personalisation Personal => Personalisation ?? Personalisation.Default;
    public TodayPlan[] TodayPlansOn(DateOnly date) => [.. TodayPlans.Where(plan => plan.Date == date)];
    public Place ReadyHome() => Home is not null && ResumeKey is null
        ? Home
        : throw new ArgumentException("Finish setup first.");

    public string? Answer(string key) => Answers.GetValueOrDefault(key)?.FirstOrDefault();

    public bool HasMember(string name) => Answers.Any(pair =>
        (pair.Key == "name" || pair.Key.EndsWith("-name", StringComparison.Ordinal)) && pair.Value.Contains(name));

    /// <summary>L2-212: when each weekly plan was added. Kept beside the plans, so no plan response changes.</summary>
    public Dictionary<Guid, DateTimeOffset> PlansAdded { get; init; } = [];

    public Household WithPlans(Commitment[] plans)
    {
        var changed = this with
        {
            Plans = plans,
            PlansAdded = PlansAdded.Where(x => plans.Any(p => p.Id == x.Key)).ToDictionary(),
        };
        if (Today?.PlanBuffers is not { Count: > 0 } buffers) return changed;
        // A plan's saved travel time only belongs to its original location.
        var kept = plans.Where(p => buffers.ContainsKey(p.Id) && Plans.Any(old => old.Id == p.Id && old.Where == p.Where))
            .ToDictionary(p => p.Id, p => buffers[p.Id]);
        return changed with { Today = Today with { PlanBuffers = kept } };
    }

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
