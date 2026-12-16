namespace Oggio.Domain;

// Public event quality is independent of a household's RankedOuting.Score.
public static class EventScore
{
    public const int MinimumSources = 5;
    public static IReadOnlyList<(string Label, int Weight)> Factors { get; } = Array.AsReadOnly(new[]
    {
        ("What families say", 35), ("Made for children", 25), ("Value", 15),
        ("Runs as listed", 15), ("Easy to get to", 10)
    });

    public static string Verdict(int? number) => number switch
    {
        null => "Not enough to score",
        >= 85 => "Family favourite",
        >= 60 => "Worth the trip",
        _ => "Not for most"
    };

    public static int? Compute(int sources, ReadOnlySpan<int> ratings)
    {
        if (ratings.Length != Factors.Count || ratings.ContainsAnyExceptInRange(0, 100))
            throw new ArgumentException("Expected five ratings from 0 to 100.", nameof(ratings));
        if (sources < MinimumSources) return null;
        var total = 0;
        for (var i = 0; i < ratings.Length; i++) total += ratings[i] * Factors[i].Weight;
        return (total + 50) / 100;
    }
}
