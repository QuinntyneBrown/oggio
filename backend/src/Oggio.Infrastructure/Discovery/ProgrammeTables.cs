using AngleSharp.Dom;
using Oggio.Application.Discovery;
using Oggio.Domain;
using System.Globalization;
using System.Text.RegularExpressions;
using static Oggio.Infrastructure.Discovery.Attendance;

namespace Oggio.Infrastructure.Discovery;

// Some venues put one table under each date and a separate timetable
// (for instance, a shuttle) below the programme. Never extend an activity
// to the other days advertised by the same event.
public sealed partial class AccordionCalendar
{
    private const string Panel = ".collapse_wrap";
    private const string HiddenRow = Hidden + ",[style]";
    private sealed record DayTable(DateOnly Date, IElement Table);

    private static IEnumerable<DayTable> ProgrammeDays(IDocument page, IElement body, string headline, string intro)
    {
        if (page.QuerySelectorAll("meta[property='og:title']") is not [var title] ||
            title.GetAttribute("content") != page.Title || Year().Matches(page.Title ?? "") is not [var year] ||
            Year().Matches(intro) is not [var printed] || printed.Value != year.Value) yield break;

        var panels = body.QuerySelectorAll(Panel).Where(p => p.QuerySelector("table") != null).ToArray();
        if (panels.Length is < 2 or > 12) yield break;
        var days = new List<DayTable>();
        foreach (var panel in panels)
        {
            if (panel.Closest(HiddenRow) != null || panel.QuerySelectorAll(".collapse_top h4") is not [var label] ||
                label.Closest(HiddenRow) != null || label.QuerySelector(HiddenRow) != null ||
                panel.QuerySelectorAll("table") is not [var table] || table.Closest(HiddenRow) != null ||
                !DateOnly.TryParseExact(WordsIn(label) + " " + year.Value, "MMMM d yyyy", English,
                    DateTimeStyles.None, out var day) ||
                days.Count > 0 && day.DayNumber != days[^1].Date.DayNumber + 7) yield break;
            days.Add(new(day, table));
        }
        var first = days[0].Date;
        var dates = days.Select(d => d.Date.ToString("MMM d", English)).ToArray();
        var list = string.Join(", ", dates[..^1]) + " and " + dates[^1];
        var range = $"Every {first.DayOfWeek} from " + first.ToString("MMMM d", English) + " to " +
            days[^1].Date.ToString("MMMM d", English);
        var index = intro.IndexOf(range, StringComparison.Ordinal);
        if (headline != $"{first.DayOfWeek}s {list}" || index < 0 ||
            index + range.Length < intro.Length && char.IsLetterOrDigit(intro[index + range.Length])) yield break;
        foreach (var day in days)
        {
            var panel = day.Table.Closest(Panel)!;
            if (panel.QuerySelectorAll(".txt").Any(UnavailableIn) ||
                day.Table.QuerySelector("table,[rowspan],[colspan]") != null ||
                day.Table.QuerySelectorAll("thead tr") is not [var head] ||
                !Cells(head, "th").Select(WordsIn).SequenceEqual(["What", "Time & Place", "Cost", "Description"])) continue;
            yield return day;
        }
    }

    private static IElement[] Cells(IElement row, string tag)
    {
        if (row.Closest(HiddenRow) != null || row.QuerySelector(HiddenRow) != null ||
            row.Children.Any(x => x.LocalName != tag)) return [];
        return row.Children.Where(x => !x.ClassList.Contains("space") || WordsIn(x).Length != 0).ToArray();
    }

    private static (DateTimeOffset Start, DateTimeOffset End)? Times(DateOnly day, string text, string zone)
    {
        var match = Hours().Match(text);
        if (!match.Success) return null;
        DateTimeOffset? At(string clock, string suffix) => Facts.ParseDate(
            day.ToString("MMMM d, yyyy", English) + " - " + clock + (clock.Contains(':') ? "" : ":00") + suffix, zone);
        var suffix = match.Groups[4].Value;
        var start = At(match.Groups[1].Value, match.Groups[2].Success ? match.Groups[2].Value : suffix);
        var end = At(match.Groups[3].Value, suffix);
        if (start == null || end == null || end <= start || end - start > TimeSpan.FromHours(12)) return null;
        return (start.Value, end.Value);
    }

    [GeneratedRegex(@"\b[0-9]{4}\b")]
    private static partial Regex Year();

    private const string TimePart = @"((?:1[0-2]|[1-9])(?::[0-5][0-9])?)\s*([ap]m)";
    [GeneratedRegex(@"\A" + TimePart + @"?\s*[-–]\s*" + TimePart + @"\z",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Hours();
}
