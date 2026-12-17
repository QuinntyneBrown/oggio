namespace Oggio.Domain;

public static class Verification
{
    public static readonly TimeSpan MaxAge = TimeSpan.FromHours(48);
    /// <summary>The source an operator answers for when no publisher is approved (L2-261). It is not an address.</summary>
    public const string AdminSource = "admin_user";

    public static bool Fresh(DateTimeOffset checkedAt, DateTimeOffset now) =>
        checkedAt <= now && now - checkedAt < MaxAge;

    private static string Normalize(string text) =>
        string.Join(' ', text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)).ToUpperInvariant();

    public static (string, DateTimeOffset, string) Key(Listing item) =>
        (Normalize(item.Title), item.Start, Normalize(item.Venue));

    // The public occurrence ID is shared by discovery, editorial decisions and event scores.
    public static string EventId(Listing item)
    {
        var (title, start, venue) = Key(item);
        var identity = FormattableString.Invariant($"{title}\n{start.UtcTicks}\n{venue}");
        return Convert.ToHexStringLower(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(identity)));
    }

    public static bool Due(FeedSnapshot? prior, DateTimeOffset now)
    {
        if (prior == null || prior.CheckedAt > now) return true;
        var urgent = !Fresh(prior.AsOf(), now) || prior.Details is { Failed: > 0 } or { Deferred: > 0 } or { MissingAudiences: > 0 } ||
            prior.Listings.Length == 0 || prior.Listings.Any(x => x.Start < now.AddHours(48) && x.End > now ||
                x.RegisterBy > now && x.RegisterBy < now.AddHours(48));
        return now - prior.CheckedAt >= TimeSpan.FromHours(urgent ? 2 : 24);
    }

    public static Listing[] Check(FeedSnapshot? prior, IEnumerable<Listing> listings, DateTimeOffset now, Catalog catalog,
        bool scheduledRecheck = true, bool revalidated = false)
    {
        var old = new Dictionary<((string, DateTimeOffset, string), DateTimeOffset), DateTimeOffset?>();
        if (prior != null && prior.CheckedAt <= now)
            foreach (var item in prior.Listings.Where(x => x.StartConflict == null && !x.HoursUncertain))
                old[(Key(item), item.End)] = scheduledRecheck ? now : item.VerifiedAt;
        var matcher = revalidated ? null : new InterestMatcher(catalog.Interests, catalog.Keywords);
        var seen = prior?.Listings.DistinctBy(Key).ToDictionary(Key, x => x.FirstSeen);
        return listings.Where(x => x.End > now).DistinctBy(Key).Select(item => item with
        {
            FirstSeen = seen == null ? null : seen.TryGetValue(Key(item), out var first) ? first : now,
            VerifiedAt = item.StartConflict == null && !item.HoursUncertain && !item.NeedsAvailabilityCheck(now)
                ? old.GetValueOrDefault((Key(item), item.End)) : null,
            Tags = [],
            Interests = matcher?.Match(item) ?? item.Interests
        }).ToArray();
    }

    public static Listing[] Merge(IEnumerable<FeedSnapshot> feeds, DateTimeOffset now) =>
        feeds.Where(s => Fresh(s.CheckedAt, now) && Fresh(s.AsOf(), now))
        .SelectMany(s =>
        {
            var host = s.Source == AdminSource ? AdminSource : new Uri(s.Source).Host;
            // An imported listing carries its own page evidence and audience limit.
            return s.Listings.Where(x => !x.HoursUncertain && (s.Details == null || s.Details.Fresh(new Uri(x.Url), now)) &&
                    (x.DetailCheckedAt is not { } page || Fresh(page, now)) && !(x.AudienceUntil <= now))
                .Select(x => (Host: host, Item: x.VerifiedAt != null && x.NeedsAvailabilityCheck(now)
                    ? x with { VerifiedAt = null } : x));
        })
        .GroupBy(x => Key(x.Item)).Select(group =>
        {
            var best = group.OrderByDescending(x => x.Item.VerifiedAt).ThenBy(x => x.Item.Url, StringComparer.Ordinal).First().Item;
            // The source with the latest verification may omit registration
            // terms. Keep the earliest cutoff for the same appointment.
            var same = group.Where(x => x.Item.End == best.End);
            return best with
            {
                Sources = same.Select(x => x.Host).Distinct().Count(),
                // A second publisher listing an event must not make it look new again.
                FirstSeen = group.All(x => x.Item.FirstSeen != null) ? group.Min(x => x.Item.FirstSeen) : null,
                RegisterBy = same.Min(x => x.Item.RegisterBy)
            };
        }).Where(x => !x.RegistrationClosed(now)).ToArray();
}
