// Acceptance Test
// Traces to: L2-056, L2-057
// Description: Verify the exhibition evidence reader keeps only explicit, corroborated facts and rejects ambiguous, conflicting or restricted evidence.
using Oggio.Application.Discovery;
using Oggio.Domain;
using Oggio.Infrastructure.Discovery;

namespace Oggio.Tests;

public partial class DestinationCalendarTests
{
    private const string Museum = "Great City Gallery";
    private const string Original = "Colour New Perspectives at GCG";
    private const string Verified = "Colour: New Perspectives";
    private const string Official = "https://gallery.example/exhibitions/colour-new-perspectives";
    private const string Guide = "https://listings.example/venues/city";
    private const string Exhibition = "https://listings.example/shows/colours";
    private const string FeedTitle = "https://travel.example/public/art";
    private const string Dates = "May 4, 2033 – May 11, 2033";
    private const string Fee = "$9.50 surcharge on gallery admission";

    private static readonly Source Exhibits = Source with
    {
        Venues = new() { [Museum] = new(43.62, -79.55) },
        Series = new(["exhibition"], new() { [Museum] = new("https://gallery.example/kids") })
        {
            Companion = new(new(Guide), "/shows/", "https://listings.example/terms", true)
        }
    };

    private const string CalendarPage = $"""
        <link rel="canonical" href="{Guide}">
        <main><h1>{Museum}</h1>
        <article class=listing><div class=listing-body>
        <strong class=listing-date>{Dates}</strong>
        <h3><a href="/shows/colours" title="{Verified}">{Verified}</a></h3>
        <div class=listing-place><span>{Museum}, City</span></div>
        <div class=listing-foot><span title="CAD {Fee}">CA{Fee}</span></div>
        </div></article></main></html>
        """;

    private const string Evidence = $$"""
        <link rel="canonical" href="{{Exhibition}}">
        <main><h1>{{Verified}}</h1><dl class="event-hero-essentials">
        <dt><svg aria-hidden="true"></svg>Date &amp; time</dt><dd>{{Dates}}</dd>
        <dt>Location</dt><dd><a href="/venues/city">{{Museum}}</a></dd>
        <dt>Tickets</dt><dd>CAD {{Fee}}<small>Confirm at booking</small></dd></dl>
        <a href="{{Official}}" rel="nofollow">Original organizer listing</a></main>
        <script type="application/ld+json">
        [{"@type":"Event","name":"{{Verified}}","eventStatus":"https://schema.org/EventScheduled",
        "eventAttendanceMode":"https://schema.org/OfflineEventAttendanceMode","url":"{{Exhibition}}",
        "location":{"@type":"Place","name":"{{Museum}}"},"startDate":"2033-05-04","endDate":"2033-05-11"}]
        </script></html>
        """;

    private static CalendarIndexTests.Pages ExhibitionPages()
    {
        var pages = new CalendarIndexTests.Pages();
        var at = new DateTimeOffset(2033, 5, 4, 16, 0, 0, TimeSpan.Zero);
        pages.Bodies[Exhibits.Url.AbsolutePath] = Board(new
        {
            title = Original, slug = "art", venue = Museum, description = "All ages.",
            startDate = "2033-05-04T16:00:00Z", endDate = "2033-05-11T19:00:00Z",
            categories = new[] { "exhibition" }, coordinates = new { lat = 43.62, lng = -79.55 }
        });
        pages.Bodies["/public/art"] = $$$"""
            <main><h1>{{{Original}}}</h1><section><h2>Event Overview</h2><p>All ages.</p></section>
            <div><p><span aria-hidden="true">$</span>From $18.00</p>
            <a data-track="booking" data-item-name="{{{Original}}}" href="{{{Official}}}">Tickets</a></div></main>
            <script type="application/ld+json">
            {"@type":"Event","name":"{{{Original}}}","url":"{{{FeedTitle}}}",
            "description":"All ages.","startDate":"2033-05-04T16:00:00Z","endDate":"2033-05-11T19:00:00Z",
            "location":{"name":"{{{Museum}}}","geo":{"latitude":43.62,"longitude":-79.55}},
            "offers":{"priceCurrency":"CAD","price":18,"url":"{{{Official}}}"}}
            </script>
            """ + PublishedSessionsTests.Page(PublishedSessionsTests.Row(at), PublishedSessionsTests.Row(at.AddDays(7))) + "</html>";
        pages.Bodies["/venues/city"] = CalendarPage;
        pages.Bodies["/shows/colours"] = Evidence;
        return pages;
    }

