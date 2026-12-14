using Oggio.Application.Discovery;
using Oggio.Infrastructure.Discovery;

namespace Oggio.Tests;

public class ArenaPolicyTests
{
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
        var source = Registry.Load(true).Sources.Single(s => s.Url.Host == "www.scotiabankarena.com");
        var html = $$"""
            <html><div class="eventItem {{marker}}">
              <span class="m-date__singleDate">Monday / Jan 1, 2029</span>
              <h3 class="title"><a href="/events/detail/future-game">Oranges vs Blues</a></h3>
              <span>{{note}}</span>
              <div class="time"><span class="start">7:30 PM</span></div>
              <a class="tickets onsalenow">Tickets</a></div></html>
            """;
        var results = new LocalVenueAdapter().Parse(source, html).ToArray();
        if (min == null) { Assert.Empty(results); return; }
        var game = Assert.Single(results);
        Assert.Equal(min, game.MinAge);
        Assert.Equal(min == 0, game.FitsAges([16]));
        Assert.True(game.UnknownEnd);
        Assert.Null(game.Price);
        if (min == 0) Assert.Contains("with an adult", game.Audience);
    }
}
