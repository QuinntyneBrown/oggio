using Oggio.Domain;

namespace Oggio.Application.Outings;

public static class SearchTopics
{
    // Local queries may use a wider vocabulary than the household setup form.
    // Apply it once to a snapshot, without a fetch or mutation of the feed.
    public static string[] Choices(Catalog catalog) =>
        catalog.Interests.Concat(catalog.SearchKeywords.Keys).Concat(catalog.SearchContexts.Keys)
            .Append("Live sports").Distinct().ToArray();

    public static Listing[] Include(Listing[] events, Catalog catalog)
    {
        var contexts = catalog.SearchContexts;
        if (catalog.SearchKeywords.Count == 0 && contexts.Count == 0) return events;
        var matcher = new InterestMatcher(catalog.SearchKeywords.Keys, catalog.SearchKeywords);
        var titles = new InterestMatcher(contexts.Keys, contexts.ToDictionary(p => p.Key, p => p.Value.Titles), false);
        var categories = new InterestMatcher(contexts.Keys, contexts.ToDictionary(p => p.Key, p => p.Value.Categories), false);
        var cache = new Dictionary<(string, string?), string[]>();
        return events.Select(item =>
        {
            var key = (item.Title, item.Category);
            if (!cache.TryGetValue(key, out var extra))
            {
                extra = matcher.Match(item with { Tags = [] });
                // An ambiguous word is useful only when a different field
                // independently supports the same topic. Never join fields
                // from separate listings or reuse a previous family's match.
                if (contexts.Count > 0 && item.Category is { Length: > 0 } category &&
                    titles.InFields([item.Title]) is { Length: > 0 } signals)
                    extra = extra.Union(signals.Intersect(categories.InFields([category]))).ToArray();
                cache[key] = extra;
            }
            // Singing along with a film need not involve live performers.
            // Retain explicit music evidence from the original calendar.
            if (extra.Contains("Live music") && (extra.Contains("Movies") || item.Interests.Contains("Movies")))
                extra = extra.Where(topic => topic != "Live music").ToArray();
            return extra.Length == 0 ? item : item with { Interests = item.Interests.Union(extra).ToArray() };
        }).ToArray();
    }
}
