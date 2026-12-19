using System.Collections.Concurrent;
using System.Globalization;
using Oggio.Application.Events;
using Oggio.Domain;

namespace Oggio.Application.Collections;

/// <summary>The scoped services a collection's events are read from.</summary>
public sealed record EventSources(IListings Listings, IEventPhotos Photos, IScores Scores, IEventTags? Tags = null);

/// <summary>The tags staff gave events, which a rule can read (L2-396). They are never shown to a family.</summary>
public interface IEventTags
{
    /// <summary>Changes whenever any tag does. Null before the first tag is stored.</summary>
    Task<Guid?> Revision(CancellationToken token);
    /// <summary>The tags of every tagged event, by event ID.</summary>
    Task<IReadOnlyDictionary<string, string[]>> OfEvents(CancellationToken token);
}

/// <summary>An event a collection can show. <c>Start</c> is in the time of the place it is at.</summary>
public sealed record CollectionEntry(string Id, Listing Item, DateTimeOffset Start, EventPhoto Photo);

/// <summary>The events of a collection in order, and how many more match but have no described picture (L2-328 criterion 8).</summary>
public sealed record CollectionMatch(CollectionEntry[] Events, int NoPicture)
{
    public static readonly CollectionMatch None = new([], 0);
}

/// <summary>Works out which events belong to a collection (L2-328). Every answer comes from what is stored now.</summary>
public sealed class CollectionEvents(EventPages events, Catalog catalog, TimeProvider clock)
{
    public const int MostPicked = 100;
    public const int MostMatched = 200;
    private static readonly TimeZoneInfo Toronto = TimeZoneInfo.FindSystemTimeZoneById("America/Toronto");
    private static readonly CompareInfo Plain = CultureInfo.InvariantCulture.CompareInfo;
    // Many events share a venue, so each position is measured once.
    private readonly ConcurrentDictionary<(double, double), string> cities = new();
    public static readonly TimeSpan CheckTagsEvery = TimeSpan.FromSeconds(30);
    private sealed record Tagged(Guid? Revision, IReadOnlyDictionary<string, string[]> Tags, DateTimeOffset ConfirmedAt);
    private static readonly IReadOnlyDictionary<string, string[]> NoTags = new Dictionary<string, string[]>();
    private volatile Tagged? tagged;

    /// <summary>Call when this replica changes a tag, so its next answer reads them again.</summary>
    public void TagsChanged() => tagged = null;

    // Every event's tags in memory. A replica asks for one revision at most every 30 seconds and reads the tags again
    // only when it differs, as it does for event details. A rule that cannot read tags sees none.
    private async Task<IReadOnlyDictionary<string, string[]>> Tags(IEventTags? source, CancellationToken token)
    {
        if (source == null) return NoTags;
        var now = clock.GetUtcNow();
        var saved = tagged;
        if (saved != null && now - saved.ConfirmedAt < CheckTagsEvery) return saved.Tags;
        try
        {
            var revision = await source.Revision(token);
            if (saved != null && saved.Revision == revision) return (tagged = saved with { ConfirmedAt = now }).Tags;
            return (tagged = new(revision, revision == null ? NoTags : await source.OfEvents(token), now)).Tags;
        }
        catch (Exception) when (!token.IsCancellationRequested)
        {
            return (tagged = (saved ?? new(null, NoTags, now)) with { ConfirmedAt = now }).Tags;
        }
    }

    /// <summary>The published events that have not ended, read once for a whole answer.</summary>
    public async Task<Open> Read(EventSources sources, CancellationToken token)
    {
        var now = clock.GetUtcNow();
        var open = (await events.Stored(sources.Listings, token)).Select(known => known.Item)
            .Where(item => item.End > now && item.VerifiedAt != null && item.StartConflict == null)
            .Select(item => (Id: Verification.EventId(item), Item: item)).DistinctBy(x => x.Id).ToArray();
        return new(this, open, await sources.Photos.For([.. open.Select(x => x.Id)], token), sources.Scores, now, await Tags(sources.Tags, token));
    }

