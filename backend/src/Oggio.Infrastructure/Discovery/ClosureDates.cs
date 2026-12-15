using System.Globalization;
using System.Text.RegularExpressions;

namespace Oggio.Infrastructure.Discovery;

// Interpret only explicit closures. A date without a year must be close
// to the dated announcement, including across a calendar year boundary.
internal static partial class ClosureDates
{
    private static readonly CultureInfo English = CultureInfo.InvariantCulture;
    private const string Day = @"[a-zA-Z]{3,9} \d{1,2}(?:, \d{4})?";
    private const RegexOptions Options = RegexOptions.CultureInvariant | RegexOptions.IgnoreCase;

    [GeneratedRegex(@"\Acloses? (?:at )?(noon|\d{1,2}(?::\d{2})? [ap]\.?m\.?) (?:on )?(" +
        Day + @")(?:, closed to (" + Day + @"))?\z", Options)]
    private static partial Regex Early();

    [GeneratedRegex(@",? and |, (?!\d{4}\b)", Options)]
    private static partial Regex Separator();

    [GeneratedRegex(@"\A will (?:also )?be closed to the public (?:from|beginning) (" + Day +
        @")(?: while | for (?:installation|renovations)|\.\s*|\z)", Options)]
    private static partial Regex ExtendedNotice();

    private static DateOnly Date(string text, DateOnly anchor, int? month = null)
    {
        if (month != null && int.TryParse(text, NumberStyles.None, English, out _))
            text = English.DateTimeFormat.GetMonthName(month.Value) + " " + text;
        for (var year = Math.Max(1, anchor.Year - 1); year <= Math.Min(9999, anchor.Year + 1); year++)
        {
            var value = text.Contains(',') ? text : text + ", " + year.ToString("0000", English);
            if (DateOnly.TryParseExact(value, ["MMMM d, yyyy", "MMM d, yyyy"], English, DateTimeStyles.None,
                out var day) && day.DayNumber - anchor.DayNumber is >= -31 and <= 92) return day;
        }
        throw new InvalidDataException("Invalid service date.");
    }

    private static DateTimeOffset At(DateOnly day, string zone, TimeOnly time = default) =>
        Facts.ParseDate(day.ToDateTime(time).ToString("s", English), zone) ??
            throw new InvalidDataException("Invalid service time.");

    public static DateTimeOffset? Extended(string text, string venue, DateOnly date, string zone)
    {
        var start = text.IndexOf(venue, StringComparison.Ordinal);
        if (start < 0 || start > 0 && !text[..start].TrimEnd().EndsWith('.') ||
            ExtendedNotice().Match(text[(start + venue.Length)..]) is not { Success: true } change) return null;
        return At(Date(change.Groups[1].Value, date), zone);
    }

    public static List<(DateTimeOffset From, DateTimeOffset Until)> Read(string schedule, DateOnly date, string zone)
    {
        if (schedule.Length is < 5 or > 1024) throw new InvalidDataException("Unclear service hours.");
        var result = new List<(DateTimeOffset, DateTimeOffset)>();
        void Add(DateOnly first, DateOnly last, TimeOnly from = default)
        {
            if (first > last || last.DayNumber - first.DayNumber > 62 || last == DateOnly.MaxValue)
                throw new InvalidDataException("Invalid closure window.");
            result.Add((At(first, zone, from), At(last.AddDays(1), zone)));
        }

        foreach (var entry in schedule.TrimEnd('.').Split(';', StringSplitOptions.TrimEntries))
        {
            if (entry.StartsWith("open ", StringComparison.OrdinalIgnoreCase) ||
                entry.StartsWith("regular hours from ", StringComparison.OrdinalIgnoreCase)) continue;
            if (Early().Match(entry) is { Success: true } close)
            {
                var hour = close.Groups[1].Value.Replace(".", "");
                if (hour.Equals("noon", StringComparison.OrdinalIgnoreCase)) hour = "12 pm";
                if (!TimeOnly.TryParseExact(hour, ["h tt", "h:mm tt"], English, DateTimeStyles.None, out var time))
                    throw new InvalidDataException("Invalid closing hour.");
                var first = Date(close.Groups[2].Value, date);
                Add(first, close.Groups[3].Success ? Date(close.Groups[3].Value, date) : first, time);
                continue;
            }
            if (!entry.StartsWith("closed ", StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException("Unrecognised service hours.");
            var days = entry[7..];
            if (days.Split(" to ", StringSplitOptions.TrimEntries) is [var begins, var ends])
            {
                var first = Date(begins, date);
                Add(first, Date(ends, date, first.Month));
                continue;
            }
            int? month = null;
            foreach (var stamp in Separator().Split(days))
            {
                var day = Date(stamp, date, month);
                Add(day, day);
                month = day.Month;
            }
        }
        return result;
    }
}
