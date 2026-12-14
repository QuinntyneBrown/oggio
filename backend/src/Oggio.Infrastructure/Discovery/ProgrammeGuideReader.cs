using System.Text.RegularExpressions;
using AngleSharp.Dom;
using AngleSharp.Html.Parser;
using Oggio.Application.Discovery;
using static Oggio.Infrastructure.Discovery.Attendance;

namespace Oggio.Infrastructure.Discovery;

public sealed partial class LocalVenueAdapter
{
    public bool NeedsSchedule(CalendarLink link) =>
        link is Run run && run.Card.Has("classes-and-workshops");

    private static IDocument GuidePage(string content)
    {
        if (!content.Contains("</html>", StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException("Incomplete guide.");
        var page = new HtmlParser().ParseDocument(content);
        if (!CalendarIndex.Restricted(page) && page.QuerySelector("base[href]") == null) return page;
        page.Dispose();
        throw new InvalidDataException("Unsupported guide.");
    }

    public Uri? Article(ProgrammeGuide policy, string index)
    {
        using var page = GuidePage(index);
        var path = policy.Url.AbsolutePath.TrimEnd('/') + "/";
        var candidates = CalendarIndex.Links(page, policy.Url, policy.Url, path)
            .Where(a => a.Url.Query.Length == 0 && a.Slug.Length is > 0 and <= 160 &&
                a.Slug.All(c => char.IsAsciiLetterOrDigit(c) || c == '-') &&
                a.Slug.Split('-').Contains(policy.Topic, StringComparer.OrdinalIgnoreCase) &&
                SameHeadline(a.Url, a.Anchor))
            .Select(a => a.Url).Distinct().Take(2).ToArray();
        return candidates is [var url] ? url : null;
    }

    private static bool SameHeadline(Uri url, IElement element) => string.Equals(
        string.Join('-', HeadlineWords(WordsIn(element))), url.Segments[^1], StringComparison.OrdinalIgnoreCase);

    public CalendarLink[] Confirm(Source source, CalendarLink[] links, Uri article, string content)
    {
        if (source.Series?.Schedule is not { Approved: true } guide || article.IdnHost != guide.Url.IdnHost)
            throw new InvalidDataException("Unreviewed guide.");
        using var page = GuidePage(content);
        if (page.QuerySelectorAll("h1") is not [var heading] || !SameHeadline(article, heading))
            throw new InvalidDataException("Wrong programme guide.");
        var hints = page.QuerySelectorAll("li.item").Select(row => Schedule(row, guide))
            .OfType<GuideEntry>().Take(512).ToArray();
        return links.Select(link =>
        {
            if (!NeedsSchedule(link) || link is not Run run || run.Card.End is not { } through) return link;
            var matching = hints.Where(h => h.Start == run.Card.Start && h.Venue == run.Card.Venue &&
                SameSubject(h.Title, run.Card.Title)).Take(2).ToArray();
            if (matching is not [var hint]) return link;
            var starts = ListedStarts.Read(hint.Dates, hint.Hours, hint.Start, through, source.Zone);
            return starts.Length > 0 ? run with { Times = starts } : link;
        }).ToArray();
    }

    private sealed record GuideEntry(string Title, string Venue, DateTimeOffset Start, string Dates, string Hours);

    private static GuideEntry? Schedule(IElement row, ProgrammeGuide guide)
    {
        if (row.QuerySelectorAll(".field-heading h3") is not [var heading] ||
            row.QuerySelectorAll(".field-content") is not [var body] || UnavailableIn(row) ||
            body.Children is not [var address, var label, var list, ..] ||
            address.LocalName != "p" || !WordsIn(label).EndsWith("dates and times:", StringComparison.OrdinalIgnoreCase) ||
            list.LocalName != "ul" || list.Children is not [var dates, var hours] ||
            dates.LocalName != "li" || hours.LocalName != "li") return null;
        var keys = body.QuerySelectorAll("a[href]").Where(a =>
            !(a.GetAttribute("rel") ?? "").Contains("nofollow", StringComparison.OrdinalIgnoreCase))
            .Select(a => Uri.TryCreate(a.GetAttribute("href"), UriKind.Absolute, out var url) ? url : null)
            .OfType<Uri>().Where(url => url.Fragment.Length == 0 &&
                url.GetLeftPart(UriPartial.Path) == guide.Calendar.AbsoluteUri).ToArray();
        if (keys is not [var key] || key.Query.Length > 768 || KeyFields().Match(key.Query) is not { Success: true } fields ||
            !Guid.TryParseExact(fields.Groups[1].Value, "D", out var id) || id == Guid.Empty ||
            !DateTimeOffset.TryParseExact(Uri.UnescapeDataString(fields.Groups[3].Value), "yyyy-MM-ddTHH:mm:sszzz",
                System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out var start)) return null;
        var title = Uri.UnescapeDataString(fields.Groups[2].Value);
        if (WordsIn(heading).Split(" – ")[0] != title || title.Length > 240) return null;
        return new(title, WordsIn(address).Split(',')[0].Trim(), start, WordsIn(dates), WordsIn(hours));
    }

    // A guide can put the venue first and the activity last. Require the full
    // vocabulary of both headings after removing programme grouping labels.
    private static bool SameSubject(string guide, string title)
    {
        static string[] Tokens(string name) => HeadlineWords(name.ToUpperInvariant())
            .Where(w => w is not ("SERIES" or "SEASON")).Order(StringComparer.Ordinal).ToArray();
        var words = Tokens(guide);
        return words.Length >= 4 && words.SequenceEqual(Tokens(title));
    }

    private static IEnumerable<string> HeadlineWords(string value) =>
        HeadlineBreak().Split(value).Where(w => w.Length > 0);

    [GeneratedRegex(@"[^\p{L}\p{N}]+")]
    private static partial Regex HeadlineBreak();

    [GeneratedRegex(@"^\?event_id=([a-fA-F0-9-]{36})&event_name=([^&]+)&calendar_date=([^&]+)\z")]
    private static partial Regex KeyFields();
}
