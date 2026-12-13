using Oggio.Domain;
using Oggio.Application;
namespace Oggio.Infrastructure;

public class StraightLine : ITravel
{
    public int Minutes(Place origin, Listing listing, bool walk)
    {
        var km = origin.KilometresTo(listing.Latitude, listing.Longitude);
        return (int)Math.Ceiling(km * 1.25 * 60 / (walk ? 4.5 : 35)) + (walk ? 1 : 4);
    }
}
