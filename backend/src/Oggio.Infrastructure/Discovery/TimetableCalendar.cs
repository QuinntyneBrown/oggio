using System.Globalization;
using System.Text.RegularExpressions;
using AngleSharp.Dom;
using AngleSharp.Html.Parser;
using Oggio.Application.Discovery;
using Oggio.Domain;
using static Oggio.Infrastructure.Discovery.Attendance;

namespace Oggio.Infrastructure.Discovery;

// A weekly board gives the first start and year. The linked timetable can
// split that day into several different, individually labelled performances.
public sealed partial class TimetableCalendar(Catalog catalog) : ISeriesCalendar
{
    public string Format => "local-timetable";
    private static readonly CultureInfo English = CultureInfo.InvariantCulture;
    private readonly InterestMatcher topics = new(catalog.Interests.Concat(catalog.SearchKeywords.Keys).Distinct(),
        catalog.Keywords);
    private readonly InterestMatcher extra = new(catalog.SearchKeywords.Keys, catalog.SearchKeywords);

    private sealed record DayStart(DateOnly Date, TimeOnly Time);
    private sealed record Programme(Uri Page, string Title, DayStart[] Days)
        : CalendarLink(Page, Days[0].Date, true)
    {
        public override bool PublishesSchedule() => true;
        public override bool CanPauseEmpty(DateTimeOffset localCutoff) =>
            Days.All(d => d.Date > DateOnly.FromDateTime(localCutoff.Date));
    }

    public IEnumerable<Listing> Parse(Source source, string content) =>
        throw new InvalidDataException("Timetables require a dated index.");

