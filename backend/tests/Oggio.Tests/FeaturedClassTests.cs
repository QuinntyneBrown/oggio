// Acceptance Test
// Traces to: L2-056, L2-057
// Description: Verify the featured class reader keeps only explicit, corroborated facts and rejects ambiguous, conflicting or restricted evidence.
using System.Globalization;
using System.Text.Json;
using Oggio.Application.Discovery;
using Oggio.Application.Outings;
using Oggio.Domain;
using Oggio.Infrastructure;
using Oggio.Infrastructure.Discovery;

namespace Oggio.Tests;

public class FeaturedClassTests
{
    private static readonly Source Board = CalendarIndexTests.Calendar with
    {
        Format = "local-classes", Url = new("https://maker.example/"), DetailPath = "/lessons/",
        Series = new(["kids", "youth"], []) { FeaturedClasses = true },
        Venues = new() { ["Loft Studio, Fairview, Kingston"] = new(44.2, -76.5, "Loft Studio") { Street = "7 High Street" } }
    };
    private static readonly Source Detail = Board with { Url = new(Board.Url, "/lessons/colour-lab/") };
    private static readonly DateOnly First = new(2032, 2, 24);
    private static readonly DateOnly Day = First.AddDays(5);
    private static readonly Catalog Catalog = LocalData.Load();
    private readonly ClassCalendar reader = new(Catalog, new Clock(new(2032, 2, 24, 8, 0, 0, TimeSpan.Zero)));

    private static string Front(DateOnly day, bool includeYear = false)
    {
        var date = day.ToString(includeYear ? "dddd, MMMM d, yyyy" : "dddd, MMMM d", CultureInfo.InvariantCulture);
        return $"""
            <html><link rel=canonical href="{Board.Url}">
            <section><h2>❄ Colour <span>lab</span></h2><span>Ages 5–9</span>
            <div><h3>Paper art</h3><h3>Science experiments</h3></div>
            <div><strong>{date}</strong></div><div>1:15 PM – 2:45 PM</div>
            <div>📍 Loft Studio, Fairview, Kingston</div><div>$17.50 per child</div>
            <a href="/lessons/colour-lab/">Register</a></section>
            <footer>Other courses from $5.00 for ages 2-5</footer></html>
            """;
    }

    private static string Page(DateOnly day, string offset = "-05:00")
    {
        var iso = day.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        var date = day.ToString("MMMM d, yyyy", CultureInfo.InvariantCulture);
        return $$"""
            <html><link rel=canonical href="{{Detail.Url}}">
            <script type="application/ld+json">[{"@type":"Event","url":"{{Detail.Url}}","name":"Colour lab","description":"",
            "startDate":"{{iso}}T13:15:00{{offset}}","endDate":"{{iso}}T14:45:00{{offset}}",
            "eventStatus":"https://schema.org/EventScheduled","eventAttendanceMode":"https://schema.org/OfflineEventAttendanceMode",
            "offers":[{"@type":"Offer","price":"17.50","priceCurrency":"CAD","url":"{{Detail.Url}}",
            "availability":"InStock","validFrom":"2031-12-15T00:00:00Z","validThrough":"{{iso}}T02:00:00Z"}]}]</script>
            <main class=tribe-events-single><h1>Colour lab</h1>
            <div class=tribe-events-schedule><span class=tribe-event-date-start>{{date}} @ 1:15 PM</span> -
            <span class=tribe-event-time>2:45 PM</span><span class=tribe-events-cost>$17.50</span></div>
            <div class=tribe-events-single-event-description><img src="never-load.png"></div>
            <abbr class=tribe-events-start-date title="{{iso}}">{{date}}</abbr>
            <div class=tribe-events-start-time title="{{iso}}">1:15 PM - 2:45 PM</div>
            <span class=tribe-events-event-cost>$17.50</span>
            <div class=tribe-tickets__tickets-item>
            <p class=tribe-tickets__tickets-item-extra-price>$ 17.50</p>
            <div class=tribe-tickets__tickets-item-extra-available>4 available</div></div></main></html>
            """;
    }

    private CalendarLink Card => Assert.Single(reader.Index(Board, Front(Day), First).Series);

    [Theory]
    [InlineData(2032, 2, 29, "-05:00")]
    [InlineData(2033, 3, 13, "-04:00")]
    [InlineData(2034, 11, 5, "-05:00")]
    [InlineData(2035, 1, 2, "-05:00")]
    public void MatchesAnotherYearLeapDayAndBothClockChanges(int year, int month, int number, string offset)
    {
        var day = new DateOnly(year, month, number);
        foreach (var withYear in new[] { false, true })
        {
            var card = Assert.Single(reader.Index(Board, Front(day, withYear), day.AddDays(-5)).Series);
            var row = Assert.Single(reader.Sessions(Detail, card, Page(day, offset)));
            Assert.Equal("Loft Studio", row.Venue);
            Assert.Equal(new TicketQuote(17.50m, 17.50m, "per child"), row.TicketQuote);
            Assert.Equal((5, 9, true), (row.MinAge, row.MaxAge, row.ChildRequired));
            Assert.Equal(TimeSpan.FromMinutes(90), row.End - row.Start);
            Assert.True(card.Matches(row));
            Assert.Equal(day.ToDateTime(new(2, 0)), row.RegisterBy!.Value.UtcDateTime);
            Assert.True(row.RegistrationClosed(row.RegisterBy.Value));
            var stored = Verification.Check(null, [row], row.Start.AddDays(-5), Catalog);
            var found = Assert.Single(SearchTopics.Include(stored, Catalog));
            Assert.Contains("Science", found.Interests);
            Assert.Contains("Crafts", found.Interests);
        }
    }

