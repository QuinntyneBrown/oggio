using Oggio.Domain;
using Oggio.Application;
namespace Oggio.Infrastructure;

public class StraightLine(Catalog catalog) : ITravel
{
    public int Minutes(Place origin, Listing listing, bool walk) =>
        Minutes(origin.KilometresTo(listing.Latitude, listing.Longitude), walk);

    public int PlanBuffer(Place origin, string where, bool walk) =>
        Place.Find(where, catalog) is { } place
            ? Minutes(origin.KilometresTo(place.Latitude, place.Longitude), walk)
            : 15;

    internal static int Minutes(double km, bool walk)
    {
        return (int)Math.Ceiling(km * 1.25 * 60 / (walk ? 4.5 : 35)) + (walk ? 1 : 4);
    }
}
