using System.Globalization;
using System.Text.RegularExpressions;
using System.Xml;
using System.Xml.Linq;
using AngleSharp.Dom;
using AngleSharp.Html.Parser;
using Oggio.Application.Discovery;
using Oggio.Domain;

namespace Oggio.Infrastructure.Discovery;

// Some publishers syndicate a whole monthly guide in a single RSS item.
// Each heading owns its date, venue and description. No detail requests,
// attached links or dates inferred from the machine clock.
public sealed partial class RoundupAdapter(Catalog catalog) : IEventAdapter
{
    public string Format => "local-roundup";
    private readonly InterestMatcher interests = new(catalog.ActivityKeywords.Keys,
        catalog.ActivityKeywords, includeName: false);
    private static readonly XNamespace Content = "http://purl.org/rss/1.0/modules/content/";
    private static readonly XNamespace Atom = "http://www.w3.org/2005/Atom";

    public IEnumerable<Listing> Parse(Source source, string content)
    {
        using var reader = XmlReader.Create(new StringReader(content.Trim()),
            new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null });
        var rss = XDocument.Load(reader).Root;
        if (rss?.Name != "rss" || rss.Elements("channel").ToArray() is not [var channel] ||
            channel.Elements("link").ToArray() is not [var home] ||
            !Link(source, home.Value, out _) ||
            channel.Elements(Atom + "link").Where(e => (string?)e.Attribute("rel") == "self").ToArray()
                is not [var self] || (string?)self.Attribute("href") != source.Url.AbsoluteUri)
            throw new InvalidDataException("Unexpected calendar feed identity.");
        var parser = new HtmlParser();
        foreach (var item in channel.Elements("item"))
        {
            if (item.Elements("title").ToArray() is not [var title] || Attendance.Unavailable(title.Value) ||
                item.Elements("link").ToArray() is not [var link] || !Link(source, link.Value, out var page) ||
                page.AbsolutePath == "/" || page == source.Url ||
                item.Elements(Content + "encoded").ToArray() is not [var html] ||
                title.Value.Split('|', StringSplitOptions.TrimEntries) is not [_, var label] ||
                !DateOnly.TryParseExact(label, "MMMM yyyy", CultureInfo.InvariantCulture, DateTimeStyles.None, out var month))
                continue;
            using var doc = parser.ParseDocument(html.Value);
            foreach (var heading in doc.QuerySelectorAll("h3.wp-block-heading"))
                if (Entry(source, page, month, heading) is { } listing) yield return listing;
        }
    }

    private static bool Link(Source source, string text, out Uri link) =>
        Uri.TryCreate(text, UriKind.Absolute, out link!) && Facts.PublicLink(text) &&
        link.IdnHost == source.Url.IdnHost && link.Query.Length == 0 && link.Fragment.Length == 0;

    [GeneratedRegex(@"\b(?:family[- ]friendly|family outing|whole family|bringing the family|for families|kids[’']? (?:zone|corner|activities)|children[’']?s activities)\b",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Family();

    [GeneratedRegex(@"[$€£]|\b(?:fees?|paid|tickets?|charge|registration required|register in advance|not free|adults? only|donations? required|rescheduled)\b",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Restrictions();

    private static bool Suppressed(IElement node)
    {
        const string excluded = "[hidden], [aria-hidden=true], del, s, strike";
        return node.Closest(excluded) != null || node.QuerySelector(excluded) != null;
    }

    private Listing? Entry(Source source, Uri page, DateOnly month, IElement heading)
    {
        if (Suppressed(heading) || heading.NextElementSibling is not { LocalName: "p" } row || Suppressed(row) ||
            row.Children.ToArray() is not [{ LocalName: "strong" } emphasis] ||
            Attendance.WordsIn(row) != Attendance.WordsIn(emphasis) ||
            Attendance.WordsIn(row).Split('|', StringSplitOptions.TrimEntries) is not
                [var date, var range, var address, "Free admission" or "Free drop-in"] ||
            !source.Venues.ContainsKey(address) ||
            !DateOnly.TryParseExact($"{date} {month.Year:D4}", "dddd, MMMM d yyyy", CultureInfo.InvariantCulture,
                DateTimeStyles.None, out var day) || day.Month != month.Month ||
            WorkshopHours.Hours(range, entireField: true) is not { } hours)
            return null;

        var header = Attendance.WordsIn(heading);
        var fields = new List<string> { header, address };
        for (var node = row.NextElementSibling; node != null && node.LocalName is not ("h1" or "h2" or "h3" or "hr");
            node = node.NextElementSibling)
        {
            if (fields.Count >= 16 || node.LocalName != "p" || Suppressed(node) ||
                node.QuerySelector("strong, time") != null) return null;
            fields.Add(Attendance.WordsIn(node));
        }
        var evidence = string.Join(' ', fields);
        if (Attendance.Unavailable(evidence) || Attendance.AgeLimited(evidence) ||
            !Attendance.InPerson(evidence, address) || Restrictions().IsMatch(evidence) ||
            !Attendance.AllAges(evidence) && !Family().IsMatch(evidence)) return null;
        var name = header.Split(" · ", 2)[0];
        var topics = interests.InFields(fields.Skip(2));
        DateTimeOffset? At(TimeOnly t) => Facts.ParseDate(day.ToDateTime(t).ToString("s",
            CultureInfo.InvariantCulture), source.Zone);
        return Facts.Make(source, name, address, page.AbsoluteUri, At(hours.Open), At(hours.Close), price: 0)
            is { } result ? result with
            {
                Audience = Attendance.AllAges(evidence) ? "All ages" : "Families",
                Category = topics.Length == 0 ? null : string.Join(", ", topics)
            } : null;
    }
}
