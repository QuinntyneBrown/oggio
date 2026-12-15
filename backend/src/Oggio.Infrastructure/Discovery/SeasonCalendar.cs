using System.Globalization;
using System.Text.RegularExpressions;
using AngleSharp.Dom;
using Oggio.Application.Discovery;
using Oggio.Domain;
using static Oggio.Infrastructure.Discovery.Attendance;

namespace Oggio.Infrastructure.Discovery;

// A theatre series can publish a schedule without the year or production
// title. A separate dated directory may fill in those two fields, never
// individual performances. No ticket or image requests.
public sealed partial class SeasonCalendar : ISeriesCalendar, ICombinedCalendar
{
    public string Format => "local-season";
    private sealed record Production(Uri Page, string Label, DateOnly First) : CalendarLink(Page, null, true);
    private const string Hidden = "template,[hidden],[aria-hidden=true],del,s,strike";
    private static readonly CultureInfo English = CultureInfo.InvariantCulture;
    private static bool Visible(IElement e) => e.Closest(Hidden) == null && e.QuerySelector(Hidden) == null;
    private static string Name(IElement e) => WordsIn(e).Replace('–', '-').Replace('—', '-');

    public IEnumerable<Listing> Parse(Source source, string content) => [];
    public IEnumerable<Listing> Sessions(Source detail, CalendarLink link, string content) => [];
    public bool MayNeedCompanion(CalendarLink link) => link is Production;

    public CalendarOverview Index(Source source, string content, DateOnly first)
    {
        using var page = CalendarIndex.Canonical(content, source.Url);
        if (source.Series is not { Priority: [var name], Companion.Approved: true } ||
            source.DetailPath is not { } path ||
            page.QuerySelectorAll("main section h6") is not [var heading] ||
            !Visible(heading) || heading.Closest("section") is not { } block ||
            WordsIn(heading) is not { Length: >= 4 and <= 80 } series ||
            block.QuerySelectorAll("h2,h3,h4,h5,p").Where(Visible).Select(WordsIn)
                .Count(s => s.Equals("for all ages", StringComparison.OrdinalIgnoreCase)) != 1 ||
            !Unrestricted(WordsIn(block)) || UnavailableIn(block)) return new([], []);

        // A collapsed navigation menu is only a pointer. The same page
        // must be linked from the body of the series and display its label.
        var links = CalendarIndex.Links(page, source.Url, source.Url, path)
            .Where(l => l.Url.Query.Length == 0).ToArray();
        var current = links.Where(l => l.Anchor.Closest("nav") != null &&
            Name(l.Anchor).Replace(' ', '-').Equals(name, StringComparison.OrdinalIgnoreCase))
            .Select(l => l.Url).Distinct().ToArray();
        if (current is not [var url] || !links.Any(l => l.Url == url && l.Anchor.Closest("main section") != null &&
            l.Anchor.Closest(Hidden) == null)) return new([], []);
        return new([], [new Production(url, series, first)]);
    }

    public async Task<Listing[]> Sessions(Source detail, CalendarLink link, string content, Func<Uri, Task<string>> read)
    {
        if (link is not Production production || production.Url != detail.Url ||
            detail.Series?.Companion is not { Approved: true } directory ||
            detail.BookingPath is not { } office || detail.Venues.Count != 1) return [];
        var (venue, location) = detail.Venues.Single();
        using var page = CalendarIndex.Canonical(content, detail.Url);
        if (location.Street == null || page.QuerySelectorAll("main section h6") is not [var label] ||
            !Visible(label) || WordsIn(label) != production.Label || label.Closest("section") is not { } show ||
            Ticket(page, show, detail.Url, office) is not { } ticket ||
            show.QuerySelectorAll("h2").ToArray() is not [var times, var hall, var address, ..] ||
            !Visible(times) || !Visible(hall) || !Visible(address) ||
            !WordsIn(hall).Equals(venue, StringComparison.OrdinalIgnoreCase) ||
            WordsIn(address).Split(", ", StringSplitOptions.TrimEntries) is not [var street, var city, ..] ||
            !SameStreet(street, location.Street) || city.Length < 2) return [];
        var schedule = WordsIn(times);
        if (schedule.Length is 0 or > 1024 || !Shows().IsMatch(schedule) || !Open(show, venue, schedule)) return [];

        using var guide = CalendarIndex.Canonical(await read(directory.Url), directory.Url);
        var candidates = CalendarIndex.Links(guide, directory.Url, directory.Url, directory.DetailPath)
            .Where(l => l.Url.Query.Length == 0 && Visible(l.Anchor))
            .Select(l => (l.Url, Title: Name(l.Anchor)))
            .Where(l => l.Title.Length <= 240 && l.Title.EndsWith(" " + production.Label, StringComparison.OrdinalIgnoreCase))
            .Distinct().ToArray();
        if (candidates is not [var candidate] || Unavailable(candidate.Title)) return [];

        using var article = CalendarIndex.Canonical(await read(candidate.Url), candidate.Url);
        if (article.QuerySelectorAll("h1") is not [var title] || !Visible(title) || Name(title) != candidate.Title ||
            article.QuerySelectorAll("section.event-content") is not [var body] ||
            Ticket(article, body, candidate.Url, office) != ticket ||
            body.QuerySelectorAll("p").ToArray() is not [var dates, var repeat, var place, ..] ||
            !Visible(dates) || !Visible(repeat) || !Visible(place) || Name(repeat) != candidate.Title ||
            !Open(body, venue, WordsIn(dates)) ||
            WordsIn(place).Split(", ", StringSplitOptions.TrimEntries) is not [var where, var road, var locality] ||
            where != "Location: " + venue || !SameStreet(road, street) || locality != city ||
            !Synopsis(show).Intersect(Synopsis(body), StringComparer.OrdinalIgnoreCase).Any() ||
            Name(dates).Split(" - ") is not [var begin, var finish] ||
            !DateOnly.TryParseExact(begin, "MMM d, yyyy", English, DateTimeStyles.None, out var first) ||
            !DateOnly.TryParseExact(finish, "MMM d, yyyy", English, DateTimeStyles.None, out var last) ||
            last.DayNumber - first.DayNumber is < 0 or > 62 || last < production.First ||
            first.DayNumber - production.First.DayNumber >= 30) return [];
        return Performances(detail, WordsIn(title), venue, schedule, first, last, directory);
    }

