// Acceptance Test
// Traces to: L2-044
// Description: Verify personalised lineup preferences replace the preset yet keep schedule and age checks.
using Oggio.Application.Outings;
using Oggio.Domain;
using Oggio.Infrastructure;

namespace Oggio.Tests;

public class LineupOptionsTests
{
    private static readonly Catalog Catalog = LocalData.Load();

    [Fact]
    public void PersonalizationReplacesPresetWhileRetainingScheduleAndAgeChecks()
    {
        var now = new DateTimeOffset(2028, 4, 6, 12, 0, 0, TimeSpan.Zero);
        var origin = Place.Find("Mississauga", Catalog)!;
        var saturday = now.AddDays(2).AddHours(6);
        var sunday = saturday.AddDays(1);
        var science = new Listing("Science", saturday, saturday.AddHours(2), "Lab", origin.Latitude, origin.Longitude,
            "https://calendar.example/lab", 0, 5, 12, ["Science"], null, ChildRequired: true);
        var events = new[]
        {
            science,
            science with { Title = "Reading", Start = sunday, End = sunday.AddHours(2), Interests = ["Books"] },
            science with { Title = "Older", MinAge = 9 },
            science with { Title = "Younger", MaxAge = 9 },
            science with { Title = "Adult", MinAge = 19, MaxAge = 120, ChildRequired = false },
            science with { Title = "Far", Latitude = 45 },
            science with { Title = "Late", Start = sunday.AddDays(1), End = sunday.AddDays(1).AddHours(1) },
            science with { Title = "Other", Interests = ["Painting"] },
            science with { Title = "Unconfirmed", Start = now.AddHours(5), End = now.AddHours(6) }
        };
        var preferences = LineupOptions.Parse(["--ages", "7,11", "--interests", "science, Books",
            "--mode", "walk", "--travel", "15", "--prefer", "sunday", "--days", "4"], Catalog);
        var results = LiveLineup.Find(origin, events, new StraightLine(Catalog), now, Catalog, preferences);
        Assert.Equal(["Reading", "Science"], results.Select(x => x.Event.Title));
        Assert.Empty(LiveLineup.Find(origin, events, new StraightLine(Catalog), now, Catalog));
        var adult = LineupOptions.Parse(["--ages", "34", "--interests", "all"], Catalog);
        Assert.Equal("Adult", Assert.Single(LiveLineup.Find(origin, events, new StraightLine(Catalog), now, Catalog, adult)).Event.Title);
    }

    [Theory]
    [InlineData("--ages 7,")]
    [InlineData("--days 31")]
    [InlineData("--prefer 6")]
    [InlineData("--travel 0")]
    [InlineData("--mode cycle")]
    [InlineData("--interests Unknown")]
    [InlineData("--ages 7 --ages 9")]
    [InlineData("--watch")]
    [InlineData("--ages")]
    public void RejectsInvalidPreferences(string options) =>
        Assert.Throws<ArgumentException>(() => LineupOptions.Parse(options.Split(' '), Catalog));
}
