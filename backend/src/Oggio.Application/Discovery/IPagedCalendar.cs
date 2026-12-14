using Oggio.Domain;

namespace Oggio.Application.Discovery;

public interface IPagedCalendar : IEventAdapter
{
    Uri Page(Source source, DateOnly first, string? cursor);
    string? NextCursor(string content, int page = 1);
}

public interface IFacilityCalendar
{
    bool Applies(Listing item);
    List<Listing> Annotate(List<Listing> items, FacilityGuide guide,
        string? indoor, string? notices, DateTimeOffset at);
}
