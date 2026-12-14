using Oggio.Domain;

namespace Oggio.Application.Discovery;

// A single publisher index may contain both complete one-off sessions and
// runs that need a second page to resolve their individual performances.
public record CalendarOverview(Listing[] Direct, CalendarLink[] Series);

public interface ISeriesCalendar : IEventAdapter
{
    CalendarOverview Index(Source source, string content, DateOnly first);
    IEnumerable<Listing> Sessions(Source detail, CalendarLink link, string content);
}
