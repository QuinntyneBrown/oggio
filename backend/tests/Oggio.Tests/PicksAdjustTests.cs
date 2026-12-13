// Acceptance Test
// Traces to: L2-044, L2-049
// Description: Fit the entire round trip around the household's weekly plans.
using Oggio.Domain;
using Oggio.Infrastructure;
namespace Oggio.Tests;

public class PicksAdjustTests
{
    [Theory]
    [InlineData("", 15, 15)]
    [InlineData("Studio Mouvement", 15, 15)]
    [InlineData("M2 Pool", 15, 15)]
    [InlineData("M12", 15, 15)]
    [InlineData("M5V 3L9", 4, 1)]
    [InlineData("North York", 34, 227)]
    [InlineData("M2N", 34, 227)]
    [InlineData("m2n 1a1", 34, 227)]
    public void ReservesTheTripToACatalogPlaceOrFifteenMinutes(string where, int drive, int walk)
    {
        var catalog = LocalData.Load();
        var home = catalog.Places["Toronto"];
        var travel = new StraightLine(catalog);
        Assert.Equal(drive, travel.PlanBuffer(home, where, false));
        Assert.Equal(walk, travel.PlanBuffer(home, where, true));
    }
}
