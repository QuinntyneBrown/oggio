using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using MediatR;
using Oggio.Domain;

namespace Oggio.Application.Discovery;

public sealed class RefreshHandler(IFeedStore store, IFetcher fetch, IEnumerable<IEventAdapter> parsers, Catalog catalog,
    TimeProvider clock, ICalendarIndex? index = null) : IRequestHandler<Refresh, string>
{
    public async Task<string> Handle(Refresh request, CancellationToken token)
    {
        var source = request.Source;
        if (!source.Approved) return "Terms not approved";
        var key = source.Url.AbsoluteUri;
        var previous = await store.Find(key, token);
        var due = Verification.Due(previous, clock.GetUtcNow());
        // The validators belong to the source bytes, not to the derived calendar.
        // Reparse after changing a venue, policy, or adapter contract.
        var version = source.Format switch
        {
            "local-venue" => 3,
            "library-ical" or "shared-events" or "613cal" or "artsdata" or "local-program" => 2,
            _ => 1
        };
        var mapping = Convert.ToHexString(SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(new
        {
            Version = version, source, catalog.Interests, catalog.Keywords
        })));
        if (!due && previous?.Mapping == mapping) return "Not due";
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
            var links = (index ?? throw new InvalidOperationException("Missing calendar index reader."))
                .Details(source, root.Body);
            if (links.Length == 0) throw new InvalidDataException("No approved event links found.");
            var results = new List<Listing>();
            var remaining = 12 * 1024 * 1024 - Encoding.UTF8.GetByteCount(root.Body);
            foreach (var url in links.Take(8))
            {
                token.ThrowIfCancellationRequested();
                var detail = source with { Url = url };
                var download = await fetch.Read(detail, null, token);
                if (download?.Body is not { } body || (remaining -= Encoding.UTF8.GetByteCount(body)) < 0)
                    throw new InvalidDataException("Incomplete event details.");
                results.AddRange(parser.Parse(detail, body));
            }
            items = results;
        }
        else if (parser is IPagedCalendar pages)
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
                if (cached == null) throw new InvalidDataException("No calendar for revalidation.");
                items = cached.Listings;
                revalidated = true;
                generatedAt = cached.GeneratedAt;
                tag = cached.Tag;
                modified = cached.Modified;
            }
        }
        var now = clock.GetUtcNow();
        if (generatedAt is { } stamp && (stamp > now.AddMinutes(5) || now - stamp >= Verification.MaxAge))
            throw new InvalidDataException("Outdated calendar publication.");
        // A policy change can force an early download. It cannot count as an
        // independent scheduled recheck for today's recommendations. Retain
        // the last scheduled confirmation only for unchanged sessions.
        var listings = Verification.Check(previous, items, now, catalog, scheduledRecheck: due,
            revalidated: revalidated);
        await store.Put(new(key, now, tag, modified, listings) { GeneratedAt = generatedAt, Mapping = mapping }, token);
        return $"Checked {listings.Length} listings";
    }

    private async Task<List<Listing>> ReadWindow(IPagedCalendar adapter, Source source, CancellationToken token)
    {
        var first = DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeBySystemTimeZoneId(clock.GetUtcNow(), source.Zone).Date);
        var visited = new HashSet<string>(StringComparer.Ordinal);
        var items = new List<Listing>();
        var remaining = 12 * 1024 * 1024;
        string? cursor = null;
        do
        {
            var url = adapter.Page(source, first, cursor);
            if (!url.IsAbsoluteUri || url.GetLeftPart(UriPartial.Path) != source.Url.GetLeftPart(UriPartial.Path) ||
                !visited.Add(url.AbsoluteUri) || visited.Count > 12)
                throw new InvalidDataException("Unexpected calendar page.");
            var download = await fetch.Read(source with { Url = url }, null, token);
            if (download?.Body is not { } body || (remaining -= Encoding.UTF8.GetByteCount(body)) < 0)
                throw new InvalidDataException("Incomplete calendar window.");
            items.AddRange(adapter.Parse(source, body));
            cursor = adapter.NextCursor(body, visited.Count);
        } while (cursor != null);
        return items;
    }
}
