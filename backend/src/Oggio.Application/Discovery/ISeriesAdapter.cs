using Oggio.Domain;

namespace Oggio.Application.Discovery;

// A single publisher index may contain both complete one-off sessions and
// runs that need a second page to resolve their individual performances.
public record SourceOverview(Listing[] Direct, EventLink[] Series)
{
    // Some boards list other audiences and prices. An intact page
    // with no qualifying entries is different from a broken one.
    public bool ConfirmedEmpty { get; init; }

    // Optional published next-month navigation. The application verifies
    // scope and the fourteen-day window before following it once.
    public Uri? NextMonth { get; init; }
}

public interface ISeriesAdapter : IEventAdapter
{
    SourceOverview Index(Source source, string content, DateOnly first);
    IEnumerable<Listing> Sessions(Source detail, EventLink link, string content);
}

public interface IProgrammeGuide
{
    bool NeedsSchedule(EventLink link);
    Uri? Article(ProgrammeGuide policy, string index);
    EventLink[] Confirm(Source source, EventLink[] links, Uri article, string content);
}

public interface IAppointmentAdapter
{
    bool NeedsAppointment(EventLink link);
    EventLink[] MatchAppointments(Source source, EventLink[] links, DateOnly first, string content);
}

public interface ICombinedAdapter
{
    bool MayNeedCompanion(EventLink link);
    Task<Listing[]> Sessions(Source detail, EventLink link, string content, Func<Uri, Task<string>> read);
}
