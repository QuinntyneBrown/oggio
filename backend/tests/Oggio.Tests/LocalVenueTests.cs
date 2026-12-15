// Acceptance Test
// Traces to: L2-056, L2-057
// Description: Verify the local venue reader keeps only explicit, corroborated facts and rejects ambiguous, conflicting or restricted evidence.
using System.Text.Json;
using Oggio.Application.Discovery;
using Oggio.Application.Outings;
using Oggio.Domain;
using Oggio.Infrastructure;
using Oggio.Infrastructure.Discovery;
using Xunit.Abstractions;

namespace Oggio.Tests;

public class LocalVenueTests(ITestOutputHelper output)
{
    private static readonly Source[] Sources = Registry.Load(includeLocal: true).Sources
        .Where(s => s.Format == "local-venue").ToArray();

    private static string Game(string date, string time, string name) => $"""
        <div class="eventItem"><span class="m-date__singleDate">{date}</span>
        <h3 class="title"><a href="/events/detail/game">{name}</a></h3>
        <div class="time"><span class="start">{time}</span></div><a class="tickets onsalenow">Tickets</a></div>
        """;

    private static string Night(string date, string time, string title, string venue) => $"""
        <section aria-labelledby="d-{date}"><article><span>Headliner</span>
        <p>{time}</p><h3><a href="/events/show-{date}">{title}</a></h3><p><span>{venue}</span></p></article></section>
        """;

    private static readonly Dictionary<string, string> Examples = new()
    {
        ["caacentre.com"] = EventTypeGameTests.Sample(Sources.Single(s => s.Url.Host == "caacentre.com"),
            new(2026, 12, 20, 14, 0, 0, TimeSpan.FromHours(-5)), "Hockey"),
        ["www.scotiabankarena.com"] =
            Game("Friday / Dec 18, 2026", "7:30 PM", "Toronto Raptors vs Golden State Warriors") +
            Game("Saturday / Dec 19, 2026", "7:00 PM", "Toronto Maple Leafs vs Tampa Bay Lightning"),
        ["www.coca-colacoliseum.com"] =
            Game("Tuesday / Dec 22, 2026", "7:00 PM", "Tigers vs Owls").Replace("eventItem", "eventItem team"),
        ["tonightlife.co"] =
            Night("2026-12-19", "9 p.m.", "TroyBoi: Hear2Move", "Phoenix Concert Theatre") +
            Night("2026-12-19", "10 p.m.", "Ian Asher", "Rebel<!-- -->, Port Lands") +
            Night("2026-12-26", "10 p.m.", "ØTTA: Boxing Day Special", "Coda"),
        ["tourismhamilton.com-performance"] = """
            <h1 class="banner__title-content">Andrea Bocelli</h1>
            <a href="/events-calendar/category/music">Music</a>
            <h2 class="info__date">December 19, 2026<br>8:00 pm</h2><a href="/partner/arena">TD Coliseum</a>
            """,
        ["tourismhamilton.com"] = """
            <h1 class="banner__title-content">Hamilton Havoc vs. Toronto Sceptres</h1>
            <a href="/events-calendar/category/sports">Sports</a>
            <h2 class="info__date">December 26, 2026<br>7:00 pm</h2><a href="/partner/arena">TD Coliseum</a>
            """,
        ["www.destinationtoronto.com"] = "<script>self.__next_f.push([1," + JsonSerializer.Serialize("""
            3d:["$","$L42",null,{"events":[
            {"title":"Leafs VIP Guided Tour of Scotiabank Arena with alumni Wendel Clark","venue":"Scotiabank Arena","slug":"vip","coordinates":{"lat":43.6439,"lng":-79.3783},"categories":["tours"],"startDate":"2026-12-19T18:00:00Z","endDate":"2027-02-16T19:00:00Z"},
            {"title":"Jason Ross Presents: The True North Tour","description":"19+","venue":"History Toronto","slug":"dance","coordinates":{"lat":43.6668,"lng":-79.3135},"categories":["live-music"],"startDate":"2026-12-20T01:00:00Z"},
            {"title":"ØTTA | Boxing Day Special","description":"19+","venue":"CODA","slug":"boxing","coordinates":{"lat":43.6654,"lng":-79.4115},"categories":["live-music"],"startDate":"2026-12-27T03:00:00Z","endDate":"2026-12-27T02:00:00Z"}
            ]}]
            """, new JsonSerializerOptions { Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping }) + "])</script>"
    };

