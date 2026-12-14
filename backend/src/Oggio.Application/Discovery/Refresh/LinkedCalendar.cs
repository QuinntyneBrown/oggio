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
        var remaining = 12 * 1024 * 1024 - Encoding.UTF8.GetByteCount(html);
        var calendar = index.Details(source, html);
        var missingGuide = false;
        if (source.Guide is { Approved: true } guide)
        {
            try
            {
                // Spend at most two requests on discovery. Leave at least
                // half the combined budget for authoritative details.
                async Task<string> ReadGuide(Uri url)
                {
                    var download = await fetch.Read(source with
                    {
                        Url = url, Approved = guide.Approved, Terms = guide.Terms, Guide = null
                    }, null, token);
                    if (download?.Body is not { } body) throw new InvalidDataException("Guide unavailable.");
                    remaining -= Encoding.UTF8.GetByteCount(body);
                    return remaining >= 6 * 1024 * 1024 ? body : throw new InvalidDataException("Guide too large.");
                }
                var article = index.Article(guide, await ReadGuide(guide.Url))
                    ?? throw new InvalidDataException("Missing current guide.");
                var supplement = index.Details(source, await ReadGuide(article), article);
                missingGuide = supplement.Length == 0;
                calendar = [.. calendar, .. supplement];
            }
            catch (Exception error) when (!token.IsCancellationRequested &&
                error is InvalidDataException or HttpRequestException or OperationCanceledException)
            {
                missingGuide = true;
            }
        }
        var local = TimeZoneInfo.ConvertTimeBySystemTimeZoneId(clock.GetUtcNow(), source.Zone);
        var first = DateOnly.FromDateTime(local.Date);
        var links = calendar.OrderBy(link => link.Priority(first))
            .Select(link => link.Url).DistinctBy(url => url.AbsolutePath.TrimEnd('/')).ToArray();
        if (links.Length == 0) throw new InvalidDataException("No approved event links found.");
        var seen = previous?.Mapping == mapping ? previous.Details?.Attempts : null;
        var selected = links.Take(4).Concat(links.Skip(4)
            .OrderBy(url => seen?.GetValueOrDefault(url.AbsolutePath) ?? DateTimeOffset.MinValue).Take(4));
        var attempts = new Dictionary<string, DateTimeOffset>();
        var results = new List<Listing>();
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
            Mapping = mapping, Details = new(attempts, failed + (missingGuide ? 1 : 0), deferred.Count)
        };
    }
}