    [Fact]
    public void RejectsUnsafeOrAmbiguousReferralsAndChangedEvidence()
    {
        foreach (var (before, after) in new[]
        {
            ("<section>", "<section hidden>"), ("<div>📍", "<div hidden>📍"),
            ("<a href", "<a rel=nofollow href"), ("Register", "Sold out"),
            ("/lessons/", "https://other.example/lessons/"), ("/lessons/", "/checkout/"),
            ("colour-lab/", "colour-lab/?add-to-cart=4"), ("Register", "Ages 8+"),
            ("Ages 5–9", "Families"), ("1:15 PM", "2:15 AM and 1:15 PM"),
            ("per child", "per group"), ("Kingston", "Ottawa"), ("February 29", "February 29, 2028"),
            ("Sunday", "Tuesday"), ("<h3>Paper art", "<h2>Other</h2><h3>Paper art"),
            ("</section>", "<a href='/lessons/drawing/'>Other course</a></section>")
        })
        {
            Assert.Contains(before, Front(Day));
            Assert.Empty(reader.Index(Board, Front(Day).Replace(before, after), First).Series);
        }
        Assert.Empty(reader.Index(Board, Front(Day), Day.AddDays(-30)).Series);
        var revised = Assert.Single(reader.Index(Board, Front(Day).Replace("Paper art", "Chess"), First).Series);
        Assert.NotEqual(JsonSerializer.Serialize(Card.Evidence()), JsonSerializer.Serialize(revised.Evidence()));
    }

    [Fact]
    public void RequiresTheSameVisibleAndStructuredOffer()
    {
        var card = Card;
        foreach (var (before, after) in new[]
        {
            ("<h1>", "<h1 hidden>"), ("Colour lab</h1>", "Something else</h1>"),
            ("@ 1:15", "@ 1:45"), ("2:45 PM</span>", "4:45 PM</span>"),
            ("$ 17.50", "$ 18.50"), ("$17.50", "$22.25"), ("CAD", "USD"),
            ("4 available", "0 available"), ("4 available", "4 available, waitlist only"),
            ("4 available", "4 available for ages 12+"), ("4 available", "4 available for a virtual workshop"),
            ("<img", "Reservation closed. <img"), ("<main ", "<div class=tribe-events-single></div><main "),
            ("title=\"2032", "title=\"2033"), ("T13:15", "T13:45"), ("-05:00", "-04:00"),
            ("InStock", "SoldOut"), ("EventScheduled", "EventCancelled"), ("OfflineEvent", "OnlineEvent"),
            ("T02:00:00Z", "T23:00:00Z"), ("2031-12-15", "2032-02-28"),
            ("2032-02-29T02:00", "2032-02-23T02:00"), ("\"17.50\"", "\"18.00\""),
            ("\"price\":", "\"price\":\"15\",\"price\":"), ("\"offers\"", "\"location\":{},\"offers\""),
            ("\"offers\"", "\"typicalAgeRange\":\"12-18\",\"offers\""), ("[{", "malformed[{")
        })
        {
            Assert.Contains(before, Page(Day));
            Assert.Empty(reader.Sessions(Detail, card, Page(Day).Replace(before, after)));
        }
        Assert.Empty(reader.Sessions(Detail, card, Page(Day.AddYears(1))));
    }

    [Fact]
    public async Task RechecksOnlyTheLinkedPageAndRemovesExpiredOffers()
    {
        var pages = new CalendarIndexTests.Pages();
        var store = new FakeFeed();
        var clock = new Clock(new DateTimeOffset(2032, 2, 28, 12, 0, 0, TimeSpan.Zero));
        pages.Bodies[Board.Url.AbsolutePath] = Front(Day);
        pages.Bodies[Detail.Url.AbsolutePath] = Page(Day);
        var refresh = new RefreshHandler(store, pages, [new ClassCalendar(Catalog, clock)], Catalog, clock, new CalendarIndex());
        await refresh.Handle(new(Board), default);
        var row = Assert.Single(store.Latest!.Listings);
        Assert.Contains("Science", row.Interests);
        Assert.Equal([Board.Url, Detail.Url], pages.Visits);
        await refresh.Handle(new(Board), default);
        Assert.Equal(2, pages.Visits.Count);
        Assert.Single(Verification.Merge([store.Latest], row.RegisterBy!.Value.AddSeconds(-1)));
        clock.Advance(row.RegisterBy.Value - clock.GetUtcNow());
        Assert.Empty(Verification.Merge([store.Latest], clock.GetUtcNow()));
        await refresh.Handle(new(Board), default);
        Assert.Equal([Board.Url, Detail.Url, Board.Url, Detail.Url], pages.Visits);
        Assert.Empty(store.Latest.Listings);
    }

    [Fact]
    public async Task RestrictsTheReviewedPathAndBudget()
    {
        var plan = await CalendarEstimate.Read([Board], null, Catalog, DateTimeOffset.UtcNow, default);
        Assert.Equal(3, plan.PageLimit);
        Assert.Equal(4, plan.RequestLimit);
        Assert.DoesNotContain(Registry.Load().Sources, s => s.Series?.FeaturedClasses == true);
        foreach (var source in new[]
        {
            Board with { Format = "local-timetable" }, Board with { DetailPath = "/" },
            Board with { Url = Detail.Url }, Board with { DetailPath = "/lessons/?order/" },
            Board with { Series = new(["child"], []) }
        })
        {
            using var input = new MemoryStream(JsonSerializer.SerializeToUtf8Bytes(new Registry([source])));
            Assert.Throws<InvalidDataException>(() => Registry.Read(input));
        }
    }
}
