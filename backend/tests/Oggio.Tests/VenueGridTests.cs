// Acceptance Test
// Traces to: L2-056, L2-057
// Description: Verify the venue grid reader keeps only explicit, corroborated facts and rejects ambiguous, conflicting or restricted evidence.
using Oggio.Application.Discovery;
using Oggio.Domain;
using Oggio.Infrastructure.Discovery;

namespace Oggio.Tests;

public class VenueGridTests
{
    private static readonly Source Board = CalendarIndexTests.Calendar with { Format = "local-venue" };
    private const string Tile = """
        <li class="block block--event">
          <a class="block__img" aria-label="Owls vs Hawks" href="/events/opening/"></a>
          <div class="block__info">
           <h4 class="block__title"><a href="/events/opening/">Owls vs Hawks</a></h4>
           <p class="block__partner">Hall</p>
           <p class="block__date">March 1, 2032</p>
           <a class="btn btn__map" href="https://maps.example/place">(Map)</a>
          </div>
        </li>
        """;

    private static string Calendar(string cards) => $"""
        <main><div class="grid__blocks"><ul class="list__blocks">{cards}</ul></div></main>
        <aside><a href="/events/tour/">Other activities</a></aside></html>
        """;
    private static CalendarLink[] Index(string cards) => new CalendarIndex().Details(Board, Calendar(cards));

    [Fact]
    public void AvoidsOffsiteSuggestionsAndUnrelatedDetailsWhenAProgrammeGridNamesTheVenue()
    {
        var link = Assert.Single(Index(Tile + Tile.Replace("Hall", "Indoor rink").Replace("/opening/", "/other/")));
        Assert.Equal("/events/opening/", link.Url.AbsolutePath);
        Assert.Equal(new DateOnly(2032, 3, 1), link.Day);
        Assert.False(link.PublishesSchedule());
        var start = new DateTimeOffset(2032, 3, 2, 0, 30, 0, TimeSpan.Zero);
        var item = new Listing("Owls vs Hawks", start, start.AddHours(2), "Hall", 43.6, -79.6,
            link.Url.AbsoluteUri, null, 0, 120, [], null);
        Assert.True(link.Matches(item));
        Assert.False(link.Matches(item with { Start = start.AddDays(-1) }));
        Assert.False(link.Matches(item with { Venue = "Arena" }));
        Assert.False(link.Matches(item with { Title = "Owls vs Bears" }));
    }

    [Fact]
    public async Task RequestsOnlyTheNextThirtyLocalDaysAndUsesTheDetailTime()
    {
        var board = Board with { Url = new("https://tourismhamilton.com/partner/hall/") };
        var pages = new CalendarIndexTests.Pages();
        var store = new FakeFeed();
        var clock = new Clock(new DateTimeOffset(2032, 3, 2, 0, 0, 0, TimeSpan.Zero));
        var handler = new RefreshHandler(store, pages, [new LocalVenueAdapter()],
            Infrastructure.LocalData.Load(), clock, new CalendarIndex());
        var ended = Tile.Replace("/opening/", "/earlier/").Replace("March 1", "February 29");
        var boundary = Tile.Replace("/opening/", "/boundary/").Replace("March 1", "March 30");
        var later = Tile.Replace("/opening/", "/later/").Replace("March 1", "March 31");
        pages.Bodies[board.Url.AbsolutePath] = Calendar(ended + Tile + Tile + boundary + later);
        pages.Bodies["/events/opening/"] = """
            <h1 class="banner__title-content">Owls vs Hawks</h1>
            <a href="/events-calendar/category/sports">Sports</a>
            <h2 class="info__date">March 1, 2032<br>8:00 pm</h2>
            <a href="/partner/hall">Hall</a></html>
            """;
        pages.Bodies["/events/boundary/"] = pages.Bodies["/events/opening/"];
        await handler.Handle(new(board), default);
        Assert.Equal([board.Url.AbsolutePath, "/events/opening/", "/events/boundary/"],
            pages.Visits.Select(uri => uri.AbsolutePath));
        var item = Assert.Single(store.Latest!.Listings);
        Assert.Equal(new DateTimeOffset(2032, 3, 2, 1, 0, 0, TimeSpan.Zero), item.Start);
        Assert.False(item.FitsAges([15]));
    }

    [Fact]
    public void ConflictingDatesForTheSamePathDoNotPickTheFirst()
    {
        Assert.Empty(Index(Tile + Tile.Replace("March 1", "March 2")));
        var cancelled = Tile.Replace("Owls vs Hawks", "Owls vs Hawks (cancelled)");
        Assert.Empty(Index(Tile + cancelled));
        Assert.Empty(Index(cancelled + Tile + Tile));
        Assert.Empty(Index(Tile + Tile.Replace("aria-label=\"Owls vs Hawks\"", "aria-label=\"Another show\"")));
    }

    [Theory]
    [InlineData("March 1, 2032", "March 1")]
    [InlineData("March 1, 2032", "February 30, 2032")]
    [InlineData("aria-label=\"Owls vs Hawks\"", "aria-label=\"Another game\"")]
    [InlineData("class=\"block__img\"", "class=\"block__img\" rel=\"nofollow\"")]
    [InlineData("<a href=", "<a rel=\"nofollow\" href=")]
    [InlineData("Hall", "Unknown place")]
    public void AmbiguousCardsAreNeverReplacedBySidebarLinks(string from, string to)
    {
        var bad = Tile.Replace(from, to);
        Assert.NotEqual(Tile, bad);
        Assert.Empty(Index(bad));
    }
}
