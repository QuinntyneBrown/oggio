namespace Oggio.Application.Discovery;

public interface IPagedCalendar : IEventAdapter
{
    Uri Page(Source source, DateOnly first, string? cursor);
    string? NextCursor(string content, int page = 1);
}
