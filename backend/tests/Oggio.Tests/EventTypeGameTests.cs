// Acceptance Test
// Traces to: L2-056, L2-057
// Description: Verify the event type game reader keeps only explicit, corroborated facts and rejects ambiguous, conflicting or restricted evidence.
using System.Globalization;
using System.Text.Json;
using Oggio.Application.Discovery;
using Oggio.Infrastructure;
using Oggio.Infrastructure.Discovery;

namespace Oggio.Tests;

public class EventTypeGameTests
{
    private static readonly Source League = new("Other", "local-venue", new("https://teams.example/event-type/basketball/"),
        "America/Toronto", true, "https://teams.example/policy", new() { ["Home Court"] = new(44, -79) })
    {
        AccompaniedTeamGames = new("https://teams.example/guests"), SinglePage = true
    };

    internal static string Sample(Source source, DateTimeOffset game, string sport = "Basketball")
    {
        var intro = sport == "Basketball" ? "Tip off" : "Puck drop";
        var slug = sport.ToLowerInvariant();
        var clock = game.ToString("h:mm tt", CultureInfo.InvariantCulture);
        var date = game.ToString("yyyy-M-d'T'HH:mmzzz", CultureInfo.InvariantCulture).Replace("-0", "-");
        var month = game.ToString("MMM", CultureInfo.InvariantCulture);
        var link = new Uri(source.Url, "/events/jays-at-falcons/");
        var script = JsonSerializer.Serialize(new Dictionary<string, string>
        {
            ["@type"] = "Event", ["@id"] = "game_41", ["url"] = link.AbsoluteUri,
            ["name"] = "Falcons VS Jays", ["startDate"] = date,
            ["description"] = $"{intro} at {clock}. Tickets Visitor policy",
            ["eventStatus"] = "https://schema.org/EventScheduled",
            ["eventAttendanceMode"] = "https://schema.org/OfflineEventAttendanceMode"
        });
        return $"""
            <html><body class="tax-event_type term-{slug}">
            <h1>Event Type : {sport}</h1>
            <div class="eventon_list_event evo_eventtop scheduled event no_et" id="game_41"
              itemscope itemtype="https://schema.org/Event" data-time="{game.ToUnixTimeSeconds()}-{game.AddHours(3).ToUnixTimeSeconds()}">
              <div class="evo_event_schema">
                <a itemprop="url" href="{link}"></a><meta itemprop="startDate" content="{date}">
                <meta itemprop="eventStatus" content="https://schema.org/EventScheduled">
                <item itemprop="eventAttendanceMode" itemtype="https://schema.org/OfflineEventAttendanceMode"></item>
                <script type="application/ld+json">{script}</script>
              </div>
              <span class="evcal_event_title" itemprop="name">Falcons VS Jays</span>
              <span class="evo_start"><em>{game:dd}</em><em>{month}</em></span>
              <span class="evo_eventcard_time_t">{clock.Replace(" ", "")}</span>
              <div class="eventon_desc_in" itemprop="description">
                <p>{intro} at {clock}.</p><p><a href="https://tickets.example/team/">Tickets</a></p>
                <p><a href="{source.AccompaniedTeamGames}">Visitor policy</a></p>
              </div>
            </div>
            """;
    }

    private static readonly DateTimeOffset Game = new(2032, 6, 9, 18, 30, 0, TimeSpan.FromHours(-4));
    private static Registry Read(Source source) => Registry.Read(new MemoryStream(
        JsonSerializer.SerializeToUtf8Bytes(new Registry([source]))));

