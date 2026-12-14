using Oggio.Domain;

namespace Oggio.Application.Outings;

public static class LiveLineup
{
    // A separate, transient adult search. Keep the normal travel, schedule and
    // freshness rules. Order by local day and time without rewarding lower prices.
    public static RankedOuting[] Find(Place origin, Listing[] listings, ITravel travel, DateTimeOffset now, Catalog catalog)
    {
        var adult = new Household(new() { ["travel"] = ["120"] }, origin);
        var candidates = Schedule.Options(adult, listings, travel, now, 14, catalog)
            .OrderByDescending(day => day.Date.DayOfWeek == DayOfWeek.Saturday)
            .SelectMany(day => day.Eligible
                .Where(x => x.Event.MinAge <= 25 && x.Event.MaxAge >= 45 &&
                    (x.Event.Category is "Live sports" or "Sports tour" || x.Event.Interests.Contains("Live music")))
                .OrderBy(x => x.Event.Start)
                .ThenBy(x => x.Event.Title, StringComparer.Ordinal))
            .ToArray();

        // A nightlife editor can append a tour subtitle or use a colon where
        // the ticket feed uses a pipe. Only combine the same venue and instant.
        var headliners = candidates.Where(x => x.Event.Category == "Live music headliner")
            .ToLookup(x => (x.Event.Venue, x.Event.Start));
        return candidates.Where(x => x.Event.Category == "Live music headliner" ||
            !headliners[(x.Event.Venue, x.Event.Start)].Any(h =>
                h.Event.Title.Replace(": ", " | ").Equals(x.Event.Title.Replace(": ", " | "), StringComparison.OrdinalIgnoreCase) ||
                h.Event.Title.StartsWith(x.Event.Title + ": ", StringComparison.OrdinalIgnoreCase)))
            .OrderByDescending(x => Highlight(x.Event)).ToArray();
    }

    public static bool Highlight(Listing item) =>
        item.Category is "Live sports" or "Sports tour" or "Live music headliner" or "Live music tour" or "Arena concert" ||
        item.Title.Split(' ').Contains("tour", StringComparer.OrdinalIgnoreCase);
}
