namespace Oggio.Domain;

public static class Verification
{
    private static string Normalize(string text) =>
        string.Join(' ', text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)).ToUpperInvariant();

    public static (string, DateTimeOffset, string) Key(Listing item) =>
        (Normalize(item.Title), item.Start, Normalize(item.Venue));

    public static bool Due(FeedSnapshot? prior, DateTimeOffset now)
    {
        if (prior == null) return true;
        var urgent = prior.Listings.Length == 0 || prior.Listings.Any(x => x.Start < now.AddHours(48) && x.End > now);
        return now - prior.CheckedAt >= TimeSpan.FromHours(urgent ? 2 : 24);
    }

    public static Listing[] Check(FeedSnapshot? prior, IEnumerable<Listing> listings, DateTimeOffset now, Catalog catalog)
    {
        var old = prior?.Listings.Select(x => (Key(x), x.End)).ToHashSet() ?? [];
        return listings.Where(x => x.End > now).DistinctBy(Key).Select(item => item with
        {
            VerifiedAt = old.Contains((Key(item), item.End)) ? now : null,
            Interests = catalog.Interests.Where(i => item.Title.Contains(i, StringComparison.OrdinalIgnoreCase) ||
            (catalog.Keywords?.GetValueOrDefault(i) ?? []).Any(k => item.Title.Contains(k, StringComparison.OrdinalIgnoreCase))).ToArray()
        }).ToArray();
    }

    public static Listing[] Merge(IEnumerable<FeedSnapshot> feeds, DateTimeOffset now) =>
    feeds.Where(s => now - s.CheckedAt <= TimeSpan.FromHours(48))
    .SelectMany(s => s.Listings.Select(x => (Host: new Uri(s.Source).Host, Item: x)))
    .GroupBy(x => Key(x.Item)).Select(group =>
    {
        var best = group.OrderByDescending(x => x.Item.VerifiedAt).First().Item;
        return best with { Sources = group.Where(x => x.Item.End == best.End).Select(x => x.Host).Distinct().Count() };
    }).ToArray();
}
