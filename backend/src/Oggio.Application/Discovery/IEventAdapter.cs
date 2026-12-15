using Oggio.Domain;
namespace Oggio.Application.Discovery;

public interface IEventAdapter
{
    string Format { get; }
    IEnumerable<Listing> Parse(Source source, string content);
    CalendarDetail Detail(Source source, string content) => new(Parse(source, content).ToArray());
    (IEnumerable<Listing> Listings, DateTimeOffset? GeneratedAt) Read(Source source, string content)
        => (Parse(source, content), null);
}

// An optional digest covers the event page outside a missing group of
// publisher labels. Only the adapter that knows the layout can provide it.
public record CalendarDetail(Listing[] Listings, string? AudienceDigest = null, bool MissingAudience = false);
