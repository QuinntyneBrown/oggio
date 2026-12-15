using System.Globalization;
using AngleSharp.Dom;
using Oggio.Application.Discovery;

namespace Oggio.Infrastructure.Discovery;

// WP Event Manager publishes a small chronological page and category
// archives. Look for a category shared by distinct sessions of a programme.
public sealed partial class CalendarIndex : ISessionNavigation
{
    private const string PublishedRow = ".event_listing.status-publish";

    // A calendar can end part way through a weekend. A publisher's own
    // navigation sometimes explicitly identifies another date of this run.
    public Uri? NextSession(Source source, string html, string title)
    {
        if (source.CategoryPath == null || source.DetailPath == null) return null;
        using var page = Parse(html);
        if (page.QuerySelector("base[href]") != null ||
            page.QuerySelectorAll("link[rel=canonical]") is not [var canonical] ||
            canonical.GetAttribute("href") != source.Url.AbsoluteUri ||
            page.QuerySelectorAll(".nav-next a[rel=next]") is not [var next] ||
            next.Closest("[hidden], [aria-hidden=true], template, del") != null ||
            next.QuerySelectorAll(".nav-title") is not [var label] || Attendance.WordsIn(label) != title ||
            Attendance.UnavailableIn(next)) return null;
        return Links(page, source.Url, source.Url, source.DetailPath)
            .Where(l => l.Anchor == next && l.Url.Query.Length == 0).Select(l => l.Url).SingleOrDefault();
    }

    public Uri? Category(Source source, string html, DateOnly first)
    {
        if (source.CategoryPath is not { } prefix) return null;
        using var page = Parse(html);
        const string marker = "event_listing_category-";
        var candidates = new List<(string Slug, string Title)>();
        foreach (var row in page.QuerySelectorAll(PublishedRow))
        {
            if (ProgrammeTime(row, source.Zone) is not { } times ||
                times.Day.DayNumber - first.DayNumber is < 0 or >= 30 ||
                row.QuerySelectorAll(".wpem-event-title h3") is not [var label] || Attendance.UnavailableIn(row)) continue;
            var title = Attendance.WordsIn(label);
            foreach (var tag in row.ClassList)
            {
                if (!tag.StartsWith(marker, StringComparison.Ordinal)) continue;
                var slug = tag[marker.Length..];
                if (slug.Length is < 4 or > 64 || !slug.Contains('-') ||
                    slug.Any(c => !char.IsAsciiLetterOrDigit(c) && c != '-')) continue;
                var words = slug.Replace('-', ' ');
                if (title.Length > words.Length && !char.IsLetterOrDigit(title[words.Length]) &&
                    title.StartsWith(words, StringComparison.OrdinalIgnoreCase)) candidates.Add((slug, title));
            }
        }
        var category = candidates.GroupBy(c => c.Slug)
            .Where(g => g.DistinctBy(c => c.Title, StringComparer.OrdinalIgnoreCase).Skip(1).Any())
            .OrderByDescending(g => g.Count()).ThenByDescending(g => g.Key.Length).FirstOrDefault();
        return category == null ? null : new Uri(source.Url, prefix + category.Key + "/");
    }

    private static CalendarLink[] ProgrammeLinks(Source source, IDocument page, Uri origin)
    {
        if (page.QuerySelectorAll("link[rel=canonical]") is not [var canonical] ||
            canonical.GetAttribute("href") != origin.AbsoluteUri)
            throw new InvalidDataException("Missing or mismatched programme calendar.");
        var links = new List<CalendarLink>();
        foreach (var (uri, _, anchor) in Links(page, origin, source.Url, source.DetailPath!))
        {
            if (uri.Query.Length > 0 || !anchor.ClassList.Contains("wpem-event-action-url") ||
                anchor.Closest(PublishedRow) is not { } row ||
                row.QuerySelectorAll(".wpem-event-title h3") is not [var label] ||
                row.QuerySelectorAll(".wpem-event-location-text") is not [var location] ||
                row.QuerySelectorAll(".wpem-event-ticket-type-text") is not [var ticket] ||
                ProgrammeTime(row, source.Zone) is not { } times || Attendance.UnavailableIn(row)) continue;
            var address = Attendance.WordsIn(location);
            var title = Attendance.WordsIn(label);
            var price = Attendance.WordsIn(ticket);
            if (!source.Venues.TryGetValue(address, out var place) || !Attendance.InPerson(title, address) ||
                title.Length is 0 or > 240 || price is not ("Free" or "Paid")) continue;
            links.Add(new(uri, times.Day, false)
            {
                Slot = new(title, times.Start, times.End, place.Name ?? address, price == "Free")
            });
        }
        return links.DistinctBy(l => l.Url.AbsolutePath.TrimEnd('/')).ToArray();
    }

    private static (DateOnly Day, DateTimeOffset Start, DateTimeOffset End)? ProgrammeTime(IElement row, string zone)
    {
        if (row.QuerySelectorAll(".wpem-event-date-time-text") is not [var slot] ||
            Attendance.WordsIn(slot).Split(" - ", StringSplitOptions.TrimEntries) is not [var begins, var ends] ||
            DisplayedTime(begins, zone) is not { } start || DisplayedTime(ends, zone) is not { } end ||
            end <= start || end - start > TimeSpan.FromDays(1)) return null;
        var local = TimeZoneInfo.ConvertTimeBySystemTimeZoneId(start, zone);
        return (DateOnly.FromDateTime(local.Date), start, end);
    }

    internal static DateTimeOffset? DisplayedTime(string value, string zone)
    {
        if (value.Split('@', StringSplitOptions.TrimEntries) is not [var day, var time] ||
            !TimeOnly.TryParseExact(time, ["hh:mm tt", "h:mm tt"], CultureInfo.InvariantCulture,
                DateTimeStyles.None, out var start)) return null;
        return Facts.ParseDate(day + "T" + start.ToString("HH:mm", CultureInfo.InvariantCulture), zone);
    }
}