    private static IDocument Page(string html)
    {
        if (!html.Contains("</html>", StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException("Incomplete timetable.");
        return new HtmlParser().ParseDocument(html);
    }

    private static bool Public(Source source, IDocument page) =>
        !CalendarIndex.Restricted(page) && page.QuerySelectorAll("link[rel=canonical]") is [var canonical] &&
        canonical.GetAttribute("href") == source.Url.AbsoluteUri;

    public CalendarOverview Index(Source source, string content, DateOnly first)
    {
        using var page = Page(content);
        if (!Public(source, page) || source.DetailPath == null || source.Series is not { } policy)
            throw new InvalidDataException("Missing timetable scope.");
        var cards = new List<(Uri Page, string Title, DayStart When, int Rank)>();
        var dated = false;
        foreach (var (url, _, anchor) in CalendarIndex.Links(page, source.Url, source.Url, source.DetailPath))
        {
            if (url.Query.Length != 0 || !anchor.ClassList.Contains("col") ||
                anchor.Closest(".wo-event") is not { } row ||
                anchor.QuerySelector(".date-copy")?.Children is not [var stamp, var heading, ..] ||
                !DateTime.TryParseExact(WordsIn(stamp), "ddd, MMM d, yyyy • h:mmtt", English,
                    DateTimeStyles.AllowWhiteSpaces, out var start)) continue;
            var date = DateOnly.FromDateTime(start);
            var title = WordsIn(heading);
            if (date.DayNumber - first.DayNumber is < 0 or >= 30 || title.Length is < 1 or > 240) continue;
            var tags = row.QuerySelectorAll(".term-tags > div").Select(WordsIn).ToHashSet(StringComparer.OrdinalIgnoreCase);
            if (tags.Count == 0) continue;
            dated = true;
            var rank = Array.FindIndex(policy.Priority, tags.Contains);
            if (rank < 0 || row.QuerySelectorAll(".price-note") is not [var fee] || WordsIn(fee) != "FREE" ||
                UnavailableIn(row) || AgeLimited(title)) continue;
            cards.Add((url, title, new(date, TimeOnly.FromDateTime(start)), rank));
        }
        var runs = cards.GroupBy(c => c.Page).Where(g => g.Select(c => c.Title).Distinct().Count() == 1)
            .OrderBy(g => g.Min(c => c.Rank)).ThenBy(g => g.Min(c => c.When.Date))
            .Select(g => new Programme(g.Key, g.First().Title,
                g.Select(c => c.When).Distinct().OrderBy(c => c.Date).ThenBy(c => c.Time).ToArray()));
        return new([], [.. runs]) { ConfirmedEmpty = dated && cards.Count == 0 };
    }

    [GeneratedRegex(@"\b(?:intergenerational|families welcome|family[ -]friendly|for the whole family)\b",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex FamilyAudience();

    [GeneratedRegex(@"\b(?:not (?:suitable |intended )?(?:for )?(?:all ages|families|children|family)|" +
        @"no (?:children|kids)|admission fee|tickets required for|\d{1,2} and under)\b|\$\s*\d",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Restrictions();

    public IEnumerable<Listing> Sessions(Source detail, CalendarLink link, string content)
    {
        using var page = Page(content);
        if (!Public(detail, page) || link is not Programme run || run.Page != detail.Url ||
            page.QuerySelectorAll("body > header h1") is not [var heading] || WordsIn(heading) != run.Title ||
            heading.PreviousElementSibling is not { LocalName: "p" } stamp ||
            page.QuerySelectorAll("#venue > .pt-2") is not [var place] ||
            page.QuerySelectorAll("#about") is not [var about] ||
            page.QuerySelectorAll("#datetime .leftcol") is not [var times] ||
            !detail.Venues.ContainsKey(WordsIn(place)) ||
            !WordsIn(times).Contains("Free admission No tickets required", StringComparison.OrdinalIgnoreCase)) return [];
        var text = string.Join(" ", WordsIn(heading.ParentElement!), WordsIn(about), WordsIn(times));
        if (Unavailable(text) || AgeLimited(text) || Restrictions().IsMatch(text) || !InPerson(text, WordsIn(place)) ||
            !AllAges(text) && !FamilyAudience().IsMatch(text)) return [];
        var header = WordsIn(stamp).Split('↑', StringSplitOptions.TrimEntries);
        var last = header.FirstOrDefault(v => DateOnly.TryParseExact(v, "ddd, MMM d, yyyy", English,
            DateTimeStyles.None, out _));
        if (!DateOnly.TryParseExact(last, "ddd, MMM d, yyyy", English, DateTimeStyles.None, out var end) ||
            run.Days.Any(day => day.Date > end || end.DayNumber - day.Date.DayNumber > 45) ||
            header[0] != "On Now" && run.Days.Any(day => day.Date != end)) return [];
        return Times(detail, run, times, WordsIn(place));
    }

    private Listing[] Times(Source detail, Programme run, IElement times, string venue)
    {
        var notes = new Dictionary<string, string>();
        foreach (var note in times.QuerySelectorAll("div.text-end > sup"))
        {
            if (note.ParentElement!.ClassList.Contains("col-auto")) continue;
            var text = WordsIn(note.ParentElement);
            if (!notes.TryAdd(WordsIn(note), text)) return [];
        }
        var byDay = run.Days.GroupBy(d => d.Date)
            .ToDictionary(g => g.Key.ToString("ddd, MMMM d", English), g => g.ToArray());
        DayStart[]? day = null;
        var result = new List<Listing>();
        var observed = new HashSet<DayStart>();
        foreach (var row in times.Children.Where(x => x.ClassList.Contains("row")))
        {
            if (row.Children is not [var date, var hours] || !hours.ClassList.Contains("text-end"))
            {
                day = null;
                continue;
            }
            var label = WordsIn(date);
            if (label.Length > 0) byDay.TryGetValue(label, out day);
            if (day == null || row.ClassList.Contains("d-none") || hours.ClassList.Contains("d-none")) continue;
            var cell = (IElement)hours.Clone(true);
            var refs = cell.QuerySelectorAll("sup");
            var value = "";
            if (refs.Length > 0)
            {
                if (refs is not [var id] || !notes.TryGetValue(WordsIn(id), out value)) return [];
                id.Remove();
            }
            if (WordsIn(cell).Split('↑', StringSplitOptions.TrimEntries) is not [var from, var to] ||
                !TimeOnly.TryParseExact(from, "h:mmtt", English, DateTimeStyles.None, out var begins) ||
                !TimeOnly.TryParseExact(to, "h:mmtt", English, DateTimeStyles.None, out var ends) || begins >= ends) return [];
            var dateKey = day[0].Date;
            DateTimeOffset? At(TimeOnly time) => Facts.ParseDate(dateKey.ToDateTime(time).ToString("s", English), detail.Zone);
            if (Facts.Make(detail, run.Title, venue, null, At(begins), At(ends), price: 0) is not { } item ||
                !observed.Add(new(dateKey, begins)) || begins < day[0].Time ||
                result.Count > 0 && item.Start < result[^1].End) return [];
            var labels = topics.InFields([value]).Union(extra.InFields([value]));
            result.Add(item with { Provider = detail.Url.Host, Audience = "Family programme · no tickets required",
                Category = string.Join(", ", labels) });
        }
        return run.Days.All(observed.Contains) ? [.. result] : [];
    }
}
