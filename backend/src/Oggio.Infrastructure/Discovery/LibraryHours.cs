namespace Oggio.Infrastructure.Discovery;

// A large branch network sometimes publishes recurring sessions through a
// holiday. A public holiday alone is insufficient evidence of reduced hours.
// Surface uncertainty only when the calendar itself also changes markedly.
internal static class LibraryHours
{
    internal sealed record Session(CityData.Row Row, string Branch, DateTime Start, DateTime End, bool? Recurring);
    private const int MinimumBranches = 16;
    private const int Contrast = 5;
    public const int ComparisonDays = 7;

    public static HashSet<DateTime> Uncertain(string? province, Session[] sessions)
    {
        if (province == null) return [];
        var days = sessions.Where(x => x.Start.Year is >= 1901 and <= 9998)
            .GroupBy(x => DateOnly.FromDateTime(x.Start)).ToArray();
        var holidays = CanadianHolidays.Dates(province,
            days.SelectMany(d => new[] { d.Key.AddDays(-1).Year, d.Key.Year, d.Key.AddDays(1).Year }));
        var breadth = days.ToDictionary(d => d.Key, d => Branches(d));
        var held = new HashSet<DateTime>();
        foreach (var day in days)
        {
            var date = day.Key;
            var eve = holidays.Contains(date.AddDays(1));
            var adjacentWeekend = date.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday &&
                (eve || holidays.Contains(date.AddDays(-1)));
            var holiday = holidays.Contains(date) || adjacentWeekend;
            if (!holiday && !eve || day.Any(x => x.Recurring == null)) continue;
            var count = breadth[date];
            var singles = day.Where(x => x.Recurring == false).ToArray();
            if (holiday && singles.Length * 4 <= day.Count() && Branches(singles) <= 1 &&
                HasComparison(date, count, breadth))
            {
                held.UnionWith(day.Select(x => x.Start));
                continue;
            }

            // On a normally busy eve, only hold a small recurring tail
            // after all single-session programmes end around midday.
            if (!eve || count < MinimumBranches || Branches(singles) < MinimumBranches / 2) continue;
            var last = singles.Max(x => x.End);
            if (DateOnly.FromDateTime(last) != date || last.Hour is < 11 or > 14) continue;
            var cutoff = last.Date.AddHours(Math.Ceiling(last.TimeOfDay.TotalHours));
            var late = day.Where(x => x.Start >= cutoff).ToArray();
            if (Branches(late) * Contrast <= count && late.All(x => x.Recurring == true))
                held.UnionWith(late.Select(x => x.Start));
        }
        return held;
    }

    private static int Branches(IEnumerable<Session> rows) => rows.Select(x => x.Branch).Distinct().Count();

    // Require three busy dates within a week, including at least one later
    // date. A feed petering out at the end of its horizon does not qualify.
    private static bool HasComparison(DateOnly date, int count, Dictionary<DateOnly, int> breadth)
    {
        var minimum = Math.Max(MinimumBranches, count * Contrast);
        var busy = Enumerable.Range(-ComparisonDays, 2 * ComparisonDays + 1).Where(offset => offset != 0 &&
            breadth.GetValueOrDefault(date.AddDays(offset)) >= minimum).ToArray();
        return busy.Length >= 3 && busy.Any(offset => offset > 0);
    }
}
