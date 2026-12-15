using Oggio.Domain;

namespace Oggio.Application.Discovery;

// A single publisher index may contain both complete one-off sessions and
// runs that need a second page to resolve their individual performances.
public record CalendarOverview(Listing[] Direct, CalendarLink[] Series)
{
    // Some boards list other audiences and prices. An intact calendar
    // with no qualifying entries is different from a broken page.
    public bool ConfirmedEmpty { get; init; }

    // Optional published next-month navigation. The application verifies
    // scope and the fourteen-day window before following it once.
    public Uri? NextMonth { get; init; }
}

public interface ISeriesCalendar : IEventAdapter
{
    CalendarOverview Index(Source source, string content, DateOnly first);
    IEnumerable<Listing> Sessions(Source detail, CalendarLink link, string content);
}

public interface IProgrammeGuide
{
    bool NeedsSchedule(CalendarLink link);
    Uri? Article(ProgrammeGuide policy, string index);
    CalendarLink[] Confirm(Source source, CalendarLink[] links, Uri article, string content);
}

public interface IAppointmentCalendar
{
    bool NeedsAppointment(CalendarLink link);
    CalendarLink[] MatchAppointments(Source source, CalendarLink[] links, DateOnly first, string content);
}

public interface ICombinedCalendar
{
    bool MayNeedCompanion(CalendarLink link);
    Task<Listing[]> Sessions(Source detail, CalendarLink link, string content, Func<Uri, Task<string>> read);
}
