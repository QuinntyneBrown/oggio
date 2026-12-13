using Oggio.Domain;
namespace Oggio.Application;

public interface ITravel
{
    int Minutes(Place origin, Listing listing, bool walk);
    int PlanBuffer(Place origin, string where, bool walk);
}
