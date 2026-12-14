using Oggio.Domain;

namespace Oggio.Application.Discovery;

// Optional pages on the same site that explain enrolment for whole programmes.
public record CardCalendar(Uri[] AdmissionPages);

public interface ICardCalendar : IEventAdapter
{
    // The caller owns access control, caching and download budgets.
    Task<Listing[]> ReadCard(Source detail, DatedCard card, string content, Func<Uri, Task<string>> admission);
}

// A yearless card narrows discovery. Only a full, unambiguous date on the
// organiser's detail page can become a listing.
public record DatedCard(int Month, int Day, string Caption, bool Truncated, string Zone, bool Free)
{
    public DateOnly? Upcoming(DateOnly first)
    {
        if (Month is < 1 or > 12 || Day is < 1 or > 31) return null;
        var year = first.Year + (Month < first.Month ? 1 : 0);
        if (year > DateTime.MaxValue.Year || Day > DateTime.DaysInMonth(year, Month)) return null;
        var candidate = new DateOnly(year, Month, Day);
        return candidate.DayNumber - first.DayNumber is >= 0 and < 30 ? candidate : null;
    }

    public bool Matches(Listing item, DateOnly? expected)
    {
        var local = TimeZoneInfo.ConvertTimeBySystemTimeZoneId(item.Start, Zone);
        return (item.Price != 0 || Free) && expected == DateOnly.FromDateTime(local.Date) &&
            local.Month == Month && local.Day == Day &&
            (Truncated ? item.Title.StartsWith(Caption, StringComparison.OrdinalIgnoreCase) :
                item.Title.Equals(Caption, StringComparison.OrdinalIgnoreCase));
    }
}
