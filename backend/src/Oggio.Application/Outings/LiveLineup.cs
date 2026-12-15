using Oggio.Domain;

namespace Oggio.Application.Outings;

public static class LiveLineup
{
    // This transient search never reads a saved household or contacts a publisher.
    public static RankedOuting[] Find(Place origin, Listing[] listings, ITravel travel, DateTimeOffset now, Catalog catalog,
        LineupProfile? preferences = null)
    {
        var profile = preferences ?? catalog.Lineup ?? throw new ArgumentException("Missing lineup preset.");
        var answers = new Dictionary<string, string[]>
        {
            ["travel"] = [profile.Minutes.ToString(System.Globalization.CultureInfo.InvariantCulture)],
            ["cars"] = [profile.Walk ? "None" : "One"],
            ["visitor-interests"] = profile.Interests
        };
        var children = profile.Ages.Where(age => age < 18).ToArray();
        for (var i = 0; i < children.Length; i++)
            answers[$"child{i + 1}-age"] = [children[i].ToString(System.Globalization.CultureInfo.InvariantCulture)];
        var group = new Household(answers, origin);
        bool Matches(Listing item) =>
            (item.ChildRequired ? children.Length > 0 : item.FitsAges(profile.Ages)) &&
            (profile.Interests.Length == 0 || profile.Interests.Any(interest => item.Interests.Contains(interest) ||
                interest == "Live sports" && IsSport(item.Category)));
        if (preferences != null && profile.Interests.Any(i =>
            catalog.SearchKeywords.ContainsKey(i) || catalog.SearchContexts.ContainsKey(i)))
            listings = SearchTopics.Include(listings, catalog);
        var candidates = Schedule.Options(group, listings, travel, now, profile.Days, catalog)
            .OrderByDescending(day => profile.PreferredDays.Contains(day.Date.DayOfWeek.ToString()))
            .SelectMany(day => day.Eligible.Where(x => Matches(x.Event))
                .OrderByDescending(x => preferences == null ? 0 : x.Score)
                .ThenBy(x => x.Event.Start).ThenBy(x => x.Event.Title, StringComparer.Ordinal))
            .ToArray();

        // A nightlife editor can append a tour subtitle or use a colon where
        // the ticket feed uses a pipe. Only combine the same venue and instant.
        var headliners = candidates.Where(x => x.Event.Category == "Live music headliner")
            .ToLookup(x => (x.Event.Venue, x.Event.Start));
        return candidates.Where(x => x.Event.Category == "Live music headliner" ||
            !headliners[(x.Event.Venue, x.Event.Start)].Any(h =>
                h.Event.Title.Replace(": ", " | ").Equals(x.Event.Title.Replace(": ", " | "), StringComparison.OrdinalIgnoreCase) ||
                h.Event.Title.StartsWith(x.Event.Title + ": ", StringComparison.OrdinalIgnoreCase)))
            .OrderByDescending(x => preferences == null && Highlight(x.Event)).ToArray();
    }

    private static bool IsSport(string? category) => category is "Live sports" or "Sports tour" ||
        category?.StartsWith("Live sports · ", StringComparison.Ordinal) == true;

    public static bool Highlight(Listing item) =>
        IsSport(item.Category) || item.Category is "Live music headliner" or "Live music tour" or "Arena concert" ||
        item.Title.Split(' ').Contains("tour", StringComparer.OrdinalIgnoreCase);
}
