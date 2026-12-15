// Acceptance Test
// Traces to: L2-056, L2-057
// Description: Verify the programme index reader keeps only explicit, corroborated facts and rejects ambiguous, conflicting or restricted evidence.
using Oggio.Application.Discovery;
using Oggio.Domain;
using Oggio.Infrastructure.Discovery;

namespace Oggio.Tests;

public class ProgrammeIndexTests
{
    private static readonly Source Calendar = CalendarIndexTests.Calendar with
    {
        CategoryPath = "/event_category/",
        Venues = new() { ["10 Trail Road"] = new(43.6, -79.6, "Hall") }
    };

    private static string Page(string path, string rows) =>
        $"<link rel=canonical href='https://calendar.example{path}'>{rows}</html>";

    private static string Row(string slug, string title, string price = "Free") => $"""
        <div class="event_listing status-publish event_listing_category-nature-club event_listing_category-common">
          <a class="wpem-event-action-url" href="/events/{slug}/">
            <div class="wpem-event-title"><h3>{title}</h3></div>
            <div class="wpem-event-date-time-text">2035-02-03 @ 01:00 PM - 2035-02-03@ 02:00 PM</div>
            <div class="wpem-event-location-text">10 Trail Road</div>
          </a>
          <div class="wpem-event-ticket-type-text">{price}</div>
        </div>
        """;

    private static string Session(string slug, string title, string description, string fee = "Free")
    {
        var data = System.Text.Json.JsonSerializer.Serialize(new Dictionary<string, object>
        {
            ["@type"] = "Event", ["name"] = title, ["description"] = description,
            ["startDate"] = "2035-02-03 13:00:00", ["endDate"] = "2035-02-03 14:00:00",
            ["eventStatus"] = "EventScheduled", ["eventAttendanceMode"] = "OfflineEventAttendanceMode",
            ["Location"] = new Dictionary<string, string>
            {
                ["@type"] = "Place", ["name"] = "10 Trail Road", ["address"] = "10 Trail Road"
            }
        });
        return $"""
            <link rel=canonical href="https://calendar.example/events/{slug}/">
            <script type="application/ld+json">{data}</script>
            <div class="wpem-event-title"><h3>{title}</h3></div>
            <div class="wpem-single-event-body-content">{description}</div>
            <div class="wpem-single-event-sidebar-info">
              <span class="wpem-event-date-time-text">2035-02-03 @ 1:00 PM</span>
              <span class="wpem-event-date-time-text">2035-02-03 @ 2:00 PM</span>
              <h3>Location</h3><div>10 Trail Road</div>
              <h3>Entry Fee</h3><div>Ticket Price: {fee}</div>
            </div><div class="wpem-venue-name">Hall</div></html>
            """;
    }

    [Fact]
    public void RequiresTheVisibleAndMachineReadableFactsToAgree()
    {
        const string body = "Ages 7+ with activities for all ages. Cost $20.00 + HST. Will be cancelled if it rains.";
        var source = Calendar with { Url = new("https://calendar.example/events/ice/") };
        var reader = new LocalSchemaAdapter();
        var html = Session("ice", "Snowshoeing", body, "$20 + HST");
        var item = Assert.Single(reader.Parse(source, html));
        Assert.False(item.FitsAges([6, 15]));
        Assert.True(item.FitsAges([7, 15]));
        Assert.Null(item.Price);
        Assert.Equal(new TicketQuote(20, 20, "HST"), item.TicketQuote);
        foreach (var (from, to) in new[] { ("EventScheduled", "EventCancelled"), ("OfflineEvent", "OnlineEvent"),
            ("13:00:00", "12:30:00"), ("@ 2:00 PM", "@ 2:05 PM"), ("Hall", "Other"),
            (">Snowshoeing", ">Snow"), (">Ages 7", ">Ages 8"), ("/ice/", "/snow/"), ("$20 + HST", "Free") })
            Assert.Empty(reader.Parse(source, html.Replace(from, to)));
        foreach (var condition in new[] { "All ages. Adults only.", "Family friendly. Sold out.", "All ages. Cancelled.",
            "Not for children. All ages.", "Ages 6+ and ages 12–15.", "Fees $6 + tax.", "Zoom meeting for all ages.",
            "A virtual presentation for all ages." })
            Assert.Empty(reader.Parse(source, Session("ice", "Snowshoeing", condition)));
    }