    private static async Task<FeedSnapshot> ReadExhibition(CalendarIndexTests.Pages pages)
    {
        var store = new FakeFeed();
        var clock = new Clock(new DateTimeOffset(2033, 5, 1, 14, 0, 0, TimeSpan.Zero));
        var handler = new RefreshHandler(store, pages, [new LocalVenueAdapter()], Infrastructure.LocalData.Load(),
            clock, new CalendarIndex());
        await handler.Handle(new(Exhibits), default);
        return store.Latest!;
    }

    [Fact]
    public async Task RequireMatchingPublishedTitleOrganizerVenueAndBoundsKeepOnlyTimedOccurrences()
    {
        var pages = ExhibitionPages();
        var snapshot = await ReadExhibition(pages);
        Assert.Equal([4, 11], snapshot.Listings.Select(i => i.Start.Day));
        Assert.All(snapshot.Listings, item =>
        {
            Assert.Equal(Verified, item.Title);
            Assert.Equal(new CalendarEvidence(Exhibition, Original), item.Corroboration);
            Assert.Equal(FeedTitle, item.Url);
            Assert.Equal(Official, item.OrganizerUrl);
            Assert.Null(item.Price);
            Assert.Equal(new TicketQuote(9.50m, 9.50m, "surcharge on gallery admission"), item.TicketQuote);
            Assert.Equal(TimeSpan.FromHours(3), item.End - item.Start);
        });
        Assert.Equal(4, pages.Visits.Count);
        Assert.DoesNotContain(pages.Visits, u => u.IdnHost == "gallery.example");
    }

    [Theory]
    [InlineData("/venues/city", Dates, "May 3, 2033 – May 11, 2033")]
    [InlineData("/venues/city", "CA$9.50", "CA$9.75")]
    [InlineData("/venues/city", "href=", "rel=nofollow href=")]
    [InlineData("/venues/city", Verified, "Colours: New Perspectives")]
    [InlineData("/shows/colours", Official, "https://gallery.example/exhibitions/another-show")]
    [InlineData("/shows/colours", "2033-05-11", "2033-05-12")]
    [InlineData("/shows/colours", "Date &amp; time", "Closed")]
    [InlineData("/shows/colours", Verified, "Different exhibition")]
    [InlineData("/shows/colours", "Tickets", "<del>Tickets</del>")]
    [InlineData("/shows/colours", Museum, "Other venue")]
    [InlineData("/shows/colours", "$9.50", "$12")]
    [InlineData("/shows/colours", "EventScheduled", "EventCancelled")]
    public async Task NoTitleOrFeeChangeOnInconsistentSecondaryEvidence(string page, string before, string after)
    {
        var pages = ExhibitionPages();
        Assert.Contains(before, pages.Bodies[page]);
        pages.Bodies[page] = pages.Bodies[page].Replace(before, after);
        var snapshot = await ReadExhibition(pages);
        Assert.Equal(2, snapshot.Listings.Length);
        Assert.All(snapshot.Listings, item =>
        {
            Assert.Equal(Original, item.Title);
            Assert.Null(item.Corroboration);
            Assert.Null(item.Price);
            Assert.Equal(new TicketQuote(18, null, null), item.TicketQuote);
        });
    }

    [Fact]
    public async Task MissingCompanionRetainsIndependentScheduleAndReportsPartialCoverage()
    {
        var pages = ExhibitionPages();
        pages.Bodies.Remove("/venues/city");
        var snapshot = await ReadExhibition(pages);
        Assert.Equal(1, snapshot.Details!.Failed);
        Assert.Equal(2, snapshot.Listings.Length);
        Assert.All(snapshot.Listings, x => Assert.Equal(Original, x.Title));
    }

    [Fact]
    public async Task NoExtraRequestsForSharedBookingLinksAndConflictingStartingFees()
    {
        var pages = ExhibitionPages();
        pages.Bodies["/public/art"] = pages.Bodies["/public/art"]
            .Replace(Official, "https://gallery.example/visit/tickets").Replace("From $18.00", "From $10");
        var snapshot = await ReadExhibition(pages);
        Assert.Equal(2, pages.Visits.Count);
        Assert.Equal(2, snapshot.Listings.Length);
        Assert.All(snapshot.Listings, item =>
        {
            Assert.Null(item.Price);
            Assert.Null(item.TicketQuote);
        });
    }
}
