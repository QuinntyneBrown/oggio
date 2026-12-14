using System.Globalization;
using System.Text.RegularExpressions;
using AngleSharp.Dom;
using AngleSharp.Html.Parser;
using Oggio.Application.Discovery;
using Oggio.Domain;
using static Oggio.Infrastructure.Discovery.Attendance;

namespace Oggio.Infrastructure.Discovery;

// Public iMIS lists link through a redirector. Only read the reviewed display
// endpoint on the same origin, using the two keys from a dated calendar card.
// Never submit a form or follow sign-in, checkout or redirect links.
public sealed partial class RegistrationCalendar(Catalog catalog) : ISeriesCalendar
{
    public string Format => "local-imis";
    private static readonly CultureInfo English = CultureInfo.InvariantCulture;
    private readonly InterestMatcher activities = new(catalog.ActivityKeywords.Keys,
        catalog.ActivityKeywords, includeName: false);

    private sealed record Appointment(Uri Page, string Title, DateOnly Date, Uri Canonical)
        : CalendarLink(Page, Date, false);

    public IEnumerable<Listing> Parse(Source source, string content) =>
        throw new InvalidDataException("A registration page requires a dated calendar entry.");

    private static IDocument PublicPage(string html, Uri canonical)
    {
        if (!html.Contains("</html>", StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException("Incomplete calendar.");
        var page = new HtmlParser().ParseDocument(html);
        if (!CalendarIndex.Restricted(page) && page.QuerySelector("base[href]") == null &&
            page.QuerySelectorAll("link[rel=canonical]") is [var link] &&
            link.GetAttribute("href") == canonical.AbsoluteUri) return page;
        page.Dispose();
        throw new InvalidDataException("Unconfirmed registration calendar.");
    }

    public CalendarOverview Index(Source source, string content, DateOnly first)
    {
        if (source.Series is not { } policy || source.DetailPath == null)
            throw new InvalidDataException("Missing registration calendar policy.");
        using var page = PublicPage(content, source.Url);
        var cards = new List<Appointment>();
        var blocked = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var dated = false;
        string? site = null;
        foreach (var row in page.QuerySelectorAll(".SearchResultSummary"))
        {
            if (row.QuerySelectorAll(".ListItemTitle a[href]") is not [var anchor] ||
                !Uri.TryCreate(source.Url, anchor.GetAttribute("href"), out var target) ||
                !RegistrationLink.Read(target, out var key) || target.IdnHost != source.Url.IdnHost ||
                target.AbsolutePath != "/Event.aspx") continue;
            var tenant = target.Query[(target.Query.IndexOf('&') + 1)..];
            site ??= tenant;
            if (site != tenant) throw new InvalidDataException("Inconsistent registration sites.");
            var title = WordsIn(anchor);
            if (row.QuerySelectorAll(".Description [id$=AbstractLabel]") is not [var date] ||
                !DateOnly.TryParseExact(WordsIn(date), "'When:' MMMM d, yyyy", English,
                    DateTimeStyles.AllowWhiteSpaces, out var day))
            {
                blocked.Add(key);
                continue;
            }
            dated = true;
            if (day.DayNumber - first.DayNumber is < 0 or >= 30 || title.Length is < 1 or > 240 ||
                anchor.Closest("[hidden],[aria-hidden=true],template") != null ||
                (anchor.GetAttribute("rel") ?? "").Contains("nofollow", StringComparison.OrdinalIgnoreCase) ||
                UnavailableIn(row) || AdultOnly(title) || !InPerson(title, "Calendar"))
            {
                blocked.Add(key);
                continue;
            }
            var url = new Uri(source.Url, source.DetailPath + RegistrationLink.Page + target.Query);
            var canonical = new Uri(source.Url, RegistrationLink.Page + "?EventKey=" + key);
            cards.Add(new(url, title, day, canonical));
        }
        if (!dated) throw new InvalidDataException("Missing dated public calendar.");

        int Rank(Appointment card)
        {
            var words = Headline().Split(card.Title);
            var index = Array.FindIndex(policy.Priority, x => words.Contains(x, StringComparer.OrdinalIgnoreCase));
            return index < 0 ? policy.Priority.Length : index;
        }
        var eligible = cards.Where(card => RegistrationLink.Read(card.Url, out var key) && !blocked.Contains(key))
            .GroupBy(card => card.Url.Query, StringComparer.OrdinalIgnoreCase)
            .Where(group => group.Count() == 1).Select(group => group.Single())
            .OrderBy(card => card.Date.DayNumber - first.DayNumber >= 14)
            .ThenBy(Rank).ThenBy(card => card.Date).ThenBy(card => card.Url.Query, StringComparer.Ordinal);
        return new([], [.. eligible]) { ConfirmedEmpty = true };
    }

    [GeneratedRegex(@"[^\p{L}\p{N}]+")]
    private static partial Regex Headline();
}
