namespace Oggio.Domain;

public static class WeekendWindow
{
    // The coming Saturday and Sunday. On Saturday only Sunday is left, and Sunday has neither (L2-246).
    public static DateOnly[] Dates(DateOnly today) => today.DayOfWeek switch
    {
        DayOfWeek.Sunday => [],
        DayOfWeek.Saturday => [today.AddDays(1)],
        _ => [today.AddDays(6 - (int)today.DayOfWeek), today.AddDays(7 - (int)today.DayOfWeek)]
    };
}
