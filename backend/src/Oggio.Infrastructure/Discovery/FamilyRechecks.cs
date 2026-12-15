using System.Text.Json;
using Oggio.Application.Discovery;
using Oggio.Application.Outings;
using Oggio.Domain;

namespace Oggio.Infrastructure.Discovery;

public record RecheckPlan(string Selector, int Calendars, int RequestLimit, int Options);

// A local replay estimates the cost of confirming existing results between
// discovery passes. A quiet calendar today can publish new activities tomorrow.
public record FamilyRechecks(int Calendars, int RequestLimit, RecheckPlan? First, RecheckPlan? Shortlist, RecheckPlan? All)
{
    public static async Task<FamilyRechecks> Read(Source[] sources, IFeedStore store, Catalog catalog,
        DateTimeOffset now, FamilyResult[] current, Func<Listing[], FamilyResult[]> search, CancellationToken token)
    {
        var approved = sources.Where(s => s.Approved).ToArray();
        // Use the same all-due assumption for every group. Count shared pages
        // and policy requests once across the group, even on an empty cache.
        var full = await CalendarEstimate.Read(approved, null, catalog, now, token);
        if (current.All(row => row.Options.Length == 0)) return new(approved.Length, full.RequestLimit, null, null, null);
        var feeds = new Dictionary<string, FeedSnapshot>(StringComparer.Ordinal);
        foreach (var source in approved)
        {
            token.ThrowIfCancellationRequested();
            var url = source.Url.AbsoluteUri;
            if (await store.Find(url, token) is { } feed && feed.Source == url &&
                Verification.Fresh(feed.CheckedAt, now) && Verification.Fresh(feed.AsOf(), now))
                feeds.Add(url, feed);
        }
        var keys = feeds.ToDictionary(p => p.Key, p => p.Value.Listings.Select(Verification.Key).ToArray());

        async Task<RecheckPlan?> Plan(Func<FamilyResult, IEnumerable<FamilyOption>> scope)
        {
            token.ThrowIfCancellationRequested();
            var expected = current.SelectMany(scope).ToArray();
            var shared = expected.Select(o => Verification.Key(o.Event)).ToHashSet();
            var links = expected.SelectMany(o => new[]
            {
                o.Event.Corroboration?.Page, o.Event.StartConflict?.Page, o.EarlierPart?.Url
            }).OfType<string>().ToHashSet(StringComparer.Ordinal);

            // Even a feed with no eligible options can carry a competing
            // age limit, registration deadline or schedule. Keep the whole
            // connected group of calendars for each matching occurrence.
            var selected = new HashSet<string>(StringComparer.Ordinal);
            int count;
            do
            {
                count = selected.Count;
                foreach (var (url, feed) in feeds)
                {
                    if (selected.Contains(url) || !keys[url].Any(shared.Contains) &&
                        !feed.Listings.Any(e => links.Contains(e.Url))) continue;
                    selected.Add(url);
                    shared.UnionWith(keys[url]);
                }
            } while (selected.Count != count);

            var group = approved.Where(s => selected.Contains(s.Url.AbsoluteUri)).ToArray();
            var selector = string.Join(',', group.Select(CalendarEstimate.Id));
            if (CalendarEstimate.Select(sources, selector) == null) return null;
            var events = PublicCalendarIndex.Merge(new(group), group.Select(s => feeds[s.Url.AbsoluteUri]), now);
            var replay = search(events);
            // Compare per household, including order, fees, warnings and trip
            // times. A missing prerequisite or changed snapshot invalidates
            // the suggestion. Never export the comparison data in the plan.
            byte[] View(FamilyResult[] rows) =>
                JsonSerializer.SerializeToUtf8Bytes(rows.Select(r => new { r.Id, Options = scope(r) }));
            if (!View(current).AsSpan().SequenceEqual(View(replay))) return null;
            var cost = await CalendarEstimate.Read(group, null, catalog, now, token);
            return new(selector, group.Length, cost.RequestLimit, expected.Length);
        }

        return new(approved.Length, full.RequestLimit, await Plan(r => r.Options.Take(1)),
            await Plan(r => r.Shortlist()), await Plan(r => r.Options));
    }
}
