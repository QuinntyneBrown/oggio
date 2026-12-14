using System.Text.RegularExpressions;
using AngleSharp.Html.Parser;
using Oggio.Application.Discovery;

namespace Oggio.Infrastructure.Discovery;

// Read one reviewed calendar, never recursively follow navigation or ticket links.
public sealed partial class CalendarIndex : ICalendarIndex
{
    [GeneratedRegex(@"\A\?eventdate=\d{4}-\d\d-\d\dT\d\d(?::|%253A|%3A)\d\d(?::|%253A|%3A)\d\d&schedule=\d{1,10}\z")]
    private static partial Regex CitySession();

    internal static bool Restricted(AngleSharp.Dom.IDocument page) => SchemaAdapter.NoIndex(page) ||
        page.QuerySelectorAll("meta").Any(m =>
            m.GetAttribute("name")?.Equals("robots", StringComparison.OrdinalIgnoreCase) == true &&
            (m.GetAttribute("content")?.Contains("nofollow", StringComparison.OrdinalIgnoreCase) == true ||
             m.GetAttribute("content")?.Trim().Equals("none", StringComparison.OrdinalIgnoreCase) == true));

    public Uri[] Details(Source source, string html)
    {
        if (source.DetailPath is not { } prefix || !html.Contains("</html>", StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException("Incomplete event index.");
        using var page = new HtmlParser().ParseDocument(html);
        if (Restricted(page))
            throw new InvalidDataException("Restricted event index.");

        var links = new List<Uri>();
        foreach (var anchor in page.QuerySelectorAll("a[href]"))
        {
            var href = anchor.GetAttribute("href")!;
            if (href.Length > 512 || href.Contains('\\') || href.Contains("..") || href.Contains('#') ||
                anchor.GetAttribute("rel")?.Contains("nofollow", StringComparison.OrdinalIgnoreCase) == true ||
                !Uri.TryCreate(source.Url, href, out var uri) || !Facts.PublicLink(uri.AbsoluteUri) ||
                uri.IdnHost != source.Url.IdnHost || !uri.AbsolutePath.StartsWith(prefix, StringComparison.Ordinal) ||
                uri.AbsolutePath == source.Url.AbsolutePath || uri.Query.Length > 0 &&
                !(uri.Host == "www.mississauga.ca" && CitySession().IsMatch(uri.Query))) continue;
            var slug = uri.AbsolutePath[prefix.Length..].TrimEnd('/');
            if (slug.Length is 0 or > 180 || !slug.All(c => char.IsAsciiLetterOrDigit(c) || c == '-')) continue;
            if (source.DetailSuffixes is { Length: > 0 } suffixes && !suffixes.Any(s => slug.EndsWith(s, StringComparison.Ordinal))) continue;
            links.Add(uri);
        }
        return links.DistinctBy(link => link.AbsolutePath.TrimEnd('/')).ToArray();
    }
}
