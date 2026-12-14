using AngleSharp.Html.Parser;
using Oggio.Application.Discovery;
using Oggio.Domain;

namespace Oggio.Infrastructure.Discovery;

// A calendar can publish many dated events inline or one per approved detail page.
public sealed partial class LocalSchemaAdapter(Catalog? catalog = null) : IPagedCalendar
{
    private readonly InterestMatcher? activities = catalog == null ? null :
        new(catalog.ActivityKeywords.Keys, catalog.ActivityKeywords, includeName: false);
    public string Format => "local-schema";

    public Uri Page(Source source, DateOnly first, string? cursor) =>
        cursor == null ? source.Url : new UriBuilder(source.Url) { Query = "page=" + cursor }.Uri;

    public string? NextCursor(string content, int page = 1)
    {
        if (page >= CalendarPass.SchemaPageLimit) return null;
        using var document = new HtmlParser().ParseDocument(content);
        if (CalendarIndex.Restricted(document)) return null;
        var next = (page + 1).ToString(System.Globalization.CultureInfo.InvariantCulture);
        return document.QuerySelectorAll("a[href]").Any(link =>
            link.GetAttribute("href")?.Split('#')[0] == "?page=" + next &&
            link.GetAttribute("rel")?.Contains("nofollow", StringComparison.OrdinalIgnoreCase) != true) ? next : null;
    }

    public IEnumerable<Listing> Parse(Source source, string content)
    {
        if (!content.Contains("</html>", StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException("Incomplete structured calendar.");
        using var page = new HtmlParser().ParseDocument(content);
        if (SchemaAdapter.NoIndex(page)) yield break;
        if (source.CategoryPath != null)
        {
            if (Programme(source, page) is { } item) yield return item;
            yield break;
        }
        foreach (var item in Events(source, page)) yield return item;
    }

    internal static IEnumerable<Listing> Events(Source source, AngleSharp.Dom.IDocument page)
    {
        foreach (var item in SchemaAdapter.Events(source, page, requireAudience: true))
        {
            if (!source.AcceptsLocation(item.Venue, item.Latitude, item.Longitude) ||
                new Uri(item.Url).Host != source.Url.Host ||
                source.DetailPath == null && item.Url == source.Url.AbsoluteUri) continue;
            yield return item with { Provider = source.Url.Host };
        }
    }
}
