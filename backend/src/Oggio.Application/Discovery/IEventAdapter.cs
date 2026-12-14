using Oggio.Domain;
namespace Oggio.Application.Discovery;

public interface IEventAdapter
{
    string Format { get; }
    IEnumerable<Listing> Parse(Source source, string content);
    (IEnumerable<Listing> Listings, DateTimeOffset? GeneratedAt) Read(Source source, string content)
        => (Parse(source, content), null);
}
