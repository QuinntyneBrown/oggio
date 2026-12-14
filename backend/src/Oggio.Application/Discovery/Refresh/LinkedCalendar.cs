using System.Text;
using Oggio.Domain;

namespace Oggio.Application.Discovery;

internal static class LinkedCalendar
{
    // Keep a publisher inside its share of the pass. Always recheck the first
    // few events. Other slots go to unseen details, then the oldest attempts.
    public static async Task<FeedSnapshot> Read(Source source, IEventAdapter parser, IFetcher fetch,
        ICalendarIndex index, string html, FeedSnapshot? previous, Catalog catalog, TimeProvider clock,
        bool due, string mapping, CancellationToken token)
    {
        var links = index.Details(source, html);
        if (links.Length == 0) throw new InvalidDataException("No approved event links found.");
        var seen = previous?.Mapping == mapping ? previous.Details?.Attempts : null;
        var selected = links.Take(4).Concat(links.Skip(4)
            .OrderBy(url => seen?.GetValueOrDefault(url.AbsolutePath) ?? DateTimeOffset.MinValue).Take(4));
        var attempts = new Dictionary<string, DateTimeOffset>();
        var results = new List<Listing>();
        var remaining = 12 * 1024 * 1024 - Encoding.UTF8.GetByteCount(html);
        var failed = 0;
        foreach (var url in selected)
        {
            token.ThrowIfCancellationRequested();
            var detail = source with { Url = url };
            attempts[url.AbsolutePath] = clock.GetUtcNow();
            try
            {
                var download = await fetch.Read(detail, null, token);
                if (download?.Body is not { } body) { failed++; continue; }
                if ((remaining -= Encoding.UTF8.GetByteCount(body)) < 0)
                    throw new InvalidDataException("Event detail budget exceeded.");
                var page = parser.Parse(detail, body).ToArray();
                results.AddRange(page.Where(item => new Uri(item.Url).GetLeftPart(UriPartial.Path) ==
                    url.GetLeftPart(UriPartial.Path)));
            }
            catch (Exception error) when (!token.IsCancellationRequested && remaining >= 0 &&
                error is InvalidDataException or HttpRequestException or OperationCanceledException)
            {
                failed++;
            }
        }
        token.ThrowIfCancellationRequested();
        if (failed == attempts.Count) throw new InvalidDataException("All event details unavailable.");

        var now = clock.GetUtcNow();
        var fresh = Verification.Check(previous, results, now, catalog, scheduledRecheck: due);
        // Keep only still-linked, unvisited pages. Do not re-verify them or
        // extend their expiry merely because the publisher index was refreshed.
        var deferred = links.Select(u => u.AbsolutePath).Where(p => !attempts.ContainsKey(p)).ToHashSet();
        var retained = new List<Listing>();
        if (seen != null)
        {
            foreach (var path in deferred)
                if (seen.TryGetValue(path, out var at) && Verification.Fresh(at, now)) attempts[path] = at;
            foreach (var item in previous!.Listings)
            {
                var path = new Uri(item.Url).AbsolutePath;
                if (item.End > now && deferred.Contains(path) && attempts.ContainsKey(path)) retained.Add(item);
            }
        }
        return new FeedSnapshot(source.Url.AbsoluteUri, now, null, null,
            fresh.Concat(retained).DistinctBy(Verification.Key).ToArray())
        {
            Mapping = mapping, Details = new(attempts, failed, deferred.Count)
        };
    }
}
