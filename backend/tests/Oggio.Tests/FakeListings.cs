using Oggio.Domain;
using Oggio.Application;
namespace Oggio.Tests;

public class FakeListings(params Listing[] data) : IListings, ITravel
{
    public Task<Listing[]> Read(CancellationToken token) => Task.FromResult(data);
    public int PlanBuffer(Place origin, string where, bool walk) => 15;
    public int Minutes(Place origin, Listing listing, bool walk) => 12;
}
