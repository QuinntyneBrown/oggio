using System.Globalization;
using System.Text.RegularExpressions;

namespace Oggio.Infrastructure.Discovery;

// A timetable for an attraction can combine several appointments in one
// daily range. For a class, require its description to agree with the rows.
internal static partial class WorkshopHours
{
    [GeneratedRegex(@"\b(Monday|Tuesday|Wednesday|Thursday|Friday|Saturday|Sunday)s?\b",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Weekdays();

    [GeneratedRegex(@"\b(\d{1,2}(?::\d\d)?)\s*([ap]\.?m\.?)?\s*(?:to|until|[-–—])\s*(\d{1,2}(?::\d\d)?)\s*([ap]\.?m)\b",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Range();

    internal static (TimeOnly Open, TimeOnly Close)? Hours(string text, bool entireField = false)
    {
        if (Range().Matches(text) is not [var pair]) return null;
        if (entireField && (pair.Index != 0 || pair.Length != text.TrimEnd('.').Length)) return null;
        bool At(int number, int meridiem, out TimeOnly result)
        {
            var suffix = pair.Groups[meridiem].Value.Replace(".", "");
            return TimeOnly.TryParseExact(pair.Groups[number].Value + suffix, ["htt", "h:mmtt"],
                CultureInfo.InvariantCulture, DateTimeStyles.None, out result);
        }
        return At(1, pair.Groups[2].Success ? 2 : 4, out var open) && At(3, 4, out var close) &&
            close > open ? (open, close) : null;
    }

    public static bool Agrees(string text, string zone, (DateTimeOffset Start, DateTimeOffset End)[] dates)
    {
        if (dates.Length == 0 || Hours(text) is not { } hours) return false;
        var days = Weekdays().Matches(text).Select(m => Enum.Parse<DayOfWeek>(m.Groups[1].Value, true)).ToHashSet();
        var tz = TimeZoneInfo.FindSystemTimeZoneById(zone);
        return dates.All(d =>
        {
            var start = TimeZoneInfo.ConvertTime(d.Start, tz);
            var end = TimeZoneInfo.ConvertTime(d.End, tz);
            return days.Contains(start.DayOfWeek) && start.Date == end.Date &&
                start.TimeOfDay == hours.Open.ToTimeSpan() && end.TimeOfDay == hours.Close.ToTimeSpan();
        });
    }
}
