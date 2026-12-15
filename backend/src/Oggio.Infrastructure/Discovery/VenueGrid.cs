using System.Globalization;
using AngleSharp.Dom;
using Oggio.Application.Discovery;
using Oggio.Domain;

namespace Oggio.Infrastructure.Discovery;

public sealed partial class CalendarIndex
{
    // A venue directory may show a calendar and a site-wide list of related
    // links on the same page. Use only cards from the programme grid. The
    // card establishes a local day, never a time, price or age policy.
    private sealed record VenueDay(Uri Target, DateOnly Date, string Title, string Venue, string Zone)
        : CalendarLink(Target, Date, false)
    {
        public override bool InWindow(DateOnly first) => Priority(first) == 0;
        public override bool Matches(Listing item) =>
            item.Title == Title && item.Venue == Venue &&
            DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeBySystemTimeZoneId(item.Start, Zone).Date) == Date;
    }

    private static CalendarLink[] VenueGrid(Source source, IDocument page, string prefix)
    {
        if (page.QuerySelector("base[href]") != null) return [];
        var approved = Links(page, source.Url, source.Url, prefix)
            .Where(row => row.Url.Query.Length == 0)
            .ToDictionary(row => row.Anchor, row => row.Url);
        var matched = new Dictionary<string, VenueDay?>(StringComparer.Ordinal);
        foreach (var tile in page.QuerySelectorAll("main .grid__blocks ul.list__blocks > li.block--event"))
        {
            var images = tile.QuerySelectorAll("a.block__img");
            var titles = tile.QuerySelectorAll(".block__info h4.block__title a");
            var urls = images.Concat(titles).Select(a => approved.GetValueOrDefault(a)).OfType<Uri>().Distinct().ToArray();
            VenueDay? card = null;
            if (urls is [var url] && images is [var image] && titles is [var anchor] &&
                approved.ContainsKey(anchor) && approved.ContainsKey(image) && !Attendance.UnavailableIn(tile) &&
                tile.QuerySelectorAll(".block__info p.block__partner") is [var partner] &&
                tile.QuerySelectorAll(".block__info p.block__date") is [var date] &&
                Attendance.WordsIn(anchor) is { Length: > 0 and <= 240 } title && image.GetAttribute("aria-label") == title &&
                Attendance.WordsIn(partner) is { Length: > 0 } venue && source.Venues.ContainsKey(venue) &&
                Attendance.InPerson(title, venue) &&
                DateOnly.TryParseExact(Attendance.WordsIn(date), "MMMM d, yyyy", CultureInfo.InvariantCulture,
                    DateTimeStyles.None, out var day))
                card = new(url, day, title, venue, source.Zone);
            // Copies for mobile and desktop may repeat a card. An unavailable
            // or contradictory copy invalidates every copy of the same link.
            foreach (var path in urls.Select(u => u.AbsolutePath.TrimEnd('/')))
                matched[path] = matched.TryGetValue(path, out var previous) && previous != card ? null : card;
        }
        return matched.Values.OfType<CalendarLink>().ToArray();
    }
}
