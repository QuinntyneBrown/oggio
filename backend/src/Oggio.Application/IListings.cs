using Oggio.Domain;
namespace Oggio.Application;

public record CalendarInventory(Listing[] Listings, PendingSchedule[] PendingAudience)
{
    // Built on first use, and the same array until the store changes.
    public Lazy<KnownEvent[]> Upcoming { get; init; } = new([]);
    // Events still stored that ended in the 30 days before the last change (L2-298).
    public Lazy<KnownEvent[]> Ended { get; init; } = new([]);
}

public interface IListings
{
    Task<FilmCatalogue?> Films(CancellationToken token) => Task.FromResult<FilmCatalogue?>(null);
    Task<Listing[]> Read(CancellationToken token);
    async Task<CalendarInventory> ReadInventory(CancellationToken token) => new(await Read(token), []);
    // Every event from an approved source that had not ended at the last change, whenever it was checked.
    async Task<KnownEvent[]> Upcoming(CancellationToken token) => (await ReadInventory(token)).Upcoming.Value;
    // Only stores which already collapsed every Verification.Key can skip
    // the per-request duplicate check. Raw or test sources are safe by default.
    // The last facts of an event that left its source in the last 30 days, and when it ended or left (L2-298).
    Task<(KnownEvent Event, DateTimeOffset EndedAt)?> Kept(string shortId, CancellationToken token) =>
        Task.FromResult<(KnownEvent, DateTimeOffset)?>(null);
    bool IsMerged => false;
    bool AwaitingCalendars => false;
}
