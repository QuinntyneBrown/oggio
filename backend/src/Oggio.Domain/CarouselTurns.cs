namespace Oggio.Domain;

/// <summary>
/// The order of a carousel that holds events, films and restaurants (L2-414 criterion 4): one of each in turn, an
/// event, then a film, then a restaurant, and a kind that has run out is passed over. Each kind keeps its own order,
/// so the first items of the combined order are the first few of each list.
/// </summary>
public static class CarouselTurns
{
    /// <summary>How many of each kind are among the first <paramref name="limit"/> of the combined order.</summary>
    public static (int Events, int Films, int Restaurants) Share(int events, int films, int restaurants, int limit)
    {
        int[] have = [events, films, restaurants], kept = [0, 0, 0];
        for (var left = Math.Max(0, limit); left > 0 && have.Zip(kept).Any(x => x.Second < x.First);)
            for (var kind = 0; kind < 3 && left > 0; kind++)
                if (kept[kind] < have[kind])
                {
                    kept[kind]++;
                    left--;
                }
        return (kept[0], kept[1], kept[2]);
    }

    /// <summary>The kinds in the combined order: 0 for an event, 1 for a film and 2 for a restaurant.</summary>
    public static IEnumerable<int> Order(int events, int films, int restaurants)
    {
        int[] have = [events, films, restaurants];
        for (var round = 0; have.Any(count => round < count); round++)
            for (var kind = 0; kind < 3; kind++)
                if (round < have[kind]) yield return kind;
    }
}
