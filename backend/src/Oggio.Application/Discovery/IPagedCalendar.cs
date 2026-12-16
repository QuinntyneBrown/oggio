using Oggio.Domain;

namespace Oggio.Application.Discovery;

public interface IPagedCalendar : IEventAdapter
{
    Uri Page(Source source, DateOnly first, string? cursor);
    string? NextCursor(string content, int page = 1);
    IEnumerable<Listing> ParsePage(Source source, DateOnly first, string content) => Parse(source, content);
    Submission? Form(Source source, DateOnly first, string? cursor) => null;
}

// A list can name a weekly programme without its dates. Each programme's own
// date page supplies them, including breaks. A missing page drops the programme.
// Next is the list's hint for the soonest session. It only orders the requests.
public interface IPatternCalendar : IPagedCalendar
{
    IEnumerable<(Uri Url, DateOnly Next)> Patterns(Source source, string page, DateOnly first);
    IEnumerable<Listing> Repeats(Source source, string page, Uri pattern, string content, DateOnly first);
}

public interface IWeeklyCalendar : IEventAdapter
{
    bool ConfirmsCentre(Source source, string html);
}

public interface IFacilityCalendar
{
    bool Applies(Listing item);
    List<Listing> Annotate(List<Listing> items, FacilityGuide guide,
        string? indoor, string? notices, DateTimeOffset at);
}
