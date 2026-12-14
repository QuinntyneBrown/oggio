using System.Text;
using MediatR;
using Oggio.Domain;

namespace Oggio.Application.Discovery;

public sealed class RefreshHandler(IFeedStore store, IFetcher fetch, IEnumerable<IEventAdapter> parsers, Catalog catalog, TimeProvider clock) : IRequestHandler<Refresh, string>
{
    public async Task<string> Handle(Refresh request, CancellationToken token)
    {
        var source = request.Source;
        if (!source.Approved) return "Terms not approved";
        var key = source.Url.AbsoluteUri;
        var previous = await store.Find(key, token);
        if (!Verification.Due(previous, clock.GetUtcNow())) return "Not due";
        var parser = parsers.Single(p => p.Format == source.Format);
        IEnumerable<Listing> items;
        string? tag = null;
        DateTimeOffset? modified = null;
        if (parser is IPagedCalendar pages)
        {
            // One page's validator cannot revalidate an entire rolling window.
            items = await ReadWindow(pages, source, token);
        }
        else
        {
            var download = await fetch.Read(source, previous, token);
            if (download == null) return "Access declined or unavailable";
            var unchanged = download.Body == null;
            items = unchanged ? previous!.Listings : parser.Parse(source, download.Body!);
            tag = unchanged ? previous!.Tag : download.Tag;
            modified = unchanged ? previous!.Modified : download.Modified;
        }
        var now = clock.GetUtcNow();
        var listings = Verification.Check(previous, items, now, catalog);
        await store.Put(new(key, now, tag, modified, listings), token);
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
            cursor = adapter.NextCursor(body);
        } while (cursor != null);
        return items;
    }
}