    // A second schedule or an exception in prose could contradict these
    // starts. Suppress the run until the new layout can be reviewed.
    [GeneratedRegex(@"\b(?:\d{1,2}(?::\d\d| ?[ap]\.?m)|(?:Jan|Feb|Mar|Apr|May|Jun|Jul|Aug|Sep|Oct|Nov|Dec)[a-z]* \d{1,2}(?:st|nd|rd|th)?\b|" +
        @"\d{4}[-/]\d{1,2}[-/]\d{1,2}|noon|midnight|rescheduled|moved to|new (?:time|date|location))", Compare)]
    private static partial Regex OtherSchedule();

    private static bool Open(IElement block, string venue, string schedule)
    {
        var evidence = WordsIn(block);
        var index = evidence.IndexOf(schedule, StringComparison.Ordinal);
        return index >= 0 && !OtherSchedule().IsMatch(evidence.Remove(index, schedule.Length)) &&
            !Unavailable(evidence) && !AgeLimited(evidence) && InPerson(evidence, venue);
    }

    private static Uri? Ticket(IDocument page, IElement block, Uri origin, Uri office) =>
        CalendarIndex.Links(page, origin, office, office.AbsolutePath).Where(l => block.Contains(l.Anchor) &&
            Visible(l.Anchor)).Select(l => l.Url).Distinct().ToArray() is [{ Query.Length: 0 } url] ? url : null;

    // The same box-office URL can be reused next season. Require a shared
    // paragraph of the synopsis too and discard the text after matching.
    private static IEnumerable<string> Synopsis(IElement block) =>
        block.QuerySelectorAll("p").Where(Visible).Select(Name).Where(s => s.Length is >= 96 and <= 1200);

    private static bool SameStreet(string a, string b) =>
        Street().Replace(a, " St").Equals(Street().Replace(b, " St"), StringComparison.OrdinalIgnoreCase);

    [GeneratedRegex(@" (?:Street|St\.?)\z", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Street();

    private const string Clock = @"(?:0?[1-9]|1[012]):[0-5]\d ?[ap]m";
    private const string Row = @"([a-z]+) (\d{1,2})(st|nd|rd|th)? @ (" + Clock + @"(?: & " + Clock + @"){0,5})";
    private const RegexOptions Compare = RegexOptions.IgnoreCase | RegexOptions.CultureInvariant;

    [GeneratedRegex(@"\A" + Row + @"(?: " + Row + @"){0,30}\z", Compare, 250)]
    private static partial Regex Shows();

    [GeneratedRegex(Row, Compare)]
    private static partial Regex Day();

    private static Listing[] Performances(Source detail, string title, string venue, string text,
        DateOnly first, DateOnly last, CompanionCalendar directory)
    {
        var rows = new List<Listing>();
        var days = Enumerable.Range(0, last.DayNumber - first.DayNumber + 1).Select(first.AddDays).ToArray();
        DateOnly? previous = null;
        foreach (Match match in Day().Matches(text))
        {
            var date = match.Groups[1].Value + " " + match.Groups[2].Value;
            if (days.Where(d => d.ToString("MMMM d", English).Equals(date, StringComparison.OrdinalIgnoreCase))
                .ToArray() is not [var day] || (previous == null ? first != day : previous >= day)) return [];
            var suffix = day.Day is 11 or 12 or 13 ? "th" :
                (day.Day % 10) switch { 1 => "st", 2 => "nd", 3 => "rd", _ => "th" };
            if (match.Groups[3].Success && !match.Groups[3].Value.Equals(suffix, StringComparison.OrdinalIgnoreCase)) return [];
            previous = day;
            foreach (var time in match.Groups[4].Value.Split(" & "))
            {
                if (!TimeOnly.TryParseExact(time.Replace(" ", ""), "h:mmtt", English, DateTimeStyles.None, out var clock) ||
                    Facts.ParseDate(day.ToString("yyyy-MM-dd", English) + "T" + clock.ToString("HH:mm", English),
                        detail.Zone) is not { } start || rows.Count > 0 && start <= rows[^1].Start ||
                    Facts.Make(detail, title, venue, null, start, Facts.NextMidnight(start, detail.Zone),
                        unknownEnd: true) is not { } item) return [];
                rows.Add(item with { Audience = "All ages", Category = "Theatre",
                    Provider = detail.Url.Host + " / " + directory.Url.Host });
            }
        }
        return previous == last ? rows.ToArray() : [];
    }
}
