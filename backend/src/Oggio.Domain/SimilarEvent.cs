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
public sealed record Recommendation(SimilarEvent Event, int Score, string Reason, string[] Signals);

/// <summary>Chooses events like another one. A different engine can replace this one without a change to its callers.</summary>
public interface IRecommendationEngine
{
    /// <summary>The engine and its version.</summary>
    string Model { get; }
    /// <summary>The best of the candidates, best first.</summary>
    Recommendation[] Recommend(SimilarEvent seed, IEnumerable<SimilarEvent> candidates, int limit);
}
