using System.Text.Json;
using Oggio.Application.Discovery;
using Oggio.Infrastructure.Discovery;

namespace Oggio.Tests;

public class FamilySportsTests
{
    [Theory]
    [InlineData("Leisure Swim: Family", true)]
    [InlineData("Shinny with Family", true)]
    [InlineData("Table Tennis With Family", false)]
    [InlineData("Basketball: Family", false)]
    public void BoundedFamilyVariantsRetainAgesAndTheCityAdmissionPolicy(string title, bool free)
    {
        var session = Assert.Single(Read(title));
        Assert.Equal(free ? 0m : (decimal?)null, session.Price);
        Assert.False(session.FitsAges([]));
        Assert.False(session.FitsAges([7, 13]));
        Assert.True(session.FitsAges([7, 11]));
        Assert.Equal(title, session.Title);
        Assert.Equal(title.StartsWith("Leisure Swim"), session.Supervision != null);
    }

    [Theory]
    [InlineData("Adapted Leisure Swim: Family")]
    [InlineData("Basketball with Family (invitation only)")]
    [InlineData("Shinny with Family: advanced")]
    [InlineData("Unknown with Family")]
    public void DoesNotGuessAtRestrictedActivities(string title) => Assert.Empty(Read(title));

    private static Oggio.Domain.Listing[] Read(string title)
    {
        var city = new Source("Example", "toronto-drop-in", new Uri("https://example.org/"),
            "America/Toronto", true, "https://example.org/terms", new() { ["32"] = new(43.66, -79.44, "Centre") })
        {
            PoolSupervision = new(new("https://pool.example/entry"), [new(8, 3)])
        };
        var date = DateOnly.FromDateTime(DateTime.UtcNow).AddYears(1);
        var row = new Dictionary<string, object>
        {
            ["Course Title"] = title, ["Age Min"] = "6", ["Age Max"] = "12", ["Location ID"] = "32",
            ["First Date"] = date, ["Last Date"] = date, ["DayOftheWeek"] = date.DayOfWeek.ToString(),
            ["Start Hour"] = 11, ["Start Minute"] = 15, ["End Hour"] = 13, ["End Min"] = 0
        };
        var data = JsonSerializer.Serialize(new { success = true, result = new { total = 1, records = new[] { row } } });
        return new TorontoAdapter().Parse(city, data).ToArray();
    }
}
