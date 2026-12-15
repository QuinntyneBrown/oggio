using System.Globalization;
using System.Text.RegularExpressions;
using AngleSharp.Dom;
using AngleSharp.Html.Parser;
using Oggio.Application.Discovery;
using Oggio.Application.Outings;

namespace Oggio.Infrastructure.Discovery;

// A labelled table, one column per school year and one row per holiday.
// The school day and the ages it affects are planning assumptions. Never
// infer a particular family's school, send a home address or store a plan.
public static partial class SchoolHolidays
{
    [GeneratedRegex(@"\A([0-9]{4})\s*[-–/]\s*([0-9]{2}|[0-9]{4}) school year\z",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex YearHeader();

    private static InvalidDataException Invalid() =>
        new("Unable to verify the school holiday table. Check the source calendar.");

    public static async Task<FamilyAvailability> Read(IFetcher fetcher, SchoolCalendar policy, TimeOnly ready,
        CancellationToken token)
    {
        if (!policy.Approved) throw Invalid();
        var source = new Source(policy.Region, "local-holidays", policy.Url, "UTC", policy.Approved, policy.Terms, new());
        var download = await fetcher.Read(source, null, token);
        return Parse(policy, download?.Body ?? throw Invalid(), ready);
    }

    public static FamilyAvailability Parse(SchoolCalendar policy, string html, TimeOnly ready)
    {
        if (!html.Contains("</html>", StringComparison.OrdinalIgnoreCase)) throw Invalid();
        using var document = new HtmlParser().ParseDocument(html);
        if (CalendarIndex.Restricted(document)) throw Invalid();

        IElement? table = null;
        var wanted = false;
        foreach (var element in document.QuerySelectorAll("h1,h2,h3,h4,h5,h6,table"))
        {
            if (element.LocalName != "table")
                wanted = Attendance.WordsIn(element).Equals(policy.Heading, StringComparison.OrdinalIgnoreCase);
            else if (wanted)
            {
                if (table != null) throw Invalid();
                table = element;
            }
        }
        if (table == null || table.QuerySelector("[rowspan],[colspan],table") != null) throw Invalid();
        var rows = table.QuerySelectorAll("tr").Select(row => row.Children
            .Where(cell => cell.LocalName is "th" or "td").Select(Attendance.WordsIn).ToArray()).ToArray();
        if (rows.Length is < 3 or > 41 || rows[0].Length is < 2 or > 13 ||
            !rows[0][0].Equals("Holidays", StringComparison.OrdinalIgnoreCase) ||
            rows.Any(row => row.Length != rows[0].Length || row.Any(string.IsNullOrEmpty)) ||
            rows.Select(r => r[0]).Distinct(StringComparer.OrdinalIgnoreCase).Count() != rows.Length) throw Invalid();

        var periods = new List<LocalDates>();
        var first = 0;
        for (var column = 1; column < rows[0].Length; column++)
        {
            var header = YearHeader().Match(rows[0][column]);
            if (!header.Success) throw Invalid();
            var year = int.Parse(header.Groups[1].Value, CultureInfo.InvariantCulture);
            var next = header.Groups[2].Value;
            if (year is < 1 or > 9998 || (year + 1).ToString("D4", CultureInfo.InvariantCulture)[^next.Length..] != next)
                throw Invalid();
            if (column == 1) first = year;
            if (year != first + column - 1) throw Invalid();

            DateOnly Day(string text)
            {
                // Choose the year before parsing to handle leap days.
                var names = CultureInfo.InvariantCulture.DateTimeFormat.MonthNames;
                var month = Array.FindIndex(names, name => text.StartsWith(name + " ", StringComparison.OrdinalIgnoreCase)) + 1;
                if (month is < 1 or > 12 || month > policy.LastMonth && month < policy.FirstMonth) throw Invalid();
                var calendarYear = month >= policy.FirstMonth ? year : year + 1;
                if (!DateOnly.TryParseExact(text + " " + calendarYear.ToString("D4", CultureInfo.InvariantCulture),
                    "MMMM d yyyy", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date)) throw Invalid();
                return date;
            }

            foreach (var row in rows.Skip(1))
            {
                var dates = row[column].Split(" to ", StringSplitOptions.None);
                if (dates.Length is < 1 or > 2) throw Invalid();
                var period = new LocalDates(Day(dates[0]), Day(dates[^1]));
                if (!period.Valid() || period.Through.DayNumber - period.From.DayNumber >= 31) throw Invalid();
                periods.Add(period);
            }
            var vacation = new DateOnly(year + 1, policy.LastMonth + 1, 1);
            periods.Add(new(vacation, new DateOnly(year + 1, policy.FirstMonth, 1).AddDays(-1)));
        }
        var exceptions = periods.OrderBy(period => period.From).ToArray();
        if (exceptions.Zip(exceptions.Skip(1)).Any(pair => pair.First.Through >= pair.Second.From)) throw Invalid();
        TravelRule school = new(ReadyAt: ready, Days: [DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday,
            DayOfWeek.Thursday, DayOfWeek.Friday], MinAge: policy.MinAge, Except: exceptions);
        return new([school], Coverage: new(new(first, policy.FirstMonth, 1), exceptions[^1].Through),
            Attribution: policy.Credit + " " + policy.Url.AbsoluteUri);
    }
}
