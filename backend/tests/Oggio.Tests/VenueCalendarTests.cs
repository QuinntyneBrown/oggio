// Acceptance Test
// Traces to: L2-056, L2-057
// Description: Verify the venue calendar reader keeps only explicit, corroborated facts and rejects ambiguous, conflicting or restricted evidence.
using System.Text.Json;
using Oggio.Application.Discovery;
using Oggio.Infrastructure.Discovery;

namespace Oggio.Tests;

public class VenueCalendarTests
{
    private static readonly VenueCalendar Venue = new("Hall", "123 Main Street",
        new("https://www.mississauga.ca/places/hall/"), "/whats-on/listings/");
    private static readonly CalendarGuide Guide = new(new("https://travel.example/"),
        "https://travel.example/terms", true, "/visiting/season-") { VenueCalendar = Venue };
    private static readonly Source Source = CalendarIndexTests.Calendar with
    {
        Format = "local-program", Url = new("https://www.mississauga.ca/arts/"),
        Terms = "https://www.mississauga.ca/terms/", Guide = Guide
    };

    private const string Original = "/events/old-route/?eventdate=2032-05-08T12%3A00%3A00&schedule=365";
    private const string Current = "/whats-on/listings/garden/?eventdate=2032-05-08T12:00:00&schedule=365";
    private const string Link = "<p>At the Hall <a href='https://www.mississauga.ca" + Original + "'>Plant fair</a></p></html>";
    private const string Card = "<a href='" + Current + "'>Plant fair</a>";
    private const string Index = "<link rel='canonical' href='https://www.mississauga.ca/places/hall/'><h1>Hall</h1>" + Card + "</html>";
    private const string Programme = """
        <link rel="canonical" href="https://www.mississauga.ca/events/other/">
        <h1 class="event-title">Plant fair</h1>
        <section class="event-content"><p>Bring the whole family to the garden.</p></section>
        <div aria-label="Event location"><a>Hall</a></div>
        <div aria-label="Event date">Saturday, May 8, 2032</div>
        <div aria-label="Event time">12:00 p.m. - 4:30 p.m.</div>
        <script type="application/ld+json">
        {"@type":"Event","name":"Plant fair","startDate":"2032-05-08T12:00:00","endDate":"2032-05-08T16:30:00",
         "eventStatus":"https://schema.org/EventScheduled","eventAttendanceMode":"https://schema.org/OfflineEventAttendanceMode",
         "location":{"@type":"Place","name":"Hall","address":{"@type":"PostalAddress","streetAddress":"123 Main Street"}}}
        </script></html>
        """;
    private static string Detail => Programme.Replace("/events/other/", Current);
    private static readonly DateTimeOffset Now = new(2032, 5, 2, 16, 0, 0, TimeSpan.Zero);

    private static async Task<(CalendarIndexTests.Pages Pages, FakeFeed Store)> Run(
        string index = Index, string link = Link, string? programme = null)
    {
        var pages = new CalendarIndexTests.Pages();
        pages.Bodies["/arts/"] = "<h1>Arts</h1></html>";
        pages.Bodies["/"] = "<a href='/visiting/season-spring/'>Season guide</a></html>";
        pages.Bodies["/visiting/season-spring/"] = link;
        pages.Bodies["/places/hall/"] = index;
        pages.Bodies[Original] = "<h1 class='event-title'>Other activity</h1></html>";
        pages.Bodies[Current] = programme ?? Detail;
        var store = new FakeFeed();
        var handler = new RefreshHandler(store, pages, [new LocalProgramAdapter()], Infrastructure.LocalData.Load(),
            new Clock(Now), new CalendarIndex());
        await handler.Handle(new(Source), default);
        return (pages, store);
    }

    [Fact]
    public async Task ReplacesOnlyTheLinkWhoseScheduleTitleAndLocationAreCorroborated()
    {
        var (pages, store) = await Run(Index.Replace(Card, Card + "<h1 class='venue-name'> Hall </h1>" + Card));
        Assert.Equal(5, pages.Visits.Count);
        Assert.Equal(Current, pages.Visits.Last().PathAndQuery);
        Assert.Equal(0, store.Latest!.Details!.Failed);
        var item = Assert.Single(store.Latest.Listings);
        Assert.Equal("Plant fair", item.Title);
        Assert.Equal("Hall", item.Venue);
        Assert.Equal(Now.AddDays(6), item.Start);
        Assert.Equal(item.Start.AddHours(4.5), item.End);
        Assert.Equal("https://www.mississauga.ca" + Current, item.Url);
        Assert.Null(item.Price);
        var cost = await CalendarEstimate.Read([Source], null, Infrastructure.LocalData.Load(), Now, default);
        Assert.Equal(12, cost.PageLimit);
        Assert.Equal(2, cost.PolicyLimit);
    }

    [Fact]
    public async Task RequiresExplicitAdmissionEvidenceInsteadOfIncidentalFreeItems()
    {
        var (_, missing) = await Run(programme: Detail.Replace("garden.", "garden. Free parking."));
        Assert.Null(Assert.Single(missing.Latest!.Listings).Price);
        var (_, open) = await Run(programme: Detail.Replace("</section>", "</section><div class=price-free>Free</div>"));
        Assert.Equal(0, Assert.Single(open.Latest!.Listings).Price);
    }

