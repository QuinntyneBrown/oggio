using Oggio.Domain;

namespace Oggio.Application.Discovery;

public interface IPagedCalendar : IEventAdapter
{
    Uri Page(Source source, DateOnly first, string? cursor);
    string? NextCursor(string content, int page = 1);
    IEnumerable<Listing> ParsePage(Source source, DateOnly first, string content) => Parse(source, content);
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
