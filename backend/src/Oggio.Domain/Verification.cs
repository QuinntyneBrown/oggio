namespace Oggio.Domain;

public static class Verification
{
    /// <summary>
    /// How long a check counts as recent. It paces the job and names a source stale. It never hides an event (L2-370).
    /// </summary>
    public static readonly TimeSpan MaxAge = TimeSpan.FromHours(48);
    /// <summary>The source an operator answers for when no publisher is approved (L2-261). Nothing fetches it.</summary>
    public const string AdminSource = "https://www.oggio.ca/";
    /// <summary>How much of an event's ID a large download carries. It is enough to find the event again.</summary>
    public const int ShortId = 16;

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

    /// <summary>
    /// One copy of every event, whenever its source or its page was checked (L2-370). The job's clock can run
    /// ahead of this one, so a check counts once its time arrives.
    /// </summary>
    public static Listing[] Merge(IEnumerable<FeedSnapshot> feeds, DateTimeOffset now) =>
        feeds.Where(s => s.CheckedAt <= now)
        .SelectMany(s =>
        {
            var host = new Uri(s.Source).Host;
            // An imported listing carries its own page evidence and audience limit.
            return s.Listings.Where(x => !x.HoursUncertain && (s.Details == null || s.Details.Evidence(new Uri(x.Url), now)) &&
                    !(x.DetailCheckedAt > now) && !(x.AudienceUntil <= now))
                .Select(x => (Host: host, Item: x.VerifiedAt != null && x.NeedsAvailabilityCheck(now)
                    ? x with { VerifiedAt = null } : x));
        })
        .GroupBy(x => Key(x.Item)).Select(group => Combine(
            group.OrderByDescending(x => x.Item.VerifiedAt).ThenBy(x => x.Item.Url, StringComparer.Ordinal).First().Item, group))
        .Where(x => !x.RegistrationClosed(now)).ToArray();

    /// <summary>
    /// One copy of every event that has not ended, with when it was last checked (L2-282). The page that shows
    /// these says when that was. A pick uses <see cref="Merge"/>, which also asks for firm hours, page evidence,
    /// an open audience and open registration.
    /// </summary>
    public static KnownEvent[] Upcoming(IEnumerable<FeedSnapshot> feeds, DateTimeOffset now) =>
        feeds.SelectMany(s =>
        {
            var (host, at) = (new Uri(s.Source).Host, s.AsOf());
            return s.Listings.Where(x => x.End > now).Select(x => (Host: host, Item: x, At: at));
        })
        .GroupBy(x => Key(x.Item)).Select(group =>
        {
            var latest = group.OrderByDescending(x => x.At).ThenByDescending(x => x.Item.VerifiedAt)
                .ThenBy(x => x.Item.Url, StringComparer.Ordinal).First();
            return new KnownEvent(Combine(latest.Item, group.Select(x => (x.Host, x.Item))), latest.At);
        }).ToArray();

    /// <summary>How long a finished event keeps its page (L2-298).</summary>
    public static readonly TimeSpan KeptFor = TimeSpan.FromDays(30);

    /// <summary>Stored events that ended within <see cref="KeptFor"/> of now. Their pages say they have finished.</summary>
    public static KnownEvent[] Ended(IEnumerable<FeedSnapshot> feeds, DateTimeOffset now) =>
        feeds.SelectMany(s => s.Listings.Where(x => x.End <= now && x.End > now - KeptFor).Select(x => new KnownEvent(x, s.AsOf())))
            .GroupBy(x => Key(x.Item)).Select(group => group.OrderByDescending(x => x.CheckedAt).First()).ToArray();

    private static Listing Combine(Listing best, IEnumerable<(string Host, Listing Item)> copies)
    {
        // The chosen copy may omit registration terms. Keep the earliest cutoff for the same appointment.
        var same = copies.Where(x => x.Item.End == best.End);
        return best with
        {
            Sources = same.Select(x => x.Host).Distinct().Count(),
            // A second publisher listing an event must not make it look new again.
            FirstSeen = copies.All(x => x.Item.FirstSeen != null) ? copies.Min(x => x.Item.FirstSeen) : null,
            RegisterBy = same.Min(x => x.Item.RegisterBy)
        };
    }
}
