using Oggio.Domain;
namespace Oggio.Application;

public interface IListings
{
    Task<Listing[]> Read(CancellationToken token);
    bool AwaitingCalendars => false;
}
