using Oggio.Domain;
namespace Oggio.Application.Discovery;

public interface IFetcher
{
    Task<Download?> Read(Source source, FeedSnapshot? previous, CancellationToken token);
}
