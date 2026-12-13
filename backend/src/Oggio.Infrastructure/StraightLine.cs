using Oggio.Domain;
using Oggio.Application;
namespace Oggio.Infrastructure;

public class StraightLine : ITravel
{
    public int Minutes(Place origin, Listing listing, bool walk)
    {
        const double rad = Math.PI / 180;
        var h = Math.Pow(Math.Sin((listing.Latitude - origin.Latitude) * rad / 2), 2)
            + Math.Cos(origin.Latitude * rad) * Math.Cos(listing.Latitude * rad) * Math.Pow(Math.Sin((listing.Longitude - origin.Longitude) * rad / 2), 2);
        var km = 12742 * Math.Asin(Math.Sqrt(Math.Clamp(h, 0, 1)));
        return (int)Math.Ceiling(km * 1.25 * 60 / (walk ? 4.5 : 35)) + (walk ? 1 : 4);
    }
}
