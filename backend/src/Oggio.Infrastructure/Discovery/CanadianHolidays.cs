using PublicHoliday;

namespace Oggio.Infrastructure.Discovery;

internal static class CanadianHolidays
{
    public static HashSet<DateOnly> Dates(string province, IEnumerable<int> years)
    {
        var holidays = new CanadaPublicHoliday { Province = province };
        return years.Distinct().SelectMany(holidays.PublicHolidaysInformation)
            .SelectMany(day => new[] { day.HolidayDate, day.ObservedDate })
            .Select(DateOnly.FromDateTime).ToHashSet();
    }
}