    private CollectionCandidate Candidate(string id, Listing item, int? score, DateTimeOffset now, string[] tags)
    {
        var start = Local(item);
        var city = cities.GetOrAdd((item.Latitude, item.Longitude), _ => new Place(item.Latitude, item.Longitude, "").NearestCity(catalog) ?? "");
        var organiser = item.Provider ?? (Uri.TryCreate(item.Url, UriKind.Absolute, out var link) ? link.Host : "");
        return new(id, item.Title, item.Venue, organiser, city, item.Interests, item.Category,
            start.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture), start.ToString("HH:mm", CultureInfo.InvariantCulture),
            (double?)item.Price, item.MinAge, item.MaxAge, score,
            item.VerifiedAt is { } at && at <= now && Day(at) == Day(now) && !item.NeedsAvailabilityCheck(now))
        {
            Tags = tags
        };
    }

    private DateTimeOffset Local(Listing item) => TimeZoneInfo.ConvertTime(item.Start, events.Near(item).Zone);
    private static string Day(DateTimeOffset at) => TimeZoneInfo.ConvertTime(at, Toronto).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    public sealed class Open
    {
        private readonly CollectionEvents owner;
        private readonly (string Id, Listing Item)[] open;
        private readonly Dictionary<string, CollectionEntry> showing;
        private readonly IScores scores;
        private readonly DateTimeOffset now;
        private readonly IReadOnlyDictionary<string, string[]> tags;
        private CollectionCandidate[]? candidates;

        internal Open(CollectionEvents owner, (string Id, Listing Item)[] open, IReadOnlyDictionary<string, EventPhoto[]> photos, IScores scores, DateTimeOffset now,
            IReadOnlyDictionary<string, string[]> tags)
        {
            (this.owner, this.open, this.scores, this.now, this.tags) = (owner, open, scores, now, tags);
            showing = open.Where(x => photos.ContainsKey(x.Id)).ToDictionary(x => x.Id, x => new CollectionEntry(x.Id, x.Item, owner.Local(x.Item), photos[x.Id][0]));
        }

        /// <summary>Whether a collection can show this event: published, not ended, with a described picture.</summary>
        public bool Shows(string id) => showing.ContainsKey(id);

        /// <summary>Those of these events that a collection can show, in the same order.</summary>
        public CollectionEntry[] Showing(IEnumerable<string> ids) =>
            [.. ids.Distinct().Select(id => showing.GetValueOrDefault(id)).OfType<CollectionEntry>()];

        public async Task<CollectionMatch> Of(EventChoice choice, CancellationToken token, bool unlimited = false)
        {
            if (choice.Mode != "rule") return new([.. Showing(choice.EventIds).Take(unlimited ? int.MaxValue : MostPicked)], 0);
            // A blank rule is not finished yet. It never means every event.
            if (string.IsNullOrWhiteSpace(choice.Rule)) return CollectionMatch.None;
            var rule = CollectionRule.Parse(choice.Rule);
            candidates ??= await Candidates(token);
            var found = rule.Choose(candidates, Day(now)).ToLookup(x => Shows(x.Id));
            return new([.. found[true].Take(unlimited ? int.MaxValue : MostMatched).Select(x => showing[x.Id])], found[false].Count());
        }

        /// <summary>
        /// The events a collection leaves out only for lack of a described picture, soonest first (L2-361): those of a
        /// hand-picked list that have not ended, or those its rule matches today.
        /// </summary>
        public async Task<(string Id, DateTimeOffset Start)[]> Missing(EventChoice choice, CancellationToken token)
        {
            IEnumerable<string> ids = choice.EventIds;
            if (choice.Mode == "rule")
            {
                if (string.IsNullOrWhiteSpace(choice.Rule)) return [];
                var rule = CollectionRule.Parse(choice.Rule);
                candidates ??= await Candidates(token);
                ids = rule.Choose(candidates, Day(now)).Select(x => x.Id);
            }
            var starts = open.ToDictionary(x => x.Id, x => x.Item.Start);
            return [.. ids.Distinct().Where(id => starts.ContainsKey(id) && !Shows(id)).Select(id => (Id: id, Start: starts[id]))
                .OrderBy(x => x.Start).ThenBy(x => x.Id, StringComparer.Ordinal)];
        }

        /// <summary>The day the rules read as today, such as 2026-06-13: the day in Toronto.</summary>
        public string Today => Day(now);

        /// <summary>
        /// Every published event that has not ended and that the rule chooses, in its order, whether or not it has a
        /// picture: what a carousel from tags or from a query shows (L2-414 criterion 1).
        /// </summary>
        public async Task<string[]> Chosen(CollectionRule rule, CancellationToken token)
        {
            candidates ??= await Candidates(token);
            return [.. rule.Choose(candidates, Day(now)).Select(x => x.Id)];
        }

        /// <summary>The events of a carousel's query, worked out as a rule's are (L2-329 criterion 4).</summary>
        public Task<CollectionMatch> Of(string query, CancellationToken token) => Of(new EventChoice("rule", []) { Rule = query }, token);

        private async Task<CollectionCandidate[]> Candidates(CancellationToken token)
        {
            var found = await scores.Read(open.Select(x => x.Id), token);
            return [.. open.Select(x => owner.Candidate(x.Id, x.Item, found.GetValueOrDefault(x.Id)?.Number, now, tags.GetValueOrDefault(x.Id) ?? []))];
        }

        /// <summary>The first events whose title holds these words, whatever their case and accents (L2-328 criterion 6).</summary>
        public CollectionEntry[] Search(string words, HashSet<string> except, int most) =>
            [.. showing.Values.Where(x => !except.Contains(x.Id) && Plain.IndexOf(x.Item.Title, words,
                CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace) >= 0)
                .OrderBy(x => x.Item.Start).ThenBy(x => x.Id, StringComparer.Ordinal).Take(most)];
    }
}
