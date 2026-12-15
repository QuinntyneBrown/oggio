using PublicHoliday;

namespace Oggio.Infrastructure.Discovery;

internal static class CanadianHolidays
{
    public static HashSet<DateOnly> Dates(string province, IEnumerable<int> years)
    {
        var calendar = new CanadaPublicHoliday { Province = province };
        return years.Distinct().SelectMany(calendar.PublicHolidaysInformation)
            .SelectMany(day => new[] { day.HolidayDate, day.ObservedDate })
            .Select(DateOnly.FromDateTime).ToHashSet();
    }
}
