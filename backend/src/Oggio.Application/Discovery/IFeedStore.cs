using Oggio.Domain;
namespace Oggio.Application.Discovery;

public interface IFeedStore
{
    Task<FeedSnapshot?> Find(string url, CancellationToken token);
    Task Put(FeedSnapshot snapshot, CancellationToken token);
}