    [Fact]
    public void RechecksMovedPagesAndRecognizesTheNextSeasonAcrossTheYearBoundary()
    {
        var reader = new CalendarIndex();
        var today = new DateOnly(2037, 12, 24);
        static string Next(string text) => text.Replace("2032-05-08", "2038-01-06").Replace("365", "6421");
        var links = reader.Details(Source, Next(Link), Guide.Url);
        Assert.False(reader.ReferencesVenue(links, today.AddDays(-30)));
        Assert.False(reader.ReferencesVenue(links, today.AddDays(14)));
        Assert.True(reader.ReferencesVenue(links, today));
        var updated = Assert.Single(reader.Resolve(Source, links, Next(Index), today));
        Assert.Equal(Next(Current), updated.Url.PathAndQuery);
        Assert.Equal(new DateTimeOffset(2038, 1, 6, 17, 0, 0, TimeSpan.Zero), updated.Slot!.Start);
        Assert.False(updated.PublishesSchedule());
    }

    [Fact]
    public async Task SkipsUnreferencedVenuesAndRetainsTheOriginalForUnconfirmedMoves()
    {
        var (simple, _) = await Run(link: Link.Replace("the Hall", "the Hallway"));
        Assert.Equal(4, simple.Visits.Count);
        Assert.Equal(Original, simple.Visits.Last().PathAndQuery);
        foreach (var index in new[] { Index.Replace("365", "366"), Index.Replace("T12:", "T13:"),
            Index.Replace("Plant fair", "Another event"), Index.Replace("Hall", "Other hall"),
            Index.Replace(Card, Card + "<h1>Second location</h1>"),
            Index.Replace("href='/whats", "href='https://external.example/whats"),
            Index.Replace("href='/whats", "rel=nofollow href='/whats"),
            Index.Replace(Card, Card + Card.Replace("garden", "show")), Index.Replace("365", "365&extra=private"),
            Index.Replace("places/hall", "places/other"), "<meta name='robots' content='none'>" + Index })
        {
            var (pages, data) = await Run(index);
            Assert.Equal(Original, pages.Visits.Last().PathAndQuery);
            Assert.Empty(data.Latest!.Listings);
        }
    }

    [Fact]
    public async Task RequiresIndependentConfirmationOfTimeAttendanceAndKnownAddress()
    {
        foreach (var page in new[] { Detail.Replace("Saturday", "Sunday"), Detail.Replace("4:30", "3:30"),
            Detail.Replace("Plant fair", "Music fair"), Detail.Replace("123 Main", "789 Main"),
            Detail.Replace("whole family", "team"), Detail.Replace("garden.", "garden. Ages 16+."),
            Detail.Replace("garden.", "garden. Sold out."), Detail.Replace("EventScheduled", "EventCancelled"),
            Detail.Replace("\"@type\":\"Event\"", "\"@type\":\"Event\",\"description\":\"Adults only\""),
            Detail.Replace("OfflineEvent", "OnlineEvent"), Detail.Replace("12:00 p.m.", "1:00 p.m."),
            Detail.Replace("T12:00:00\"", "T11:00:00\""), Detail.Replace("schedule=365", "schedule=712") })
        {
            var (pages, data) = await Run(programme: page);
            Assert.Equal(Current, pages.Visits.Last().PathAndQuery);
            Assert.Empty(data.Latest!.Listings);
        }
    }

    [Fact]
    public void OnlyAnApprovedGuideCanUseAMappedVenueAndNarrowSameSiteCalendar()
    {
        static Registry Read(VenueCalendar policy, bool approved = true, string format = "local-program")
        {
            var source = Source with { Format = format, Guide = Guide with { VenueCalendar = policy, Approved = approved } };
            using var input = new MemoryStream(JsonSerializer.SerializeToUtf8Bytes(new Registry([source])));
            return Registry.Read(input);
        }
        Assert.Equal(Venue, Read(Venue).Sources.Single().Guide!.VenueCalendar);
        Assert.Throws<InvalidDataException>(() => Read(Venue, false));
        Assert.Throws<InvalidDataException>(() => Read(Venue, format: "local-schema"));
        Assert.Throws<InvalidDataException>(() => Read(Venue with { Venue = "Somewhere else" }));
        Assert.Throws<InvalidDataException>(() => Read(Venue with { Street = "" }));
        foreach (var path in new[] { "/", "/events/", "/go", "/shows/../", "/x/y?/", "/week//shows/" })
            Assert.Throws<InvalidDataException>(() => Read(Venue with { DetailPath = path }));
        foreach (var page in new[] { "https://elsewhere.example/hall/", "http://www.mississauga.ca/a/",
            "https://www.mississauga.ca/", "https://www.mississauga.ca/hall/?next=x",
            "https://www.mississauga.ca/arts/", "https://www.mississauga.ca/whats-on/listings/one/" })
            Assert.Throws<InvalidDataException>(() => Read(Venue with { Url = new Uri(page) }));
    }
}
