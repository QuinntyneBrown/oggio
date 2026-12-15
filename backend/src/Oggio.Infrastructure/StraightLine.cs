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

    internal static int Minutes(double km, bool walk) =>
        walk ? MinutesAlongPath(km * 1.25) : (int)Math.Ceiling(km * 1.25 * 60 / 35) + 4;

    internal static int MinutesAlongPath(double km) => (int)Math.Ceiling(km * 60 / 4.5) + 1;
}
