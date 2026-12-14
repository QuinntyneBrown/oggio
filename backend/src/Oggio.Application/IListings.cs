using Oggio.Domain;
namespace Oggio.Application;

public interface IListings
{
    Task<Listing[]> Read(CancellationToken token);
    // Only stores which already collapsed every Verification.Key can skip
    // the per-request duplicate check. Raw or test sources are safe by default.
    bool IsMerged => false;
    bool AwaitingCalendars => false;
}
