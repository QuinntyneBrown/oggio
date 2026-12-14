using Oggio.Domain;

namespace Oggio.Application.Outings;

public static class SearchTopics
{
    // Local queries may use a wider vocabulary than the household setup form.
    // Apply it once to a snapshot, without a fetch or mutation of the feed.
    public static string[] Choices(Catalog catalog) =>
        catalog.Interests.Concat(catalog.SearchKeywords.Keys).Append("Live sports").Distinct().ToArray();

    public static Listing[] Include(Listing[] events, Catalog catalog)
    {
        if (catalog.SearchKeywords.Count == 0) return events;
        var matcher = new InterestMatcher(catalog.SearchKeywords.Keys, catalog.SearchKeywords);
        var cache = new Dictionary<(string, string?), string[]>();
        return events.Select(item =>
        {
            var key = (item.Title, item.Category);
            if (!cache.TryGetValue(key, out var extra))
                cache[key] = extra = matcher.Match(item with { Tags = [] });
            return extra.Length == 0 ? item : item with { Interests = item.Interests.Union(extra).ToArray() };
        }).ToArray();
    }
}
