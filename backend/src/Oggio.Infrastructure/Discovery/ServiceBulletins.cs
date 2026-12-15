using System.Globalization;
using System.Xml;
using System.Xml.Linq;
using AngleSharp.Dom;
using Oggio.Application.Discovery;
using Oggio.Domain;
using static Oggio.Infrastructure.Discovery.Attendance;

namespace Oggio.Infrastructure.Discovery;

public sealed partial class LocalProgramAdapter
{
    // A rotating community RSS feed can announce changes to public services.
    // Only read a current item on the approved news path. Never request the
    // source documents, ticket links or other URLs cited by the article.
    public ServiceBulletin? Bulletin(ServiceNotice policy, string feed, DateTimeOffset now)
    {
        XElement? rss;
        try
        {
            using var reader = XmlReader.Create(new StringReader(feed.Trim()),
                new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null });
            rss = XDocument.Load(reader).Root;
        }
        catch (XmlException error) { throw new InvalidDataException("Invalid service feed.", error); }

        XNamespace atom = "http://www.w3.org/2005/Atom";
        if (rss?.Name != "rss" || rss.Elements("channel").ToArray() is not [var channel] ||
            channel.Elements(atom + "link").Where(l => (string?)l.Attribute("rel") == "self").ToArray()
                is not [var self] || (string?)self.Attribute("href") != policy.Url.AbsoluteUri)
            throw new InvalidDataException("Unexpected service feed.");
        var candidates = new List<ServiceBulletin>();
        foreach (var item in channel.Elements("item"))
        {
            if (item.Elements("title").ToArray() is not [var title] ||
                !title.Value.Contains(policy.Topic, StringComparison.OrdinalIgnoreCase) ||
                item.Elements("pubDate").ToArray() is not [var when] ||
                !DateTimeOffset.TryParseExact(when.Value, "r", Culture, DateTimeStyles.AssumeUniversal, out var at) ||
                at > now || now - at > TimeSpan.FromDays(62) ||
                item.Elements("link").ToArray() is not [var page] ||
                item.Elements("guid").ToArray() is not [var id] || (string?)id.Attribute("isPermaLink") != "true" ||
                id.Value != page.Value || !Facts.PublicLink(page.Value) || page.Value.Contains("..") ||
                page.Value.IndexOfAny(['%', '#', '\\', '?']) >= 0) continue;
            var url = new Uri(page.Value);
            if (url.IdnHost != policy.Url.IdnHost ||
                !url.AbsolutePath.StartsWith(policy.ArticlePath, StringComparison.Ordinal)) continue;
            var slug = url.AbsolutePath[policy.ArticlePath.Length..];
            if (slug.EndsWith('/')) slug = slug[..^1];
            if (slug.Length is > 0 and <= 180 && slug.All(c => char.IsAsciiLetterOrDigit(c) || c == '-'))
                candidates.Add(new(url, at));
        }
        var latest = candidates.OrderByDescending(c => c.Published).Take(2).ToArray();
        if (latest.Length == 2 && latest[0].Published == latest[1].Published)
            throw new InvalidDataException("Unclear service bulletin date.");
        return latest.FirstOrDefault();
    }

    private static bool CitesPublisher(Uri publisher, IElement anchor)
    {
        static string Host(Uri url) => url.IdnHost.StartsWith("www.", StringComparison.Ordinal)
            ? url.IdnHost[4..] : url.IdnHost;
        return Uri.TryCreate(anchor.GetAttribute("href"), UriKind.Absolute, out var target) &&
            Facts.PublicLink(target.AbsoluteUri) && target.AbsolutePath.Length > 1 && Host(target) == Host(publisher);
    }

    private static string[] Venues(Source source, string label)
    {
        var start = label.IndexOf(" (", StringComparison.Ordinal);
        var names = start > 0 && label.EndsWith(')') ? label[(start + 2)..^1] : label;
        var aliases = source.Notices!.VenueAliases;
        return [.. names.Split([", ", " and "], StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)
            .Select(name => aliases.GetValueOrDefault(name, name)).Where(source.Venues.ContainsKey).Distinct()];
    }

    public VenueClosure[] Closures(Source source, ServiceBulletin bulletin, string html)
    {
        using var doc = CalendarIndex.Canonical(html, bulletin.Url);
        if (source.Notices is not { Approved: true } policy ||
            doc.QuerySelectorAll("meta[property='article:published_time']") is not [var published] ||
            published.GetAttribute("content") is not { } stamp || Facts.ParseDate(stamp, source.Zone) != bulletin.Published ||
            doc.QuerySelectorAll("main article figure dl") is not [var table] ||
            table.Closest("[hidden], [aria-hidden=true], del") != null ||
            table.Closest("article") is not { } article || article.QuerySelectorAll("h1") is not [var title] ||
            !WordsIn(title).Contains(policy.Topic, StringComparison.OrdinalIgnoreCase) ||
            !article.QuerySelectorAll("time[datetime]").Any(t => t.GetAttribute("datetime") == stamp) ||
            !article.QuerySelectorAll("a[href]").Any(a => CitesPublisher(source.Url, a)) ||
            table.ParentElement?.QuerySelectorAll("figcaption") is not [var caption] ||
            !WordsIn(caption).Contains(policy.Topic, StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException("Cannot confirm service bulletin.");

        var date = DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeBySystemTimeZoneId(bulletin.Published, source.Zone).Date);
        if (!WordsIn(caption).EndsWith(date.ToString("MMMM d, yyyy", Culture), StringComparison.Ordinal))
            throw new InvalidDataException("Inconsistent service dates.");

        var covered = new HashSet<string>();
        var closures = new List<VenueClosure>();
        foreach (var term in table.QuerySelectorAll("dt"))
        {
            var names = Venues(source, WordsIn(term));
            if (names.Length == 0) continue;
            if (term.NextElementSibling is not { LocalName: "dd" } label ||
                term.Closest("[hidden], [aria-hidden=true], del") != null ||
                label.Closest("[hidden], [aria-hidden=true], del") != null)
                throw new InvalidDataException("Missing service schedule.");
            var periods = ClosureDates.Read(WordsIn(label), date, source.Zone);
            foreach (var name in names)
            {
                if (!covered.Add(name)) throw new InvalidDataException("Duplicate service schedule.");
                var venue = source.Venues[name].Name ?? name;
                foreach (var (from, until) in periods) closures.Add(new(venue, from, until));
            }
        }
        foreach (var paragraph in article.QuerySelectorAll("p"))
        {
            if (paragraph.Closest("[hidden], [aria-hidden=true], del") != null) continue;
            var text = WordsIn(paragraph);
            foreach (var name in covered)
                if (ClosureDates.Extended(text, name, date, source.Zone) is { } start)
                    closures.Add(new(source.Venues[name].Name ?? name, start, null));
        }
        return [.. closures.Distinct()];
    }
}