    [Fact]
    public async Task UsesOneConditionalRequestForAWholeCategory()
    {
        var catalog = LocalData.Load();
        var source = Assert.Single(Read(League).Sources);
        var adapter = new LocalVenueAdapter(catalog);
        var page = Sample(source, Game) + "</html>";
        var feed = new FakeFeed { Response = new(page, "one") };
        var clock = new Clock(Game.AddDays(-2));
        var estimate = await CalendarEstimate.Read([source], feed, catalog, clock.GetUtcNow(), default);
        Assert.Equal(1, estimate.PageLimit);
        Assert.Equal(1, estimate.PolicyLimit);
        var handler = new RefreshHandler(feed, feed, [adapter], catalog, clock);
        await handler.Handle(new(source), default);
        var entry = Assert.Single(feed.Latest!.Listings);
        Assert.Equal(Game, entry.Start);
        Assert.Equal("Home Court", entry.Venue);
        Assert.Equal("Live sports · Basketball", entry.Category);
        var searchable = Assert.Single(Oggio.Application.Outings.SearchTopics.Include([entry], catalog));
        Assert.Contains("Live sports", searchable.Interests);
        Assert.Contains("Basketball", searchable.Interests);
        Assert.True(entry.FitsAges([11, 16]));
        Assert.True(entry.UnknownEnd);
        Assert.Null(entry.Price);
        Assert.Equal("one", feed.Latest.Tag);
        Assert.Equal(1, feed.Reads);
        clock.Advance(TimeSpan.FromHours(2));
        feed.Response = new(null);
        await handler.Handle(new(source), default);
        Assert.Equal(clock.GetUtcNow(), feed.Latest.CheckedAt);
        Assert.Equal(2, feed.Reads);
        Assert.Single(await adapter.Games(source, page, ["Basketball"], _ => throw new InvalidOperationException()));
    }

    [Fact]
    public void RequiresReviewedCategoryAndGuestAdmission()
    {
        Assert.Throws<InvalidDataException>(() => Read(League with { AccompaniedTeamGames = null }));
        Assert.Throws<InvalidDataException>(() => Read(League with { Url = new("https://teams.example/all/") }));
        Assert.Throws<InvalidDataException>(() => Read(League with { Venues = [] }));
        var adapter = new LocalVenueAdapter(LocalData.Load());
        Assert.Throws<InvalidDataException>(() => adapter.Parse(League, Sample(League, Game, "Hockey") + "</html>"));
    }

    [Theory]
    [InlineData(">Falcons VS Jays<", ">Falcons VS Hawks<")]
    [InlineData("6:30PM", "7:30PM")]
    [InlineData("6:30 PM.", "6:45 PM.")]
    [InlineData("09</em>", "19</em>")]
    [InlineData("Jun</em>", "Jul</em>")]
    [InlineData("EventScheduled", "EventCancelled")]
    [InlineData("EventScheduled\">", "EventPostponed\">")]
    [InlineData("OfflineEvent", "OnlineEvent")]
    [InlineData("Visitor policy", "No minors")]
    [InlineData("Visitor policy", "Sold out")]
    [InlineData("example/guests", "example/other-policy")]
    [InlineData("https://tickets.example", "http://tickets.example")]
    [InlineData("teams.example/events/", "other.example/events/")]
    [InlineData("data-time=\"", "data-time=\"9")]
    [InlineData("class=\"evo_start\"", "hidden class=\"evo_start\"")]
    [InlineData("scheduled event no_et", "scheduled event")]
    public void RejectsConflictingOrRestrictedCards(string before, string after)
    {
        var adapter = new LocalVenueAdapter(LocalData.Load());
        var html = Sample(League, Game) + "</html>";
        Assert.Contains(before, html);
        Assert.Empty(adapter.Parse(League, html.Replace(before, after)));
    }

    [Fact]
    public void ACancelledCardCannotLeaveAnEarlierCopyBookable()
    {
        var adapter = new LocalVenueAdapter(LocalData.Load());
        var valid = Sample(League, Game);
        var changed = valid[valid.IndexOf("<div class=", StringComparison.Ordinal)..]
            .Replace("game_41", "game_52").Replace("EventScheduled", "EventCancelled");
        Assert.Empty(adapter.Parse(League, valid + changed + "</html>"));
    }

    [Fact]
    public void RejectsAnOffsetThatDoesNotMatchTheLocalClockEvenWhenTheEpochAgrees()
    {
        var adapter = new LocalVenueAdapter(LocalData.Load());
        Assert.Empty(adapter.Parse(League, Sample(League, Game.ToOffset(TimeSpan.FromHours(-5))) + "</html>"));
    }
}
