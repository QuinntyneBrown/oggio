using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using MediatR;
using Oggio.Domain;

namespace Oggio.Application.Discovery;

public sealed class RefreshHandler(IFeedStore store, IFetcher fetch, IEnumerable<IEventAdapter> parsers, Catalog catalog,
    TimeProvider clock, ILinkIndex? index = null) : IRequestHandler<Refresh, string>
{
    // Both the offline estimate and refresh use the same clock and cache
    // identity rules. An early mapping change never verifies a new row.
    internal static (bool Due, string Mapping, string Reason) Check(Source source, FeedSnapshot? previous,
        Catalog catalog, DateTimeOffset now)
    {
        var due = Verification.Due(previous, now);
        // The validators belong to the source bytes, not to the events read from them.
        // Reparse after changing a venue, policy, or adapter contract.
        var version = source.Format switch
        {
            "local-program" when source.Guide != null => 9,
            "local-program" when source.ConfirmStarts => 7,
            "local-accordion" when source.DetailPath != null => 2,
            "local-program" when source.DetailPath != null => 5,
            "local-schema" when source.CategoryPath != null => 4,
            "local-schema" when source.DetailPath == null && source.Venues.Values.Any(v => v.Street != null) => 7,
            "local-venue" when source.Series?.Schedule != null => 11,
            "local-venue" when source.Series != null => 10,
            "local-month" => 5,
            "local-roundup" => 2,
            "local-classes" when source.Series?.FeaturedClasses != true => 2,
            "local-venue" when source.AccompaniedTeamGames != null => 7,
            "local-venue" when source.DetailPath != null => 9,
            "local-venue" => 6,
            "local-drop-in" or "local-centre" => 4,
            "toronto-library" => 3,
            "toronto-drop-in" => 2,
            "local-imis" => 4,
            "shared-events" or "library-ical" or "local-program" => 3,
            "613cal" or "artsdata" or "local-schema" or "jsonld" => 2,
            _ => 1
        };
        var mapping = Convert.ToHexString(SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(new
        {
            // A validator on an evergreen timetable only covers the window
            // generated on that local date. Re-anchor it after midnight.
            Version = source.Format == "local-daily"
                ? (object)new { version, First = DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeBySystemTimeZoneId(
                    now, source.Zone).Date) }
                : source.Series?.FeaturedClasses == true ? new { version, catalog.ActivityKeywords, catalog.SearchKeywords }
                : source.Format is "library-ical" or "local-roundup" or "local-news" or "local-centre" or "local-accordion" ||
                source.Series != null || source.CategoryPath != null ||
                source.Format == "local-program" && source.DetailPath != null
                ? (object)new { version, catalog.ActivityKeywords }
                : source.AccompaniedTeamGames != null ? new { version, Topics = catalog.SearchKeywords.Keys } : version,
            source, catalog.Interests, catalog.Keywords
        })));
        return (due, mapping, previous == null ? "new" : due ? "due" :
            previous.Mapping != mapping ? "changed" : "cached");
    }

    public async Task<string> Handle(Refresh request, CancellationToken token)
    {
        var source = request.Source;
        if (!source.Approved) return "Terms not approved";
        var key = source.Url.AbsoluteUri;
        var previous = await store.Find(key, token);
        var (due, mapping, reason) = Check(source, previous, catalog, clock.GetUtcNow());
        if (reason == "cached") return "Not due";
        var parser = parsers.Single(p => p.Format == source.Format);
        DateTimeOffset? generatedAt = null;
        IEnumerable<Listing> items;
        var revalidated = false;
        string? tag = null;
        DateTimeOffset? modified = null;
        if (source.DetailPath != null)
        {
            // A validator on the index cannot confirm any of its detail pages.
            var root = await fetch.Read(source, null, token);
            if (root?.Body == null) return Refresh.Unavailable;
            var linked = await LinkedSource.Read(source, parser, fetch,
                index ?? throw new InvalidOperationException("Missing link index."), root.Body,
                previous, catalog, clock, due, mapping, token);
            await store.Put(linked, token);
            return $"Checked {linked.Listings.Length} listings, {linked.Details!.Failed} failed details, " +
                $"{linked.Details.Deferred} deferred, {linked.Details.Reused} reused, " +
                $"{linked.Details.SkippedEmpty} empty pages skipped";
        }
        else if (source.AccompaniedTeamGames != null && !source.SinglePage && parser is ITeamSchedule board)
        {
            // A validator on the index cannot refresh the supplementary schedule.
            var root = await fetch.Read(source, null, token);
            if (root?.Body == null) return Refresh.Unavailable;
            items = await TeamSchedule.Read(source, board, root.Body, catalog, fetch, token);
        }
        else if (source.Weekly != null && parser is IWeeklyAdapter weeks)
        {
            items = await WeeklyWindow.Read(source, weeks, fetch, clock.GetUtcNow(), token);
        }
        else if (source.IndoorLocations is { Approved: true } && parser is ILocationAdapter boardWithLocations)
        {
            // The schedule's validators cannot cover a second publisher's
            // directory or confirm that yesterday's notices are still current.
            var root = await fetch.Read(source, null, token);
            if (root?.Body == null) return Refresh.Unavailable;
            var locations = await (request.Directories ?? new LocationDirectories())
                .Read(source, fetch, boardWithLocations, clock, token);
            token.ThrowIfCancellationRequested();
            (items, generatedAt) = boardWithLocations.Read(source, root.Body, locations);
        }
        else if (parser is IPagedAdapter pages && !source.SinglePage)
        {
            // One page's validator cannot revalidate an entire rolling window.
            items = await ReadWindow(pages, source, token);
        }
        else
        {
            var cached = previous?.Mapping == mapping ? previous : null;
            var download = await fetch.Read(source, cached, token);
            if (download == null) return Refresh.Unavailable;
            if (download.Body is { } body)
            {
                (items, generatedAt) = parser.Read(source, body);
                tag = download.Tag;
                modified = download.Modified;
            }
            else
            {
                if (cached == null) throw new InvalidDataException("No saved events for revalidation.");
                items = cached.Listings;
                revalidated = true;
                generatedAt = cached.GeneratedAt;
                tag = cached.Tag;
                modified = cached.Modified;
            }
        }
        var now = clock.GetUtcNow();
        // An old file is no new check, so it cannot verify anything for today. The last good read stays, and
        // its events stay listed until they end (L2-390).
        if (generatedAt is { } stamp && (stamp > now.AddMinutes(5) || now - stamp >= Verification.MaxAge))
            throw new InvalidDataException("Outdated publication.");
        // A policy change can force an early download. It cannot count as an
        // independent scheduled recheck for today's recommendations. Retain
        // the last scheduled confirmation only for unchanged sessions.
        var parsed = items.ToArray();
        var listings = Verification.Check(previous, parsed, now, catalog, scheduledRecheck: due,
            revalidated: revalidated);
        request.Rejected = parsed.Count(item => item.End <= now);
        request.Duplicates = parsed.Length - request.Rejected - listings.Length;
        await store.Put(new(key, now, tag, modified, listings) { GeneratedAt = generatedAt, Mapping = mapping }, token);
        var held = listings.Count(x => x.HoursUncertain);
        return $"Checked {listings.Length} listings" + (held == 0 ? "" : $", {held} with uncertain hours");
    }

    private async Task<List<Listing>> ReadWindow(IPagedAdapter adapter, Source source, CancellationToken token)
    {
        var first = DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeBySystemTimeZoneId(clock.GetUtcNow(), source.Zone).Date);
        var visited = new HashSet<string>(StringComparer.Ordinal);
        var items = new List<Listing>();
        var remaining = 12 * 1024 * 1024;
        string? cursor = null;
        var bodies = new List<string>();
        do
        {
            var url = adapter.Page(source, first, cursor);
            if (!url.IsAbsoluteUri || url.GetLeftPart(UriPartial.Path) != source.Url.GetLeftPart(UriPartial.Path) ||
                !visited.Add(url.AbsoluteUri) || visited.Count > RefreshPass.WindowLimit)
                throw new InvalidDataException("Unexpected page.");
            var page = source with { Url = url, Post = adapter.Form(source, first, cursor) };
            var download = await fetch.Read(page, null, token);
            if (download?.Body is not { } body || (remaining -= Encoding.UTF8.GetByteCount(body)) < 0)
                throw new InvalidDataException("Incomplete window of dates.");
            items.AddRange(adapter.ParsePage(source, first, body));
            bodies.Add(body);
            cursor = adapter.NextCursor(body, visited.Count);
        } while (cursor != null);
        if (adapter is IPatternAdapter weekly)
        {
            // One request per weekly programme, on the list's own host, soonest
            // session first. The pass budget allows only a few, so later
            // programmes wait for a later pass. An unread or unexpected date
            // page drops that programme only.
            var soonest = bodies.SelectMany(body => weekly.Patterns(source, body, first).Select(link => (Body: body, link.Url, link.Next)))
                .Where(link => link.Url.IsAbsoluteUri && link.Url.Scheme == "https" && link.Url.Host == source.Url.Host)
                .OrderBy(link => link.Next).ThenBy(link => link.Url.AbsoluteUri, StringComparer.Ordinal)
                .Where(link => visited.Add(link.Url.AbsoluteUri)).Take(RefreshPass.PatternLimit).ToArray();
            foreach (var (body, url, _) in soonest)
            {
                try
                {
                    var dates = await fetch.Read(source with { Url = url }, null, token);
                    if (dates?.Body is not { } content) continue;
                    if ((remaining -= Encoding.UTF8.GetByteCount(content)) < 0) break;
                    items.AddRange(weekly.Repeats(source, body, url, content, first).ToArray());
                }
                catch (Exception error) when (!token.IsCancellationRequested &&
                    error is HttpRequestException or InvalidDataException or System.Text.Json.JsonException or OperationCanceledException)
                {
                }
            }
        }
        if (adapter is IFacilityAdapter facilities && source.Facilities is { Approved: true } guide &&
            items.Any(facilities.Applies))
        {
            // Optional shared evidence. A missing service notice never means
            // a facility is open or cancels a future event.
            async Task<string?> Supplement(Uri url)
            {
                if (remaining <= 0 || !visited.Add(url.AbsoluteUri)) return null;
                try
                {
                    var endpoint = source with { Url = url, Terms = guide.Terms, Facilities = null };
                    var page = await fetch.Read(endpoint, null, token);
                    if (page?.Body is not { } body) return null;
                    var size = Encoding.UTF8.GetByteCount(body);
                    remaining -= size;
                    return remaining >= 0 && size <= 512 * 1024 ? body : null;
                }
                catch (Exception error) when (!token.IsCancellationRequested &&
                    error is HttpRequestException or InvalidDataException or OperationCanceledException)
                {
                    return null;
                }
            }
            var indoor = await Supplement(guide.Indoor);
            var notices = await Supplement(guide.Notices);
            token.ThrowIfCancellationRequested();
            return facilities.Annotate(items, guide, indoor, notices, clock.GetUtcNow());
        }
        return items;
    }
}