    [Fact]
    public void PublishesOnlyConsistentDollarRangesWithKnownSurcharges()
    {
        var source = Calendar with { Url = new("https://calendar.example/events/outing/") };
        Listing Read(string fee) => Assert.Single(new LocalSchemaAdapter().Parse(source,
            Session("outing", "Workshop", "Family friendly.", fee)));
        var family = Read("$14.50 – $35.25 + HST");
        Assert.Null(family.Price);
        Assert.Equal(new TicketQuote(14.5m, 35.25m, "HST"), family.TicketQuote);
        Assert.Equal(new TicketQuote(12, 12, "tax and fees"), Read("$12 + tax (plus processing fees)").TicketQuote);
        Assert.Equal(new TicketQuote(6, 12, null), Read("$6 to $12").TicketQuote);
        foreach (var fee in new[] { "$0", "$10 (under 6)", "$19 to $5", "$12-$30 USD", "$16 + optional",
            "from $9 for members", "$15.123", "$10 - $20 and up", "$12.75 + HST per vehicle" })
        {
            var item = Read(fee);
            Assert.Null(item.Price);
            Assert.Null(item.TicketQuote);
        }
    }

    [Fact]
    public void DistinguishesSuggestedAgesFromPriceBandsAndOtherEvents()
    {
        const string content = """
            <p>For families with children ages 5 to 9. Want a workshop for ages 13+? Try
              <a href="/events/studio/">the studio</a>.</p>
            <table><tr><th>Age</th><th>Fee</th></tr>
              <tr><td>Adults (ages 18–64)</td><td>$12</td></tr>
              <tr><td>Children (ages 4 to 15)</td><td>$7</td></tr>
              <tr><td>Members</td><td>Free (included)</td></tr>
            </table>
            """;
        var source = Calendar with { Url = new("https://calendar.example/events/craft/") };
        var reader = new LocalSchemaAdapter();
        var item = Assert.Single(reader.Parse(source, Session("craft", "Crafts", content, "$7 to $12")));
        Assert.True(item.FitsAges([5, 9]));
        Assert.False(item.FitsAges([4]));
        Assert.False(item.FitsAges([10]));
        Assert.True(item.ChildRequired);
        Assert.Empty(reader.Parse(source, Session("craft", "Crafts", content.Replace("studio/", "craft/"), "$7 to $12")));
        Assert.Empty(reader.Parse(source, Session("craft", "Crafts", content.Replace("Members", "Adults only"), "$7 to $12")));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task ChecksOneRelatedCalendarWhileKeepingThePrimaryIfItFails(bool available)
    {
        var pages = new CalendarIndexTests.Pages();
        var store = new FakeFeed();
        var clock = new Clock(new DateTimeOffset(2035, 2, 1, 12, 0, 0, TimeSpan.Zero));
        var catalog = Infrastructure.LocalData.Load();
        var handler = new RefreshHandler(store, pages, [new LocalSchemaAdapter(catalog)],
            catalog, clock, new CalendarIndex());
        const string path = "/event_category/nature-club/";
        pages.Bodies["/whats-on/"] = Page("/whats-on/",
            Row("one", "Nature Club Snow") + Row("two", "Nature Club Trails", "Paid"));
        pages.Bodies["/events/one/"] = Session("one", "Nature Club Snow", "All ages.");
        pages.Bodies["/events/two/"] = Session("two", "Nature Club Trails", "For the whole family. A light display.", "$2");
        if (available)
        {
            pages.Bodies[path] = Page(path, Row("three", "Nature Club Plants") +
                Row("past", "Nature Club Acorns").Replace("2035", "2034"));
            pages.Bodies["/events/three/"] = Session("three", "Nature Club Plants", "Ages 9+. Guided nature hike.");
        }
        await handler.Handle(new(Calendar), default);
        var feed = store.Latest!;
        Assert.Equal(available ? 3 : 2, feed.Listings.Length);
        Assert.Equal(available ? 0 : 1, feed.Details!.Failed);
        Assert.Equal(available ? 5 : 4, pages.Visits.Count);
        Assert.Single(pages.Visits, url => url.AbsolutePath == path);
        Assert.Contains(feed.Listings, x => x.Category == "Lights");
        if (available) Assert.Contains(feed.Listings, x => x.MinAge == 9 && x.Price == 0);
    }

    private static string Next(string slug, string name) => $"""
        <div class=nav-next><a href="/events/{slug}/" rel=next><span class=nav-title>{name}</span></a></div>
        """;

    [Fact]
    public async Task PublishedSessionsUseTheBudgetBeforeUndatedNavigationAndFreeASlotNextTime()
    {
        var pages = new CalendarIndexTests.Pages();
        var store = new FakeFeed();
        var clock = new Clock(new DateTimeOffset(2035, 2, 2, 12, 0, 0, TimeSpan.Zero));
        var catalog = Infrastructure.LocalData.Load();
        var handler = new RefreshHandler(store, pages, [new LocalSchemaAdapter(catalog)], catalog, clock, new CalendarIndex());
        var cards = Row("one", "Sprouts") + Row("two", "Sprouts").Replace("2035-02-03", "2035-02-04");
        pages.Bodies["/events/one/"] = Session("one", "Sprouts", "All ages.");
        var second = Session("two", "Sprouts", "All ages.").Replace("2035-02-03", "2035-02-04");
        pages.Bodies["/events/two/"] = Next("extra", "Sprouts") + second;
        pages.Bodies["/events/extra/"] = Session("extra", "Sprouts", "All ages.").Replace("2035-02-03", "2035-02-05");
        void Fill(string batch)
        {
            var rows = cards;
            for (var i = 1; i <= 6; i++)
            {
                var name = batch + i;
                var day = $"2035-02-1{i}";
                rows += Row(name, name).Replace("2035-02-03", day);
                pages.Bodies[$"/events/{name}/"] = Session(name, name, "Family friendly.").Replace("2035-02-03", day);
            }
            pages.Bodies["/whats-on/"] = Page("/whats-on/", rows);
        }
        Fill("workshop");
        await handler.Handle(new(Calendar), default);
        Assert.Equal(9, pages.Visits.Count);
        Assert.Contains(store.Latest!.Listings, item => item.Title == "workshop6");
        Assert.DoesNotContain(pages.Visits, url => url.AbsolutePath == "/events/extra/");
        Assert.Equal(1, store.Latest.Details!.Deferred);

        pages.Visits.Clear();
        clock.Advance(TimeSpan.FromHours(3));
        await handler.Handle(new(Calendar), default);
        Assert.Equal(4, pages.Visits.Count);
        Assert.Equal("/events/extra/", pages.Visits.Last().AbsolutePath);
        Assert.Equal(9, store.Latest.Listings.Length);
        Assert.Equal(6, store.Latest.Details!.Reused);
        Assert.Equal(0, store.Latest.Details.Deferred);
        var checkedAt = store.Latest.Details.Attempts["/events/extra/"];

        Fill("studio");
        clock.Advance(TimeSpan.FromHours(3));
        await handler.Handle(new(Calendar), default);
        Assert.Equal(9, store.Latest.Listings.Length);
        Assert.Equal(checkedAt, store.Latest.Details!.Attempts["/events/extra/"]);
        Assert.Equal(1, store.Latest.Details.Deferred);
        Assert.Null(store.Latest.Listings.Single(x => x.Url.EndsWith("/extra/")).VerifiedAt);

        pages.Bodies["/events/two/"] = second;
        clock.Advance(TimeSpan.FromHours(3));
        await handler.Handle(new(Calendar), default);
        Assert.DoesNotContain(store.Latest.Listings, item => item.Url.EndsWith("/extra/"));
        Assert.Single(pages.Visits, url => url.AbsolutePath == "/events/extra/");
    }

    [Theory]
    [InlineData("Sprouts", "2035-02-05", "All ages.", true)]
    [InlineData("Other", "2035-02-05", "All ages.", false)]
    [InlineData("Sprouts", "2035-02-03", "All ages.", false)]
    [InlineData("Sprouts", "2035-04-08", "All ages.", false)]
    [InlineData("Sprouts", "2035-02-05", "All ages. Sold out.", false)]
    public async Task VerifiesOneMoreDateWithoutFollowingAChain(string title, string day, string evidence, bool accepted)
    {
        var pages = new CalendarIndexTests.Pages();
        var store = new FakeFeed();
        var clock = new Clock(new DateTimeOffset(2035, 2, 2, 12, 0, 0, TimeSpan.Zero));
        var catalog = Infrastructure.LocalData.Load();
        var handler = new RefreshHandler(store, pages, [new LocalSchemaAdapter(catalog)], catalog, clock, new CalendarIndex());
        var rows = Row("one", "Sprouts") + Row("two", "Sprouts").Replace("2035-02-03", "2035-02-04");
        pages.Bodies["/whats-on/"] = Page("/whats-on/", rows);
        pages.Bodies["/events/one/"] = Next("two", "Sprouts") + Session("one", "Sprouts", "All ages.");
        var second = Session("two", "Sprouts", "All ages.").Replace("2035-02-03", "2035-02-04");
        pages.Bodies["/events/two/"] = Next("extra", "Sprouts") + second;
        pages.Bodies["/events/extra/"] = Next("last", "Sprouts") +
            Session("extra", title, evidence).Replace("2035-02-03", day);
        await handler.Handle(new(Calendar), default);
        Assert.Equal(accepted ? 3 : 2, store.Latest!.Listings.Length);
        Assert.Equal(4, pages.Visits.Count);
        Assert.DoesNotContain(pages.Visits, v => v.AbsolutePath == "/events/last/");
        clock.Advance(TimeSpan.FromHours(3));
        pages.Bodies["/events/two/"] = second;
        await handler.Handle(new(Calendar), default);
        Assert.Equal(2, store.Latest.Listings.Length);
        Assert.Single(pages.Visits, v => v.AbsolutePath == "/events/extra/");
    }

    [Theory]
    [InlineData("rel=next", "rel=nofollow")]
    [InlineData("rel=next", "rel=prev")]
    [InlineData("nav-title", "other")]
    [InlineData("/events/new/", "/order/")]
    [InlineData("/events/new/", "/events/new/?tracking=secret")]
    [InlineData("/events/new/", "https://other.example/events/new/")]
    [InlineData("Sprouts", "New title")]
    [InlineData("class=nav-next", "hidden class=nav-next")]
    public void StaysOnTheSameProgrammeAndApprovedHost(string before, string after)
    {
        var index = new CalendarIndex();
        var source = Calendar with { Url = new(Calendar.Url, "/events/one/") };
        var link = Next("new", "Sprouts");
        Assert.Null(index.NextSession(source, Page("/events/one/", link.Replace(before, after)), "Sprouts"));
    }

    [Fact]
    public void RequiresARepeatedCategoryOnDifferentUpcomingTitlesAndFullConfirmation()
    {
        var root = Calendar.Url.AbsolutePath;
        var clock = new DateOnly(2035, 2, 2);
        var index = new CalendarIndex();
        var first = Row("one", "Nature Club – Snow");
        var second = Row("two", "Nature Club – Tracks");
        var page = Page(root, first + second);
        var category = index.Category(Calendar, page, clock);
        Assert.Equal("https://calendar.example/event_category/nature-club/", category?.AbsoluteUri);
        Assert.Null(index.Category(Calendar, page, clock.AddDays(2)));
        Assert.Null(index.Category(Calendar, page, clock.AddDays(-29)));
        Assert.Null(index.Category(Calendar, Page(root, first + first), clock));
        Assert.Null(index.Category(Calendar, page.Replace("nature-club", "../escape"), clock));
        Assert.Null(index.Category(Calendar, page.Replace("Tracks", "Sold Out"), clock));
        Assert.Throws<InvalidDataException>(() => index.Details(Calendar, page, category));
        var details = Page(category!.AbsolutePath, first);
        var link = Assert.Single(index.Details(Calendar, details, category));
        var at = new DateTimeOffset(2035, 2, 3, 18, 0, 0, TimeSpan.Zero);
        var item = new Listing("Nature Club – Snow", at, at.AddHours(1), "Hall", 43.6, -79.6,
            link.Url.AbsoluteUri, 0, 0, 120, [], null);
        Assert.True(link.Matches(item));
        Assert.False(link.Matches(item with { Price = null }));
        Assert.False(link.Matches(item with { Venue = "Field" }));
        Assert.False(link.Matches(item with { End = at.AddHours(2) }));
        Assert.False(link.Matches(item with { UnknownEnd = true }));
        foreach (var (from, to) in new[] { ("Tracks", "Cancelled"), ("10 Trail Road", "Unknown"),
            ("status-publish", "status-draft"), ("01:00 PM", "11:00 PM"), ("Free", "Tickets"),
            ("wpem-event-action-url", "other") })
            Assert.Empty(index.Details(Calendar, Page(root, second.Replace(from, to))));
    }
}
