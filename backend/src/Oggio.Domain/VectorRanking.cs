namespace Oggio.Domain;

/// <summary>
/// Orders events by how alike they are to the seed and says why (L2-318 criteria 7 to 9, L2-319 criterion 1).
/// A pure function of its arguments.
/// </summary>
public static class VectorRanking
{
    /// <summary>Under this cosine similarity a match is left out rather than shown as a weak pick.</summary>
    public const double Floor = 0.35;
    public const int MostAtOneVenue = 4;

    public static Recommendation[] Rank(SimilarEvent seed, IEnumerable<(SimilarEvent Event, double Similarity)> matches, int limit)
    {
        var taken = new HashSet<(string, string)>();
        var venues = new Dictionary<string, int>();
        var chosen = new List<Recommendation>(Math.Max(limit, 0));
        foreach (var (other, similarity) in matches.Where(match => match.Similarity >= Floor)
            .OrderByDescending(match => match.Similarity).ThenBy(match => match.Event.Item.Start)
            .ThenByDescending(match => match.Event.Score ?? -1).ThenBy(match => match.Event.Id, StringComparer.Ordinal))
        {
            if (chosen.Count >= limit) break;
            var here = venues.GetValueOrDefault(other.Venue);
            if (here == MostAtOneVenue || !taken.Add((other.Title, other.Venue))) continue;
            venues[other.Venue] = here + 1;
            var (reason, signals) = Explain(seed, other);
            chosen.Add(new(other, (int)Math.Round(similarity * 100, MidpointRounding.AwayFromZero), reason, signals));
        }
        return [.. chosen];
    }

    private static (string Reason, string[] Signals) Explain(SimilarEvent seed, SimilarEvent other)
    {
        var venue = seed.Venue == other.Venue;
        var weekend = Saturday(seed.Day) is { } saturday && saturday == Saturday(other.Day);
        var nearby = !venue && seed.Place != null && seed.Place == other.Place;
        string[] signals = ["similar", .. venue ? ["venue"] : Array.Empty<string>(), .. weekend ? ["weekend"] : Array.Empty<string>(),
            .. nearby ? ["nearby"] : Array.Empty<string>()];
        var reason = venue ? "Also at " + other.Item.Venue
            : weekend ? "Same weekend"
            : nearby ? "Nearby in " + other.Place
            : "Similar to " + seed.Item.Title;
        return (reason, signals);
    }

    private static DateOnly? Saturday(DateOnly day) => day.DayOfWeek switch
    {
        DayOfWeek.Saturday => day,
        DayOfWeek.Sunday => day.AddDays(-1),
        _ => null
    };
}
