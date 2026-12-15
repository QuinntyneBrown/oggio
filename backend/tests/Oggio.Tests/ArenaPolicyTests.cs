// Acceptance Test
// Traces to: L2-044, L2-056
// Description: Verify team-game attendance is an explicit single-venue policy and only unrestricted on-sale games include children.
using Oggio.Application.Discovery;
using Oggio.Infrastructure.Discovery;

namespace Oggio.Tests;

public class ArenaPolicyTests
{
    [Fact]
    public void AccompaniedAttendanceIsAnExplicitSingleVenuePolicy()
    {
        var source = Registry.Load(true).Sources.First(s => s.AccompaniedTeamGames != null);
        static Registry Load(Source source)
        {
            using var bytes = new MemoryStream(System.Text.Json.JsonSerializer.SerializeToUtf8Bytes(new Registry([source])));
            return Registry.Read(bytes);
        }
        Assert.Throws<InvalidDataException>(() => Load(source with { Format = "ical" }));
        Assert.Throws<InvalidDataException>(() => Load(source with { Venues = [] }));
        Assert.Throws<InvalidDataException>(() => Load(source with { AccompaniedTeamGames = new("https://other.example/policy") }));
        Assert.Throws<InvalidDataException>(() => Load(source with { AccompaniedTeamGames = new(source.Url, "/") }));
    }

    [Theory]
    [InlineData("team", "", 0)]
    [InlineData("", "", 18)]
    [InlineData("team", "Adults only", 18)]
    [InlineData("team", "No minors", 18)]
    [InlineData("team", "Ages 12 and up", 18)]
    [InlineData("team", "Must be 16", 18)]
    [InlineData("team", "19+", 19)]
    [InlineData("team", "Sold out", null)]
    public void OnlyUnrestrictedOnSaleTeamGamesIncludeChildren(string marker, string note, int? min)
    {
        var sources = Registry.Load(true).Sources.Where(s => s.AccompaniedTeamGames != null && !s.SinglePage).ToArray();
        Assert.True(sources.Length >= 2);
        var html = $$"""
            <html><div class="eventItem {{marker}}">
              <span class="m-date__singleDate">Monday / Jan 1, 2029</span>
              <h3 class="title"><a href="/events/detail/future-game">Oranges vs Blues</a></h3>
              <span>{{note}}</span>
              <div class="time"><span class="start">7:30 PM</span></div>
              <a class="tickets onsalenow">Tickets</a></div></html>
            """;
        foreach (var source in sources)
        {
            var results = new LocalVenueAdapter().Parse(source, html).ToArray();
            if (min == null) { Assert.Empty(results); continue; }
            var game = Assert.Single(results);
            Assert.Equal(min, game.MinAge);
            Assert.Equal(min == 0, game.FitsAges([16]));
            Assert.Equal(source.Venues.Keys.Single(), game.Provider);
            Assert.Equal(game.Provider, game.Venue);
            Assert.True(game.UnknownEnd);
            Assert.Null(game.Price);
            if (min == 0) Assert.Contains("with an adult", game.Audience);
        }
    }
}
