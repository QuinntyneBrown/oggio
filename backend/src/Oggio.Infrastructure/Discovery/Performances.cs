using System.Globalization;
using System.Text.RegularExpressions;
using AngleSharp.Dom;
using Oggio.Application.Discovery;
using Oggio.Domain;

namespace Oggio.Infrastructure.Discovery;

public sealed partial class LocalProgramAdapter
{
    [GeneratedRegex(@"^(?:The )?(?<year>\d{4}) season$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex SeasonYear();

    [GeneratedRegex(@"^(?<month>[A-Za-z]+) (?<from>\d{1,2})(?:\s*[-–—]\s*(?<to>\d{1,2}))?, (?<year>\d{4}) ",
        RegexOptions.CultureInvariant)]
    private static partial Regex RunDates();

    [GeneratedRegex(@"^(?<at>\d{1,2}:\d{2} [ap]m) (?:performance|show|matinee)$",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Curtain();

    [GeneratedRegex(@"\b(?:sold out in (?<year>\d{4})|(?:in|during) (?:[a-z]+ )?(?<year>\d{4})\b" +
        @"(?:,\s*|\s+)(?:(?:and|its|the|all|first|last|two|three|four|five|\d+) ){0,6}performances? sold out)\b",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex HistoricalSales();

    [GeneratedRegex(@"(?<!\d)\d{2}-\d{2}-\d{4}(?=/event/)", RegexOptions.CultureInvariant)]
    private static partial Regex TicketDate();

    private Listing[] Performances(Source source, IDocument page)
    {
        if (CalendarIndex.Restricted(page) || page.QuerySelectorAll("main") is not [var main] ||
            page.QuerySelectorAll("link[rel=canonical]") is not [var canonical] ||
            !Uri.TryCreate(canonical.GetAttribute("href"), UriKind.Absolute, out var current) || current != source.Url ||
            main.QuerySelectorAll("h1") is not [var name] || name.Closest("section") is not { } banner) return [];
        var info = banner.QuerySelectorAll("p").Select(Attendance.WordsIn)
            .Where(p => RunDates().IsMatch(p)).Take(2).ToArray();
        if (info is not [var dates]) return [];
        var range = RunDates().Match(dates);
        var venue = dates[range.Length..].Split(',')[0].Trim();
        var year = range.Groups["year"].Value;
        var month = range.Groups["month"].Value;
        var first = range.Groups["from"].Value;
        var last = range.Groups["to"].Success ? range.Groups["to"].Value : first;
        if (!source.Venues.ContainsKey(venue) ||
            !DateOnly.TryParseExact($"{month} {first}, {year}", "MMMM d, yyyy", Culture, DateTimeStyles.None, out var from) ||
            !DateOnly.TryParseExact($"{month} {last}, {year}", "MMMM d, yyyy", Culture, DateTimeStyles.None, out var to) ||
            to < from) return [];
        var blocks = main.QuerySelectorAll("section h2").Where(h =>
            SeasonYear().Match(Attendance.WordsIn(h)).Groups["year"].Value == year).ToArray();
        if (blocks is not [var label] || label.Closest("section") is not { } run ||
            !run.QuerySelectorAll("p").Any(p => Attendance.WordsIn(p).Split(',')[0].Trim() == venue)) return [];
        var audience = main.QuerySelectorAll("li").Select(Attendance.WordsIn)
            .Where(line => line.StartsWith("Who it is for", StringComparison.OrdinalIgnoreCase) ||
                line.StartsWith("Audience", StringComparison.OrdinalIgnoreCase)).ToArray();
        var title = Attendance.WordsIn(name);
        if (audience is not [var policy] || !(FamilyVisit().IsMatch(policy) || Attendance.AllAges(policy))) return [];
        var evidence = Attendance.WordsIn(banner) + " " + Attendance.WordsIn(run) + " " + policy;
        var status = HistoricalSales().Replace(Attendance.WordsIn(main), m =>
            int.Parse(m.Groups["year"].Value, Culture) < from.Year ? "" : m.Value);
        if (Attendance.Unavailable(status) || Attendance.Unavailable(evidence) || Attendance.AgeLimited(evidence) ||
            !Attendance.InPerson(evidence, venue) || Attendance.Unavailable(title)) return [];
        var result = new List<Listing>();
        var starts = new HashSet<DateTimeOffset>();
        var tickets = new HashSet<string>(StringComparer.Ordinal);
        foreach (var line in run.QuerySelectorAll("p").Where(p => Curtain().IsMatch(Attendance.WordsIn(p))))
        {
            // Walk only to the nearest group containing this performance.
            var row = line.ParentElement;
            while (row != null && row != run && row.QuerySelector("h3") == null) row = row.ParentElement;
            if (row == null || row.QuerySelectorAll("h3") is not [var day] ||
                row.QuerySelectorAll("a[href]") is not [var button] ||
                button.GetAttribute("href") is not { } href || !Facts.PublicLink(href) || !tickets.Add(href) ||
                !Attendance.WordsIn(button).Contains("ticket", StringComparison.OrdinalIgnoreCase) ||
                !DateOnly.TryParseExact(Attendance.WordsIn(day) + ", " + year,
                    ["ddd, MMMM d, yyyy", "dddd, MMMM d, yyyy", "ddd, MMM d, yyyy", "dddd, MMM d, yyyy"],
                    Culture, DateTimeStyles.None, out var date) || date < from || date > to) return [];
            var printed = TicketDate().Matches(new Uri(href).AbsolutePath);
            if (printed.Count > 0 && (printed.Count > 1 || printed[0].Value != date.ToString("MM-dd-yyyy", Culture))) return [];
            var at = Curtain().Match(Attendance.WordsIn(line)).Groups["at"].Value;
            if (!TimeOnly.TryParseExact(at, "h:mm tt", Culture, DateTimeStyles.None, out var time) ||
                Facts.ParseDate(date.ToDateTime(time).ToString("s", Culture), source.Zone) is not { } start ||
                !starts.Add(start) || Facts.Make(source, title, venue, null, start,
                    Facts.NextMidnight(start, source.Zone), unknownEnd: true) is not { } item) return [];
            result.Add(item with
            {
                Provider = source.Url.IdnHost, Category = "Theatre", Audience = "Family performance · check tickets",
                Tags = genres?.InFields([policy, Attendance.WordsIn(banner)]) ?? []
            });
        }
        return result.ToArray();
    }
}
