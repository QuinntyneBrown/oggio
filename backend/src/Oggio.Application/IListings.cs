using Oggio.Domain;
namespace Oggio.Application;

public record CalendarInventory(Listing[] Listings, PendingSchedule[] PendingAudience);

public interface IListings
{
    Task<Listing[]> Read(CancellationToken token);
    async Task<CalendarInventory> ReadInventory(CancellationToken token) => new(await Read(token), []);
    // Only stores which already collapsed every Verification.Key can skip
    // the per-request duplicate check. Raw or test sources are safe by default.
    bool IsMerged => false;
    bool AwaitingCalendars => false;
}
