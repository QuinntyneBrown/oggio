using System.Globalization;
using System.Text.RegularExpressions;
using AngleSharp.Dom;
using AngleSharp.Html.Parser;
using Oggio.Application.Discovery;

namespace Oggio.Infrastructure.Discovery;

// Every link is evaluated against its document's origin and its approved
// destination. An external guide cannot supply relative organiser links.
public sealed partial class CalendarIndex : ICalendarIndex, IVenueCalendarReader
{
    [GeneratedRegex(@"\A\?eventdate=\d{4}-\d\d-\d\dT\d\d(?::|%253A|%3A)\d\d(?::|%253A|%3A)\d\d&schedule=\d{1,10}\z")]
    private static partial Regex CitySession();

    [GeneratedRegex(@"\b(weekly|monthly|every|through|until|multi-day|dates?|recurring|series|weekends)\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Recurring();

    internal static bool Restricted(AngleSharp.Dom.IDocument page) => SchemaAdapter.NoIndex(page) ||
        page.QuerySelectorAll("meta").Any(m =>
            m.GetAttribute("name")?.Equals("robots", StringComparison.OrdinalIgnoreCase) == true &&
            (m.GetAttribute("content")?.Contains("nofollow", StringComparison.OrdinalIgnoreCase) == true ||
             m.GetAttribute("content")?.Trim().Equals("none", StringComparison.OrdinalIgnoreCase) == true));

    private static IDocument Parse(string html)
    {
        if (!html.Contains("</html>", StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException("Incomplete event index.");
        var page = new HtmlParser().ParseDocument(html);
        if (!Restricted(page)) return page;
        page.Dispose();
        throw new InvalidDataException("Restricted event index.");
    }

    internal static IDocument Canonical(string content, Uri expected, bool allowEmptyBase = false,
        bool allowRepeatedCanonical = false)
    {
        var page = Parse(content);
        var bases = page.QuerySelectorAll("base[href]");
        var links = page.QuerySelectorAll("link[rel=canonical]");
        if ((bases.Length == 0 || allowEmptyBase && bases is [var root] && root.GetAttribute("href") == "") &&
            (links.Length == 1 || allowRepeatedCanonical && links.Length == 2) &&
            links.All(link => link.GetAttribute("href") == expected.AbsoluteUri)) return page;
        page.Dispose();
        throw new InvalidDataException("Unexpected calendar page identity.");
    }

    internal static IEnumerable<(Uri Url, string Slug, IElement Anchor)> Links(
        IDocument page, Uri origin, Uri destination, string prefix, bool occurrences = false)
    {
        foreach (var anchor in page.QuerySelectorAll("a[href]"))
        {
            var href = anchor.GetAttribute("href")!;
            if (href.Length > 512 || href.Contains('\\') || href.Contains("..") || href.Contains('#') ||
                href.Split('?', 2)[0].Contains('%') ||
                anchor.GetAttribute("rel")?.Contains("nofollow", StringComparison.OrdinalIgnoreCase) == true ||
                !Uri.TryCreate(origin, href, out var uri) || !Facts.PublicLink(uri.AbsoluteUri) ||
                uri.IdnHost != destination.IdnHost || !uri.AbsolutePath.StartsWith(prefix, StringComparison.Ordinal) ||
                uri.AbsolutePath == destination.AbsolutePath) continue;
            var slug = uri.AbsolutePath[prefix.Length..];
            if (slug.EndsWith('/')) slug = slug[..^1];
            if (!(slug.Length is > 0 and <= 180 && slug.All(c => char.IsAsciiLetterOrDigit(c) || c == '-')) &&
                !(occurrences && AppointmentBoard.Occurrence(slug, out _))) continue;
            yield return (uri, slug, anchor);
        }
    }

    public Uri? Article(CalendarGuide guide, string html)
    {
        using var page = Parse(html);
        return Links(page, guide.Url, guide.Url, guide.ArticlePrefix).Select(x => x.Url)
            .FirstOrDefault(url => url.Query.Length == 0);
    }

    public CalendarLink[] Details(Source source, string html, Uri? origin = null)
    {
        if (source.DetailPath is not { } prefix) throw new InvalidDataException("Missing event scope.");
        if (source.Format == "local-accordion")
        {
            // Only visible featured cards. A menu or footer can keep links
            // to a previous season long after it leaves the programme.
            using var directory = Canonical(html, source.Url);
            const string excluded = "nav,header,footer,[hidden],[aria-hidden=true],template,del,s,strike";
            return Links(directory, source.Url, source.Url, prefix).Where(x =>
                x.Url.Query.Length == 0 && x.Anchor.Matches(".page-container section a.card-link") &&
                x.Anchor.Closest(excluded) == null && x.Anchor.QuerySelector(excluded) == null &&
                x.Anchor.QuerySelectorAll(".card-link_title") is [var label] &&
                Attendance.WordsIn(label).Length is > 0 and <= 240 && !Attendance.UnavailableIn(x.Anchor))
                .Select(x => new CalendarLink(x.Url, null, true))
                .DistinctBy(link => link.Url.AbsolutePath.TrimEnd('/')).ToArray();
        }
        using var page = Parse(html);
        if (source.CategoryPath != null) return ProgrammeLinks(source, page, origin ?? source.Url);
        if (origin == null && source.Format == "local-venue" &&
            page.QuerySelector("main .grid__blocks ul.list__blocks > li.block--event") != null)
            return VenueGrid(source, page, prefix);
        var links = new List<CalendarLink>();
        var grid = origin == null && source.Format == "local-program" &&
            page.QuerySelector("section.post-listing__month") != null;
        foreach (var (uri, slug, anchor) in Links(page, origin ?? source.Url, source.Url, prefix))
        {
            if (source.DetailSuffixes is { Length: > 0 } suffixes && !suffixes.Any(s => slug.EndsWith(s, StringComparison.Ordinal))) continue;
            if (source.EventMenu != null)
            {
                if (uri.Query.Length == 0 && uri != source.EventMenu && anchor.Closest("nav") != null &&
                    anchor.ParentElement is { LocalName: "li", ParentElement: { LocalName: "ul" } list } &&
                    list.ParentElement is { LocalName: "li", FirstElementChild: { LocalName: "a" } parent } &&
                    Uri.TryCreate(source.Url, parent.GetAttribute("href"), out var menu) &&
                    menu.AbsoluteUri == source.EventMenu.AbsoluteUri &&
                    parent.GetAttribute("rel")?.Contains("nofollow", StringComparison.OrdinalIgnoreCase) != true &&
                    Attendance.WordsIn(anchor) is { Length: > 2 and <= 240 } title && !Attendance.Unavailable(title))
                    links.Add(new(uri, null, false) { MenuTitle = title });
                continue;
            }
            if (source.DayCards != null)
            {
                if (uri.Query.Length == 0 && Card(anchor, source.Zone) is { } card)
                    links.Add(new(uri, null, false) { DateHint = card });
                continue;
            }
            if (grid)
            {
                if (uri.Query.Length == 0 && MonthEntry(uri, anchor, source.Zone) is { } entry)
                    links.Add(entry);
                continue;
            }
            DateOnly? day = null;
            if (uri.Query.Length > 0)
            {
                if (uri.Host != "www.mississauga.ca" || !CitySession().IsMatch(uri.Query) ||
                    !DateOnly.TryParseExact(uri.Query.AsSpan("?eventdate=".Length, 10), "yyyy-MM-dd",
                        CultureInfo.InvariantCulture, DateTimeStyles.None, out var date)) continue;
                day = date;
            }
            var text = (anchor.Closest("p,li") ?? anchor).TextContent;
            var series = day != null && text.Length <= 2048 && Recurring().IsMatch(text);
            if (origin != null && source.Guide is { Approved: true, VenueCalendar: { } venue } &&
                day is { } dateHint && text.Length <= 2048 && NamesVenue(text, venue.Venue) &&
                Attendance.WordsIn(anchor) is { Length: > 0 and <= 240 } name && !Attendance.Unavailable(name))
                links.Add(new Referral(uri, dateHint, series, name));
            else links.Add(new(uri, day, series));
        }
        return links.DistinctBy(link => link.Url.AbsolutePath.TrimEnd('/')).ToArray();
    }

    private static DatedCard? Card(IElement anchor, string zone)
    {
        if (anchor.ParentElement?.Matches("article.node--type-event.node--view-mode-card") != true ||
            anchor.QuerySelectorAll(".event-dates") is not [var dates] ||
            dates.QuerySelector(".event-end-date") != null ||
            dates.QuerySelectorAll(".event-start-date") is not [var start] ||
            start.QuerySelectorAll(".month") is not [var month] || start.QuerySelectorAll(".day") is not [var day] ||
            anchor.QuerySelectorAll("h3 .field--name-title") is not [var heading] ||
            !int.TryParse(day.TextContent.Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out var number) ||
            number is < 1 or > 31 || Attendance.UnavailableIn(anchor)) return null;
        var name = month.TextContent.Trim();
        var index = Array.FindIndex(CultureInfo.InvariantCulture.DateTimeFormat.AbbreviatedMonthNames,
            m => string.Equals(m, name, StringComparison.OrdinalIgnoreCase));
        var title = Attendance.WordsIn(heading);
        var trimmed = title.EndsWith("...", StringComparison.Ordinal) || title.EndsWith('…');
        if (trimmed) title = title.TrimEnd('.', '…').TrimEnd();
        if (index is < 0 or >= 12 || title.Length is 0 or > 240 || trimmed && title.Length < 12) return null;
        var free = anchor.QuerySelectorAll(".field--name-field-interests .field__item")
            .Any(item => Attendance.WordsIn(item).Equals("Free", StringComparison.OrdinalIgnoreCase));
        return new(index + 1, number, title, trimmed, zone, free);
    }

    private static CalendarLink? MonthEntry(Uri uri, IElement anchor, string zone)
    {
        if (!anchor.ClassList.Contains("post-listing__day-event") || Attendance.UnavailableIn(anchor) ||
            anchor.Closest(".post-listing__day") is not { } cell ||
            cell.Closest("section.post-listing__month")?.GetAttribute("aria-labelledby") is not { Length: 13 } month ||
            !month.StartsWith("month-", StringComparison.Ordinal) ||
            cell.QuerySelector(".post-listing__day-number")?.TextContent.Trim() is not { } number ||
            anchor.QuerySelector(".post-listing__day-time")?.TextContent.Trim() is not { } hour ||
            anchor.QuerySelector(".post-listing__day-title") is not { } label ||
            !DateOnly.TryParseExact(month[6..] + "-" + number, "yyyy-MM-d", CultureInfo.InvariantCulture,
                DateTimeStyles.None, out var day) ||
            !TimeOnly.TryParseExact(hour, "h:mm tt", CultureInfo.InvariantCulture, DateTimeStyles.None, out var time) ||
            Facts.ParseDate(day.ToDateTime(time).ToString("s", CultureInfo.InvariantCulture), zone) is not { } start)
            return null;
        var title = Attendance.WordsIn(label);
        return title.Length is > 0 and <= 240 ? new(uri, day, false) { Slot = new(title, start) } : null;
    }
}
