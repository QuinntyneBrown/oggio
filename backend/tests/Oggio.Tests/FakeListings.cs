using Oggio.Domain;
using Oggio.Application;
namespace Oggio.Tests;

public class FakeListings(params Listing[] data) : IListings, ITravel
{
    public Task<Listing[]> Read(CancellationToken token) => Task.FromResult(data);
    public int PlanBuffer(Place origin, string where, bool walk) => 15;
    public int Minutes(Place origin, Listing listing, bool walk) => 12;
}

/// <summary>
/// A fake whose events are also stored ones, as <c>FeedStore</c>'s are, so that event pages and the recommendation
/// engine find them by ID.
/// </summary>
public sealed class StoredListings(params Listing[] stored) : FakeListings(stored), IListings
{
    private readonly EventInventory inventory = new(stored, [])
    {
        Upcoming = new(() => [.. stored.Select(item => new KnownEvent(item, item.VerifiedAt ?? item.Start))])
    };

    /// <summary>The film feed, for a test that needs one. None is connected until it is set.</summary>
    public FilmCatalogue? FilmFeed { get; set; }

    public Task<FilmCatalogue?> Films(CancellationToken token) => Task.FromResult(FilmFeed);
    public Task<EventInventory> ReadInventory(CancellationToken token) => Task.FromResult(inventory);
}
