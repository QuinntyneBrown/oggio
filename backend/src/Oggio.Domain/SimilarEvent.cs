namespace Oggio.Domain;

/// <summary>One event as an engine compares it, worked out once so that a request only compares values (L2-318).</summary>
public sealed record SimilarEvent(Listing Item, string Id, string Title, string Venue, string[] Activities, string? Place, DateOnly Day)
{
    /// <summary>Its live Oggio score, when it has one.</summary>
    public int? Score { get; init; }

    /// <param name="place">The nearest place of its area, such as Mississauga.</param>
    /// <param name="day">The calendar day it starts, where it is.</param>
    public static SimilarEvent From(Listing item, string? place, DateOnly day)
    {
        var (title, _, venue) = Verification.Key(item);
        var activities = Personalisation.ActivitiesOf(item);
        // A category can name several things: "Games & Sports, Youth". The first is what the reason says.
        if (activities.Length == 0 && item.Category?.Split(',')[0].Trim() is { Length: > 0 } category)
            activities = [category.ToLowerInvariant()];
        return new(item, Verification.EventId(item), title, venue, activities, place, day);
    }

    /// <summary>Whether this is the same event, on this day or another.</summary>
    public bool SameEvent(SimilarEvent other) => Title == other.Title && Venue == other.Venue;
}

/// <summary>An event to suggest, how well it matched, the few words that say why, and the facts it matched on.</summary>
public sealed record Recommendation(SimilarEvent Event, int Score, string Reason, string[] Signals)
{
    /// <summary>
    /// Whether it is like the seed in what it is, not only near it or soon after it: above the vector engine's floor,
    /// or sharing an activity offline. Today's saved-event row shows only these (L2-244 criterion 3).
    /// </summary>
    public bool Alike { get; init; } = true;
}

/// <summary>
/// What a caller allows an engine to suggest, beyond what every engine leaves out (L2-318 criteria 4 and 5).
/// </summary>
/// <param name="ScoreFloor">Under this Oggio score an event is left out. A visitor's is 60, and a household's own rules decide.</param>
/// <param name="Fits">The household's own rules, or the events a carousel may show. Run on the engine's best matches only.</param>
public sealed record RecommendationFilter(int? ScoreFloor = null, Func<IEnumerable<SimilarEvent>, IEnumerable<SimilarEvent>>? Fits = null)
{
    /// <summary>Under this, an event is left out of a visitor's suggestions (L2-127).</summary>
    public const int WorthTheTrip = 60;

    /// <summary>The same for every visitor: the event alone decides (L2-322 criterion 1).</summary>
    public static readonly RecommendationFilter Visitor = new(WorthTheTrip);
}

/// <summary>Chooses events like another one, by its ID. A different engine can replace this one without a change to its callers.</summary>
public interface IRecommendationEngine
{
    /// <summary>The engine and its version.</summary>
    string Model { get; }

    /// <summary>The best events like this one, best first. Empty when the event is unknown or nothing is alike.</summary>
    /// <param name="eventId">The event's full ID (<see cref="Verification.EventId"/>).</param>
    Task<Recommendation[]> Recommend(string eventId, RecommendationFilter filter, int limit, CancellationToken token);
}
