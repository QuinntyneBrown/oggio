// Acceptance Test
// Traces to: L2-040, L2-050, L2-053
// Description: Verify local date ranges, validation details and confidence thresholds.
using System.Net.Http.Json;
using Microsoft.Extensions.DependencyInjection;
using Oggio.Application.Outings;
using Oggio.Domain;
namespace Oggio.Tests;

public class ForecastTests
{
    [Fact]
    public async Task ForecastStartsOnVancouverLocalDateAndKeepsEveryDateAcrossTheClockChange()
    {
        await using var host = new FamilyHost();
        using var browser = host.Browser();
        (await browser.PostAsync("/api/household", null)).EnsureSuccessStatusCode();
        var id = Assert.Single(host.Store.Families.Keys);
        host.Store.Families[id] = new(new(), new Place(49, -123, "America/Vancouver"));
        var clock = Assert.IsType<Clock>(host.Services.GetRequiredService<TimeProvider>());
        clock.Advance(DateTimeOffset.Parse("2025-03-08T23:30:00-08:00") - clock.GetUtcNow());
        foreach (var count in new[] { 7, 30 })
        {
            var days = await browser.GetFromJsonAsync<OutingDay[]>($"/api/forecast?days={count}");
            Assert.Equal(Enumerable.Range(0, count).Select(i => new DateOnly(2025, 3, 8).AddDays(i)),
                days!.Select(day => day.Date));
        }
        foreach (var query in new[] { "?days=14", "?days=0", "", "?days=" })
        {
            var response = await browser.GetAsync("/api/forecast" + query);
            Assert.Equal(System.Net.HttpStatusCode.BadRequest, response.StatusCode);
            var problem = await response.Content.ReadFromJsonAsync<Microsoft.AspNetCore.Mvc.ProblemDetails>();
            Assert.Equal("Choose 7 or 30 days.", problem!.Detail);
        }
    }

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
    public void DayUsesTheLeadingPickEvenWhenTheOtherPickHasStrongerEvidence()
    {
        var now = DateTimeOffset.Parse("2026-07-11T13:00:00Z");
        var start = now.AddDays(6);
        var family = new Household(new() { ["travel"] = ["30"] }, new Place(43, -79, "America/Toronto"));
        var library = new Listing("Storytime", start, start.AddHours(1), "Library", 43, -79,
            "https://example.org/library", 0, 0, 99, [], now.AddHours(-30));
        var theatre = library with { Title = "Play", Price = 12, Sources = 2 };
        var days = Schedule.Build(family, [theatre, library], new FakeListings(), now, 7, new([], []));

        Assert.Equal("No picks", days[0].Confidence);
        Assert.Equal(["Early look", "Likely"], days[6].Picks.Select(p => p.Confidence));
        Assert.Equal("Early look", days[6].Confidence);
    }

    [Fact]
    public async Task CoversTheRequestedHorizonIncludingEmptyDays()
    {
        var fake = new FakeListings();
        var homes = new FakeHouseholds();
        homes.Families["id"] = new(new(), new Place(43, -79, "America/Toronto"));
        var handler = new GetForecastHandler(homes, fake, fake, new Clock(DateTimeOffset.Parse("2026-07-11T09:00:00Z")), new([], []), new NoScores());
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
