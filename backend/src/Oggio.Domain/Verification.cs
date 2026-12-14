using System.Text.RegularExpressions;

namespace Oggio.Domain;

public static partial class Verification
{
    public static readonly TimeSpan MaxAge = TimeSpan.FromHours(48);
    public static bool Fresh(DateTimeOffset checkedAt, DateTimeOffset now) =>
        checkedAt <= now && now - checkedAt < MaxAge;

    private static string Normalize(string text) =>
        string.Join(' ', text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)).ToUpperInvariant();

    public static (string, DateTimeOffset, string) Key(Listing item) =>
        (Normalize(item.Title), item.Start, Normalize(item.Venue));

    public static bool Due(FeedSnapshot? prior, DateTimeOffset now)
    {
        if (prior == null || prior.CheckedAt > now) return true;
        var urgent = !Fresh(prior.AsOf(), now) || prior.Details is { Failed: > 0 } or { Deferred: > 0 } ||
            prior.Listings.Length == 0 || prior.Listings.Any(x => x.Start < now.AddHours(48) && x.End > now);
        return now - prior.CheckedAt >= TimeSpan.FromHours(urgent ? 2 : 24);
    }

    [GeneratedRegex(@"[^\p{L}\p{N}]+")]
    private static partial Regex Separators();
    private static string Words(string text) => " " + Separators().Replace(text.Normalize(), " ").Trim().ToUpperInvariant() + " ";

    public static Listing[] Check(FeedSnapshot? prior, IEnumerable<Listing> listings, DateTimeOffset now, Catalog catalog,
        bool scheduledRecheck = true, bool revalidated = false)
    {
        var old = new Dictionary<((string, DateTimeOffset, string), DateTimeOffset), DateTimeOffset?>();
        if (prior != null && prior.CheckedAt <= now)
            foreach (var item in prior.Listings)
                old[(Key(item), item.End)] = scheduledRecheck ? now : item.VerifiedAt;
        var terms = catalog.Interests.Select(i => (Interest: i, Words: (catalog.Keywords?.GetValueOrDefault(i) ?? [])
            .Append(i).Select(Words).Where(w => w.Length > 2).Distinct().ToArray())).ToArray();
        return listings.Where(x => x.End > now).DistinctBy(Key).Select(item =>
        {
            // Keep fields separate. The last word of a title and the first word
            // of an unrelated category must not create a multi-word match.
            var title = Words(item.Title);
            var category = Words(item.Category ?? "");
            var tags = item.Tags.Take(24).Where(tag => tag.Length is > 0 and <= 80).Select(Words).ToArray();
            return item with
            {
                VerifiedAt = old.GetValueOrDefault((Key(item), item.End)),
                Tags = [],
                Interests = revalidated ? item.Interests : terms.Where(t => t.Words.Any(w =>
                    title.Contains(w, StringComparison.Ordinal) || category.Contains(w, StringComparison.Ordinal) ||
                    tags.Any(tag => tag.Contains(w, StringComparison.Ordinal))))
                    .Select(t => t.Interest).ToArray()
            };
        }).ToArray();
    }

    public static Listing[] Merge(IEnumerable<FeedSnapshot> feeds, DateTimeOffset now) =>
        feeds.Where(s => Fresh(s.CheckedAt, now) && Fresh(s.AsOf(), now))
        .SelectMany(s =>
        {
            var host = new Uri(s.Source).Host;
            return s.Listings.Where(x => s.Details == null ||
                s.Details.Attempts.TryGetValue(new Uri(x.Url).AbsolutePath, out var at) && Fresh(at, now))
                .Select(x => (Host: host, Item: x));
        })
        .GroupBy(x => Key(x.Item)).Select(group =>
        {
            var best = group.OrderByDescending(x => x.Item.VerifiedAt).ThenBy(x => x.Item.Url, StringComparer.Ordinal).First().Item;
            return best with { Sources = group.Where(x => x.Item.End == best.End).Select(x => x.Host).Distinct().Count() };
        }).ToArray();
}
