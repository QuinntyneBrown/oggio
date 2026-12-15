using System.Globalization;
using System.Text.RegularExpressions;
using System.Xml;
using System.Xml.Linq;
using AngleSharp.Dom;
using AngleSharp.Html.Parser;
using Oggio.Application.Discovery;
using Oggio.Domain;

namespace Oggio.Infrastructure.Discovery;

// A full-text RSS channel can mix single-session invitations with ordinary
// news. Never infer an outing from the post's publication date or its links.
public sealed partial class NewsAdapter(Catalog catalog) : IEventAdapter
{
    public string Format => "local-news";
    private readonly InterestMatcher activities = new(catalog.ActivityKeywords.Keys, catalog.ActivityKeywords, false);
    private readonly InterestMatcher invitations = new(catalog.Interests, catalog.Keywords, false);

    public IEnumerable<Listing> Parse(Source source, string content)
    {
        using var reader = XmlReader.Create(new StringReader(content.Trim()), new XmlReaderSettings
        {
            DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null, MaxCharactersInDocument = 4_000_000
        });
        var rss = XDocument.Load(reader).Root;
        var home = source.Url.GetLeftPart(UriPartial.Path).TrimEnd('/') + "/";
        if (rss?.Name != "rss" || (string?)rss.Attribute("version") != "2.0" ||
            rss.Elements("channel").ToArray() is not [var channel] ||
            channel.Elements("link").ToArray() is not [{ HasElements: false } index] || index.Value != home)
            throw new InvalidDataException("Unexpected news feed identity.");

        var parser = new HtmlParser();
        foreach (var posts in channel.Elements("item").GroupBy(item => (string?)item.Element("link")))
        {
            if (posts.ToArray() is not [var post] || posts.Key is not { } page ||
                post.Elements("link").ToArray() is not [{ HasElements: false }] ||
                !page.StartsWith(home, StringComparison.Ordinal) || !Facts.PublicLink(page) ||
                page[home.Length..] is not { Length: > 0 and <= 180 } slug ||
                !slug.All(c => char.IsLetterOrDigit(c) || c is '-' or '_') ||
                post.Elements("title").ToArray() is not [{ HasElements: false } title] ||
                Attendance.Unavailable(title.Value) || title.Value.Length > 240 || title.Value.Any(c => c is '<' or '>') ||
                post.Elements().Any(e => e.Name.LocalName is "content" or "encoded" &&
                    e.Name.NamespaceName != "http://www.rssboard.org/media-rss") ||
                post.Elements("description").ToArray() is not [{ HasElements: false } description] ||
                description.Value.Length > 128_000 || !description.Value.Contains('|')) continue;
            using var doc = parser.ParseDocument(description.Value);
            if (doc.Body != null && Invitation(source, title.Value, page, doc.Body) is { } item) yield return item;
        }
    }

    private const RegexOptions Options = RegexOptions.IgnoreCase | RegexOptions.CultureInvariant;

    [GeneratedRegex(@"\b(?:[A-Za-z]{3,9} \d{1,2},? \d{4}|\d{4}-\d\d-\d\d|\d{1,2}[/-]\d{1,2}|[0-9]{1,2}:\d\d|\d{1,2}\s*[ap]\.?m\b)", Options)]
    private static partial Regex OtherSchedule();

    [GeneratedRegex(@"^(?:Free admission[.!]\s*)?All ages(?: (?:are )?welcome)?[.!]?$", Options)]
    private static partial Regex OpenToAll();

    [GeneratedRegex(@"^Free admission(?:$|[.!](?:$|\s+))", Options)]
    private static partial Regex Free();

    [GeneratedRegex(@"[$€£]|\b(?:fees?|paid|per person|charge|no free|not free|donation required|members? only|invitation only|rescheduled|wait ?list|moved to|space is full|at capacity|venue changed|new location|no longer available|no children|not for children|not for all ages|registration has closed)\b", Options)]
    private static partial Regex Restrictions();

    [GeneratedRegex(@"^(?:please )?(?:bring|join|participate in|try|take part in|come and|we will|you can)\b", Options)]
    private static partial Regex Invite();

    [GeneratedRegex(@"^(?:[\p{L}\d' -]+ )?(?:room|hall|studio|auditorium|theatre|theater)(?: [\p{L}\d-]+)?$", Options)]
    private static partial Regex Room();

    private Listing? Invitation(Source source, string title, string page, IElement body)
    {
        if (body.QuerySelector("[hidden],[aria-hidden=true],[style],del,s,strike,template,script,style") != null ||
            body.QuerySelectorAll("p").Where(p => p.TextContent.Contains('|')).ToArray() is not [var row] ||
            row.NextElementSibling is not { LocalName: "p" } location ||
            Attendance.WordsIn(row).Split('|', StringSplitOptions.TrimEntries) is not [var date, var range] ||
            !DateOnly.TryParseExact(date, ["MMMM d, yyyy", "dddd, MMMM d, yyyy"], CultureInfo.InvariantCulture,
                DateTimeStyles.None, out var day) || WorkshopHours.Hours(range, true) is not { } hours) return null;
        var place = Attendance.WordsIn(location).Split(" — ", StringSplitOptions.TrimEntries);
        var venue = place[0];
        if (!source.Venues.ContainsKey(venue) || place.Length > 2 ||
            place.Length == 2 && !Room().IsMatch(place[1])) return null;

        row.Remove();
        var evidence = title + " " + Attendance.WordsIn(body);
        if (OtherSchedule().IsMatch(evidence) || Restrictions().IsMatch(evidence) ||
            Attendance.Unavailable(evidence) || !Attendance.Unrestricted(evidence) ||
            !Attendance.InPerson(evidence, venue)) return null;
        var lines = body.QuerySelectorAll("p").Select(Attendance.WordsIn).ToArray();
        if (!lines.Any(OpenToAll().IsMatch) || !lines.Any(Free().IsMatch) ||
            lines.Count(line => source.Venues.ContainsKey(line.Split(" — ", 2)[0])) != 1) return null;

        DateTimeOffset? At(TimeOnly time) => Facts.ParseDate(day.ToDateTime(time).ToString("s",
            CultureInfo.InvariantCulture), source.Zone);
        if (Facts.Make(source, title, venue, page, At(hours.Open), At(hours.Close), price: 0) is not { } item)
            return null;
        var topics = activities.InFields(lines).Union(invitations.InFields(lines.Where(line => Invite().IsMatch(line)))).ToArray();
        return item with
        {
            Audience = "All ages · check registration",
            Category = topics.Length == 0 ? null : string.Join(", ", topics)
        };
    }
}
