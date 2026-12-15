// Acceptance Test
// Traces to: L2-056, L2-057
// Description: Verify the arena board reader keeps only explicit, corroborated facts and rejects ambiguous, conflicting or restricted evidence.
using System.Text.Json;
using Oggio.Application.Discovery;
using Oggio.Application.Outings;
using Oggio.Domain;
using Oggio.Infrastructure;
using Oggio.Infrastructure.Discovery;

namespace Oggio.Tests;

public class ArenaBoardTests
{
    private static readonly Source Source = CalendarIndexTests.Calendar with
    {
        DetailPath = null, Format = "local-venue", AccompaniedTeamGames = new("https://calendar.example/faq")
    };
    private const string Categories = """
        <a href="/events/category/basketball">Basketball</a>
        <a href="/events/category/hockey">Hockey</a>
        """;
    private const string Club = """<a href="/teams/detail/oranges">Oranges</a>""";
    private static string Game(string slug = "match", string title = "Oranges vs Blues",
        string start = "7:30 PM", string note = "") => $$"""
        <article class="eventItem team">
          <span class="m-date__singleDate">Monday / Jan 1, 2029</span>
          <h3 class="title"><a href="/events/detail/{{slug}}">{{title}}</a></h3>
          <div class="time"><span class="start">{{start}}</span></div>
          <a class="tickets onsalenow">Tickets</a>{{note}}</article>
        """;
    private static readonly Catalog Data = LocalData.Load();
    private static readonly DateTimeOffset Now = new(2028, 12, 31, 16, 0, 0, TimeSpan.Zero);
    private readonly Clock clock = new(Now);
    private readonly FakeFeed store = new();
    private readonly CalendarIndexTests.Pages publisher = new();
    private async Task<Listing[]> Refresh(string nav, string? game = null)
    {
        publisher.Bodies[Source.Url.AbsolutePath] = $"<html>{nav}{game ?? Game()}</html>";
        await new RefreshHandler(store, publisher, [new LocalVenueAdapter(Data)], Data, clock).Handle(new(Source), default);
        return SearchTopics.Include(store.Latest!.Listings, Data);
    }

    [Fact]
    public async Task CorroboratesGamesAcrossCalendarsWithoutImportingExtraSessions()
    {
        var other = Game("other", "Reds vs Greens");
        publisher.Bodies["/events/category/hockey"] = "<h1>Hockey Events</h1>" + Game() + other + "</html>";
        publisher.Bodies["/events/category/basketball"] = "<h1>Basketball Events</h1>" + other + "</html>";
        var result = Assert.Single(await Refresh(Categories + Categories + Club));
        Assert.Contains("Hockey", result.Interests);
        Assert.Contains("Live sports", result.Interests);
        Assert.DoesNotContain("Basketball", result.Interests);
        Assert.Equal(3, publisher.Visits.Count);
        Assert.Equal(3, publisher.Visits.Distinct().Count());
        Assert.Null(result.StartConflict);
    }

    [Theory]
    [InlineData("Our Oranges play in the National Basketball League.", true)]
    [InlineData("Oranges in the Football Club and Basketball Club.", false)]
    [InlineData("A Basketball Team.", false)]
    [InlineData("The Oranges are appearing this season.", false)]
    public async Task UsesNamedLeagueOrClubOnlyWithMatchingTeamAndFixture(string summary, bool known)
    {
        publisher.Bodies["/teams/detail/oranges"] = $"<h1>Oranges</h1><div class=description><p>{summary}</p></div>{Game()}</html>";
        var result = Assert.Single(await Refresh(Club));
        Assert.Equal(known, result.Interests.Contains("Basketball"));
        Assert.Null(result.StartConflict);
        Assert.DoesNotContain(summary, JsonSerializer.Serialize(store.Latest));
    }

