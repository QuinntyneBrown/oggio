using System.Globalization;
using System.Text.RegularExpressions;

namespace Oggio.Infrastructure.Discovery;

// A programme guide can specify selected dates in consecutive months and
// several starts on each date. It must independently confirm the first start,
// last date and final year. Never fill gaps between the printed dates.
public static partial class ListedStarts
{
    private static readonly CultureInfo English = CultureInfo.InvariantCulture;

    public static DateTimeOffset[] Read(string dates, string times, DateTimeOffset first,
        DateTimeOffset through, string zone)
    {
        if (through <= first || through - first > TimeSpan.FromDays(62) ||
            dates.Length > 480 || times.Length > 192) return [];
        var local = TimeZoneInfo.FindSystemTimeZoneById(zone);
        var begin = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(first, local).Date);
        var end = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(through, local).Date);
        var year = ", " + end.Year.ToString("0000", English);
        if (!dates.EndsWith(year, StringComparison.Ordinal) ||
            Times().Match(times) is not { Success: true } row) return [];
        var clocks = new List<TimeOnly>();
        foreach (var clock in Separate().Split(row.Groups[1].Value))
        {
            if (!TimeOnly.TryParseExact(clock.Replace(".", "").Replace(" ", ""), ["htt", "h:mmtt"],
                English, DateTimeStyles.None, out var at) || clocks.Count >= 8 ||
                clocks.Count != 0 && clocks[^1] >= at) return [];
            clocks.Add(at);
        }

        var starts = new List<DateTimeOffset>();
        var parts = dates[..^year.Length].Split("; ", StringSplitOptions.None);
        if (parts.Length != 12 * (end.Year - begin.Year) + end.Month - begin.Month + 1) return [];
        DateOnly? previous = null;
        for (var i = 0; i < parts.Length; i++)
        {
            var month = begin.AddMonths(i);
            var part = parts[i];
            var prefix = month.ToString("MMMM ", English);
            if (!part.StartsWith(prefix, StringComparison.Ordinal)) return [];
            foreach (var number in Separate().Split(part[prefix.Length..]))
            {
                if (!DateOnly.TryParseExact(month.ToString("yyyy-MM-", English) + number, "yyyy-MM-d",
                    English, DateTimeStyles.None, out var date) || date < begin || date > end || date <= previous)
                    return [];
                previous = date;
                foreach (var at in clocks)
                {
                    var text = date.ToDateTime(at).ToString("s", English);
                    if (Facts.ParseDate(text, zone) is not { } start || start < first || start >= through)
                        return [];
                    starts.Add(start);
                }
            }
        }
        return previous == end && starts.Count > 0 && starts[0] == first ? [.. starts] : [];
    }

    [GeneratedRegex(@", (?:and )?| and ", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Separate();

    [GeneratedRegex(@"^(?:Workshops|Classes|Sessions|Tours|Performances|Shows) (?:run |start |begin )?at ([0-9apm.:, ]+(?:and [0-9apm.: ]+)?)\z",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Times();
}