    [Fact]
    public Task SportsAndConcertIngest()
    {
        // The archived six-response replay predates the one-page arena.
        // Include the new synthetic game only when using synthetic pages.
        var examples = Environment.GetEnvironmentVariable("OGGIO_VENUE_REPLAY") == null;
        var inputs = examples ? Sources : Sources.Where(s => !s.SinglePage).ToArray();
        return CalendarReplay.Run(inputs, Examples, "OGGIO_VENUE", (items, travel, catalog, now, run, runs) =>
        {
            var origin = Place.Find("Mississauga", catalog)!;
            var all = LiveLineup.Find(origin, items, travel, now, catalog);
            var featured = all.Where(x => LiveLineup.Highlight(x.Event)).ToArray();
            Assert.Equal(featured, all.Take(featured.Length));
            Listing Match(int day, int hour, string title, string venue, int minute = 0)
            {
                var instant = new DateTimeOffset(2026, 12, day, hour, minute, 0, TimeSpan.FromHours(-5));
                var match = Assert.Single(all, x => x.Event.Start == instant && x.Event.Venue == venue &&
                    x.Event.Title.Contains(title, StringComparison.OrdinalIgnoreCase));
                Assert.Contains(match, featured);
                Assert.InRange(match.Minutes, 1, 120);
                Assert.True(match.Event.FitsAges([]));
                Assert.Equal(match.Event.Audience?.Contains("with an adult") == true, match.Event.FitsAges([10]));
                Assert.True(Facts.PublicLink(match.Event.Url));
                return match.Event;
            }
            Match(18, 19, "Raptors vs Golden State Warriors", "Scotiabank Arena", 30);
            Assert.True(Match(19, 13, "Wendel Clark", "Scotiabank Arena").UnknownEnd);
            Match(19, 19, "Maple Leafs vs Tampa Bay Lightning", "Scotiabank Arena");
            Match(19, 20, "Andrea Bocelli", "TD Coliseum");
            Match(19, 20, "Jason Ross", "HISTORY");
            Match(19, 21, "TroyBoi", "The Phoenix Concert Theatre");
            Match(19, 22, "Ian Asher", "REBEL");
            if (examples)
                Assert.True(Match(20, 14, "Falcons VS Jays", "CAA Centre").UnknownEnd);
            Match(26, 19, "Hamilton Havoc vs. Toronto Sceptres", "TD Coliseum");
            Assert.Equal(19, Match(26, 22, "ØTTA", "CODA").MinAge);
            if (run == 1 || run % 50 == 0 || run == runs)
                output.WriteLine($"Pass {run}: {items.Length} stored, {all.Length} in range, expected highlights present.");
        });
    }

    [Theory]
    [InlineData("www.scotiabankarena.com", "onsalenow", "soldout", 0)]
    [InlineData("www.scotiabankarena.com", "Friday", "Monday", 1)]
    [InlineData("www.scotiabankarena.com", "/events/detail/game", "https://other.example/game", 0)]
    [InlineData("www.coca-colacoliseum.com", "/events/detail/game", "#other", 0)]
    [InlineData("www.coca-colacoliseum.com", "/events/detail/game", "", 0)]
    [InlineData("www.coca-colacoliseum.com", "/events/detail/game", "/events", 0)]
    [InlineData("tonightlife.co", "Headliner", "Weekly", 0)]
    [InlineData("tonightlife.co", "show-2026", "show-2027", 0)]
    [InlineData("tourismhamilton.com", "TD Coliseum", "Other venue", 0)]
    [InlineData("tourismhamilton.com", "Hamilton Havoc", "Postponed", 0)]
    [InlineData("www.destinationtoronto.com", "43.6668", "44.6668", 2)]
    [InlineData("www.destinationtoronto.com", "Jason Ross", "Sold Out", 2)]
    public void RejectsConflicts(string host, string from, string to, int expected)
    {
        var source = Sources.Single(s => s.Url.Host == host);
        var events = new LocalVenueAdapter().Parse(source, Examples[host].Replace(from, to) + "</html>");
        Assert.Equal(expected, events.Count());
    }

