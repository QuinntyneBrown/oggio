using Oggio.Domain;
namespace Oggio.Application.Discovery;

public interface IFeedStore
{
    Task<FeedSnapshot?> Find(string url, CancellationToken token);
    // Cheap last-check times in the same order as the URLs. Null means missing or not recorded.
    Task<DateTimeOffset?[]> Revisions(string[] urls, CancellationToken token);
    Task Put(FeedSnapshot snapshot, CancellationToken token);
}
