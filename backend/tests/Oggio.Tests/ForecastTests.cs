// Acceptance Test
// Traces to: L2-050, L2-053
using Oggio.Application.Outings;
using Oggio.Domain;
namespace Oggio.Tests;

public class ForecastTests
{
    [Theory]
    [InlineData(0, 25, 1, "Verified")]
    [InlineData(2, 30, 1, "Likely")]
    [InlineData(6, 30, 2, "Likely")]
    [InlineData(6, 30, 1, "Early look")]
    [InlineData(2, 48, 1, "Likely")]
    [InlineData(2, 49, 1, "Early look")]
    [InlineData(0, 3, 1, "Verified")]
    [InlineData(1, 5, 1, "Likely")]
    [InlineData(6, 5, 1, "Early look")]
    [InlineData(6, 5, 2, "Likely")]
    [InlineData(1, 100, 2, "Early look")]
    [InlineData(20, 1, 3, "Early look")]
    public void ConfidenceNeedsRecentChecksAndAgreement(int days, int hours, int sources, string expected)
    {
        Assert.Equal(expected, Confidence.Label(days, TimeSpan.FromHours(hours), sources));
    }
    [Fact]
    public async Task CoversTheRequestedHorizonIncludingEmptyDays()
    {
        var fake = new FakeListings();
        var homes = new FakeHouseholds();
        homes.Families["id"] = new(new(), new Place(43, -79, "America/Toronto"));
        var handler = new GetForecastHandler(homes, fake, fake, new Clock(DateTimeOffset.Parse("2026-07-11T09:00:00Z")));
        foreach (var count in new[] { 7, 30 })
        {
            var days = await handler.Handle(new("id", count), default);
            Assert.Equal(count, days.Length);
            Assert.Equal(new DateOnly(2026, 7, 11).AddDays(count - 1), days.Last().Date);
            Assert.All(days, d => Assert.Empty(d.Picks));
        }
        await Assert.ThrowsAsync<ArgumentException>(async () => await handler.Handle(new("id", 31), default));
    }
}
