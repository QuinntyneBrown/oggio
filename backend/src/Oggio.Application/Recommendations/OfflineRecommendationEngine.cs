using Oggio.Domain;

namespace Oggio.Application.Recommendations;

/// <summary>
/// The fixed points of L2-318 and the reasons of L2-319, for local runs without Azure. A fact nobody knows scores
/// nothing, for or against. Production never registers it.
/// </summary>
public sealed class OfflineRecommendationEngine(RecommendationCandidates candidates) : IRecommendationEngine
{
    public const string Name = "similar-events-v1";
    public const int MostAtOneVenue = 4, Popular = 88;

    private static readonly Dictionary<string, string[]> Related = new()
    {
        ["nature"] = ["animals", "swimming"], ["animals"] = ["nature"], ["museums"] = ["arts", "books"],
        ["arts"] = ["museums", "books"], ["books"] = ["theatre", "arts"], ["theatre"] = ["music", "books", "films"],
        ["music"] = ["theatre", "festivals"], ["films"] = ["theatre"], ["swimming"] = ["sport", "nature"],
        ["sport"] = ["swimming"], ["festivals"] = ["music"]
    };

    [Flags]
    private enum Signal { None, Activity = 1, Ages = 2, Venue = 4, Nearby = 8, Organiser = 16, Soon = 32, Price = 64, Popular = 128 }

    private static readonly Signal[] All = [.. Enum.GetValues<Signal>().Where(signal => signal != Signal.None)];

    public string Model => Name;

    public async Task<Recommendation[]> Recommend(string eventId, RecommendationFilter filter, int limit, CancellationToken token)
    {
        if (await candidates.Seed(eventId, token) is not { } seed) return [];
        var eligible = await candidates.Eligible(seed, filter, token);
        return Rank(seed, filter.Fits?.Invoke(eligible) ?? eligible, limit);
    }

    /// <summary>The best of the candidates, best first. A pure function of its arguments.</summary>
    public static Recommendation[] Rank(SimilarEvent seed, IEnumerable<SimilarEvent> candidates, int limit)
    {
        var taken = new HashSet<(string, string)>();
        var venues = new Dictionary<string, int>();
        var chosen = new List<Recommendation>(limit);
        foreach (var (candidate, score, signals) in candidates.Select(candidate => Compare(seed, candidate))
            .OrderByDescending(match => match.Score).ThenBy(match => match.Event.Item.Start)
            .ThenBy(match => match.Event.Title, StringComparer.Ordinal).ThenBy(match => match.Event.Venue, StringComparer.Ordinal))
        {
            if (chosen.Count == limit) break;
            var here = venues.GetValueOrDefault(candidate.Venue);
            if (here == MostAtOneVenue || !taken.Add((candidate.Title, candidate.Venue))) continue;
            venues[candidate.Venue] = here + 1;
            chosen.Add(new(candidate, score, Reason(seed, candidate, signals),
                [.. All.Where(signal => signals.HasFlag(signal)).Select(signal => signal.ToString().ToLowerInvariant())])
            {
                Alike = signals.HasFlag(Signal.Activity)
            });
        }
        return [.. chosen];
    }

    private static (SimilarEvent Event, int Score, Signal Signals) Compare(SimilarEvent seed, SimilarEvent other)
    {
        var (points, signals) = (0m, Signal.None);
        void Found(Signal signal, int worth)
        {
            points += worth;
            signals |= signal;
        }

        if (seed.Activities.Any(other.Activities.Contains)) Found(Signal.Activity, 34);
        else if (seed.Activities.Any(kind => Related.GetValueOrDefault(kind)?.Any(other.Activities.Contains) == true)) points += 14;

        if (AgesStated(seed.Item) && AgesStated(other.Item))
        {
            var shared = Math.Min(seed.Item.MaxAge, other.Item.MaxAge) - Math.Max(seed.Item.MinAge, other.Item.MinAge);
            if (shared >= 2) Found(Signal.Ages, 14);
            else if (shared < 0) points -= 20;
        }

        if (seed.Venue == other.Venue) Found(Signal.Venue, 10);
        else if (seed.Place != null && seed.Place == other.Place) Found(Signal.Nearby, 10);

        if (!string.IsNullOrWhiteSpace(seed.Item.Provider) &&
            string.Equals(seed.Item.Provider, other.Item.Provider, StringComparison.OrdinalIgnoreCase)) Found(Signal.Organiser, 6);

        var days = Math.Abs(seed.Day.DayNumber - other.Day.DayNumber);
        if (days <= 2) Found(Signal.Soon, 10);
        else if (days <= 7) points += 8 - days;

        if (seed.Item.Price is { } price && other.Item.Price is { } asked && Math.Abs(price - asked) <= 2) Found(Signal.Price, 6);

        if (other.Score is { } rating)
        {
            if (rating >= Popular) Found(Signal.Popular, 8);
            points += rating / 10m;
        }
        return (other, (int)Math.Round(points, MidpointRounding.AwayFromZero), signals);
    }

    private static string Reason(SimilarEvent seed, SimilarEvent other, Signal signals)
    {
        if (signals.HasFlag(Signal.Venue)) return "Also at " + other.Item.Venue;
        if (signals.HasFlag(Signal.Activity))
        {
            var kind = seed.Activities.First(other.Activities.Contains);
            var more = "More " + (Personalisation.Activities.Contains(kind) ? Personalisation.Label(kind).ToLowerInvariant() : kind);
            return signals.HasFlag(Signal.Nearby) ? $"{more} in {other.Place}" : more;
        }
        if (signals.HasFlag(Signal.Organiser)) return "Also by " + other.Item.Provider;
        if (signals.HasFlag(Signal.Nearby)) return "Nearby in " + other.Place;
        if (signals.HasFlag(Signal.Soon) && SameWeekend(seed.Day, other.Day)) return "Same weekend";
        return signals.HasFlag(Signal.Popular) ? "Families love it" : "You might like it";
    }

    private static bool AgesStated(Listing item) => item.MinAge > 0 || item.MaxAge < 99;

    private static bool SameWeekend(DateOnly one, DateOnly other) => Saturday(one) is { } weekend && weekend == Saturday(other);

    private static DateOnly? Saturday(DateOnly day) => day.DayOfWeek switch
    {
        DayOfWeek.Saturday => day,
        DayOfWeek.Sunday => day.AddDays(-1),
        _ => null
    };
}
