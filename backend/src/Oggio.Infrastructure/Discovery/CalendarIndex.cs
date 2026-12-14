using System.Globalization;
using System.Text.RegularExpressions;
using AngleSharp.Dom;
using AngleSharp.Html.Parser;
using Oggio.Application.Discovery;

namespace Oggio.Infrastructure.Discovery;

// Every link is evaluated against its document's origin and its approved
// destination. An external guide cannot supply relative organiser links.
public sealed partial class CalendarIndex : ICalendarIndex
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

    private static IEnumerable<(Uri Url, string Slug, IElement Anchor)> Links(
        IDocument page, Uri origin, Uri destination, string prefix)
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
            if (slug.Length is 0 or > 180 || !slug.All(c => char.IsAsciiLetterOrDigit(c) || c == '-')) continue;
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
        using var page = Parse(html);
        var links = new List<CalendarLink>();
        var grid = origin == null && source.Format == "local-program" &&
            page.QuerySelector("section.post-listing__month") != null;
        foreach (var (uri, slug, anchor) in Links(page, origin ?? source.Url, source.Url, prefix))
        {
            if (source.DetailSuffixes is { Length: > 0 } suffixes && !suffixes.Any(s => slug.EndsWith(s, StringComparison.Ordinal))) continue;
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
            links.Add(new(uri, day, day != null && text.Length <= 2048 && Recurring().IsMatch(text)));
        }
        return links.DistinctBy(link => link.Url.AbsolutePath.TrimEnd('/')).ToArray();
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