    [Fact]
    public void ReadsIndependentCalendarRecordsWithoutRunningPageCode()
    {
        var source = Sources.Single(s => s.Url.Host == "www.destinationtoronto.com");
        const string show = """
            f:["$","$K",null,{"events":[{"title":"Late concert","venue":"Stage","slug":"show","coordinates":{"lat":43.61,"lng":-79.59},"categories":["live-music"],"startDate":"2032-08-12T19:00:00Z"}]}]
            """;
        static string Page(string body) => "<script>self.__next_f.push([1," + JsonSerializer.Serialize(body) + "]);</script></html>";
        var parser = new LocalVenueAdapter();
        var result = parser.Parse(source, Page("13:I[13]\n" + show + "\n2:[1,2]\n"));
        Assert.Equal("Late concert", Assert.Single(result).Title);
        Assert.Throws<InvalidDataException>(() => parser.Parse(source, Page("ignored:" + show)));
        Assert.Throws<InvalidDataException>(() => parser.Parse(source, Page(show[..^2])));
        Assert.Throws<InvalidDataException>(() => parser.Parse(source, Page(show).Replace("]);</script>", "]);runMore()</script>")));
    }

    [Fact]
    public void FamilyScreeningsNeedACompleteIndividualTimeAndCompatibleAudience()
    {
        var source = Sources.Single(s => s.Url.Host == "www.destinationtoronto.com");
        var parser = new LocalVenueAdapter();
        Listing? Film(string details, string end = "2032-08-12T19:00:00Z", string topic = "event-kids-family")
        {
            var entry = new
            {
                title = "Moon adventures", slug = "summer-film", description = details, venue = "Screen 3",
                coordinates = new { lat = 43.66, lng = -79.45 }, categories = new[] { "film-media", topic },
                startDate = "2032-08-12T17:00:00Z", endDate = end
            };
            var frame = "4f:" + JsonSerializer.Serialize(new object?[] { "$", "$K", null, new { events = new[] { entry } } });
            var page = "<script>self.__next_f.push([1," + JsonSerializer.Serialize(frame) + "])</script></html>";
            return parser.Parse(source, page).SingleOrDefault();
        }
        var screening = Film("Sing along with the whole family.")!;
        Assert.Equal("Movies", screening.Category);
        Assert.True(screening.FitsAges([12, 13]));
        Assert.False(screening.UnknownEnd);
        foreach (var detail in new[] { "Ages 12+", "18+", "Adults only", "No minors" })
            Assert.False(Film(detail)!.FitsAges([8]));
        Assert.Null(Film("All ages", "2032-08-14T17:00:00Z"));
        Assert.Null(Film("$b3"));
        Assert.Null(Film(""));
        Assert.Null(Film("Virtual screening for all ages"));
        Assert.Null(Film("Family day", topic: "unclassified"));
        Assert.Null(Film("Cancelled"));
    }

    [Fact]
    public void LocalOnlyAndRespectsNoIndex()
    {
        Assert.DoesNotContain(Registry.Load().Sources, s => s.Format == "local-venue");
        var parser = new LocalVenueAdapter();
        foreach (var source in Sources)
        {
            var page = Examples[source.Url.Host];
            Assert.Throws<InvalidDataException>(() => parser.Parse(source, page).ToArray());
            Assert.Empty(parser.Parse(source, "<meta name=robots content=noindex>" + page + "</html>"));
        }
    }

    [Fact]
    public void NoPriceCeilingAndExcludesConflictingAgesRangeAndDates()
    {
        var now = new DateTimeOffset(2026, 12, 14, 14, 0, 0, TimeSpan.Zero);
        var catalog = LocalData.Load();
        var game = new Listing("Game", now.AddDays(5), now.AddDays(5).AddHours(3), "Arena", 43.64, -79.38,
            "https://arena.example/game", 10000m, 18, 120, [], null, Category: "Live sports");
        var result = LiveLineup.Find(Place.Find("Mississauga", catalog)!, [
            game, game with { Title = "Far", Latitude = 45 }, game with { Title = "Older", MinAge = 30 },
            game with { Title = "Younger", MaxAge = 35 },
            game with { Title = "Later", Start = now.AddDays(14), End = now.AddDays(14).AddHours(1) }
        ], new StraightLine(catalog), now, catalog);
        Assert.Equal(game, Assert.Single(result).Event);
    }
}