    [Theory]
    [InlineData("<a href='https://other.example/events/category/hockey'>Hockey</a>")]
    [InlineData("<a href='/events/category/hockey?x=2'>Hockey</a>")]
    [InlineData("<a href='/events/category/hockey/booking'>Hockey</a>")]
    [InlineData("<a href='/events/category/hockey' rel='nofollow'>Hockey</a>")]
    [InlineData("<a href='/events/category/meetups'>Meetups</a>")]
    [InlineData("<a href='/teams/detail/blues'>Blues</a>")]
    [InlineData("<meta name=robots content=nofollow>" + Club)]
    public async Task StaysWithinVenueScope(string navigation)
    {
        var result = Assert.Single(await Refresh(navigation));
        Assert.DoesNotContain("Hockey", result.Interests);
        Assert.Single(publisher.Visits);
    }

    [Fact]
    public async Task IgnoresDifferentEventLinksAndMissingOrRestrictedSecondaryEvidence()
    {
        var path = "/events/category/hockey";
        var other = Game("alternate-link");
        foreach (var page in new[]
        {
            "<h1>Hockey Events</h1>" + other + "</html>",
            "<h1>Hockey Events</h1>" + Game(),
            "<meta name=robots content=noindex><h1>Hockey Events</h1>" + Game() + "</html>",
            "<h1>Basketball Events</h1>" + Game() + "</html>",
            "<h1>Hockey Events</h1>" + Game(note: "Sold Out") + "</html>",
            new string('x', 524288) + "<h1>Hockey Events</h1>" + Game() + "</html>"
        })
        {
            publisher.Bodies[path] = page;
            var entry = Assert.Single(await Refresh(Categories));
            Assert.Equal("Live sports", entry.Category);
            Assert.Null(entry.StartConflict);
            clock.Advance(TimeSpan.FromHours(2));
        }
    }

    [Fact]
    public async Task ConflictingTimesCannotConfirmOneAnother()
    {
        var path = "/events/category/hockey";
        publisher.Bodies[path] = "<h1>Hockey Events</h1>" + Game(start: "7:00 PM") + "</html>";
        await Refresh(Categories);
        clock.Advance(TimeSpan.FromHours(2));
        var result = Assert.Single(await Refresh(Categories));
        Assert.EndsWith(path, result.StartConflict!.Page);
        Assert.Equal(result.Start.AddMinutes(-30), result.StartConflict.OtherStart);
        Assert.Null(result.VerifiedAt);
        Assert.DoesNotContain("Hockey", result.Interests);
        publisher.Bodies[path] = "<h1>Hockey Events</h1>" + Game() + "</html>";
        clock.Advance(TimeSpan.FromHours(2));
        var updated = Assert.Single(await Refresh(Categories));
        Assert.Null(updated.StartConflict);
        Assert.Null(updated.VerifiedAt);
        clock.Advance(TimeSpan.FromHours(2));
        Assert.NotNull(Assert.Single(await Refresh(Categories)).VerifiedAt);
    }

    [Fact]
    public async Task NoAddedAccessForAgeLimitedGamesOrAmbiguousCategories()
    {
        publisher.Bodies["/events/category/basketball"] = "<h1>Basketball Events</h1>" + Game() + "</html>";
        publisher.Bodies["/events/category/hockey"] = "<h1>Hockey Events</h1>" + Game() + "</html>";
        var result = Assert.Single(await Refresh(Categories));
        Assert.Equal("Live sports", result.Category);
        publisher.Bodies.Remove("/events/category/basketball");
        clock.Advance(TimeSpan.FromHours(2));
        var adult = Assert.Single(await Refresh(Categories, Game(note: "Adults only")));
        Assert.False(adult.FitsAges([13]));
        Assert.DoesNotContain("Hockey", adult.Interests);
        clock.Advance(TimeSpan.FromHours(2));
        Assert.Empty(await Refresh(Categories, Game(note: "<span>Sold</span><b>out</b>")));
    }
}
