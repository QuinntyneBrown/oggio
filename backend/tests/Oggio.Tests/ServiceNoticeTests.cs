// Acceptance Test
// Traces to: L2-056, L2-057
// Description: Verify the service notice reader keeps only explicit, corroborated facts and rejects ambiguous, conflicting or restricted evidence.
using System.Text.Json;
using Oggio.Application.Discovery;
using Oggio.Domain;
using Oggio.Infrastructure.Discovery;

namespace Oggio.Tests;

public class ServiceNoticeTests
{
    private const string Feed = "https://news.example/feeds/town.xml";
    private const string Page = "https://news.example/news/new-hours/";
    private static readonly DateTimeOffset Issued = new(2034, 12, 18, 12, 0, 0, TimeSpan.Zero);
    private static readonly ServiceNotice Policy = new(new(Feed), "/news/", "service hours",
        "https://news.example/terms", true, new() { ["Annex"] = "Gallery Annex" });
    private static readonly Source Calendar = new("Local", "local-program",
        new Uri("https://www.mississauga.ca/calendar/"), "America/Toronto", true,
        "https://www.mississauga.ca/terms/", new()
        {
            ["Museum"] = new(43.6, -79.6), ["Gallery Annex"] = new(43.5, -79.6), ["Theatre"] = new(43.7, -79.5)
        }) { DetailPath = "/events/", Notices = Policy };
    private readonly LocalProgramAdapter reader = new();
    private const string Schedule = "Close noon December 20; closed December 22, 27 and January 1; open December 21";
    private const string Notice = $"""
        <link rel="canonical" href="{Page}">
        <meta property="article:published_time" content="2034-12-18T07:00:00-05:00">
        <main><article><h1>Winter service hours</h1>
        <time datetime="2034-12-18T07:00:00-05:00">Monday</time>
        <a href="https://mississauga.ca/public-service/" rel="nofollow">City source</a>
        <figure><figcaption>Change in service hours as posted December 18, 2034</figcaption>
        <dl><div><dt>Other</dt><dd>Closed December 18 to January 5</dd></div>
        <div><dt>Arts (Museum, Annex)</dt><dd>{Schedule}</dd></div></dl></figure>
        <p>Check updates. Museum will also be closed to the public from December 29 while work continues.</p>
        </article></main></html>
        """;

    private static string Index(string link = Page) => $"""
        <rss xmlns:atom="http://www.w3.org/2005/Atom"><channel>
        <atom:link href="{Feed}" rel="self"/><item><title>Changes to public service hours</title>
        <link>{link}</link><guid isPermaLink="true">{link}</guid><pubDate>{Issued:R}</pubDate></item></channel></rss>
        """;

    private VenueClosure[] Rules(string html) => reader.Closures(Calendar, new(new(Page), Issued), html);

    [Fact]
    public void OnlyCurrentSamePublisherPublicationsCanBeFollowed()
    {
        Assert.Equal(new ServiceBulletin(new(Page), Issued), reader.Bulletin(Policy, Index(), Issued.AddHours(1)));
        Assert.Null(reader.Bulletin(Policy, Index(), Issued.AddYears(1)));
        Assert.Null(reader.Bulletin(Policy, Index(), Issued.AddSeconds(-1)));
        Assert.Null(reader.Bulletin(Policy, Index().Replace("service hours", "other services"), Issued));
        Assert.Null(reader.Bulletin(Policy, Index().Replace("isPermaLink=\"true\"", ""), Issued));
        Assert.Throws<InvalidDataException>(() => reader.Bulletin(Policy, Index().Replace(Feed, Page), Issued));
        Assert.Throws<InvalidDataException>(() => reader.Bulletin(Policy, "<rss>", Issued));
    }

    [Theory]
    [InlineData("https://other.example/news/notice/")]
    [InlineData("https://news.example/news/notice/#other")]
    [InlineData("https://news.example/news/notice/?target=city")]
    [InlineData("https://news.example/news/notice/other/")]
    [InlineData("https://news.example/news/%2e%2e/notice")]
    [InlineData("https://news.example/elsewhere/notice")]
    [InlineData("http://news.example/news/notice/")]
    public void SkipOutOfScopeBulletins(string url) => Assert.Null(reader.Bulletin(Policy, Index(url), Issued));

    [Fact]
    public void HandlesListsYearBoundaryAliasAndVenueSpecificClosure()
    {
        var rules = Rules(Notice);
        Assert.Equal(9, rules.Length);
        Assert.DoesNotContain(rules, r => r.Venue == "Theatre");
        var early = Assert.Single(rules, r => r.Venue == "Gallery Annex" && r.From.Day == 20);
        Assert.Equal(new DateTimeOffset(2034, 12, 20, 17, 0, 0, TimeSpan.Zero), early.From);
        Assert.Equal(TimeSpan.FromHours(12), early.Until - early.From);
        var next = Assert.Single(rules, r => r.Venue == "Museum" && r.From.Year == 2035);
        Assert.Equal(new DateTimeOffset(2035, 1, 1, 5, 0, 0, TimeSpan.Zero), next.From);
        var longClosure = Assert.Single(rules, r => r.Until == null);
        Assert.Equal("Museum", longClosure.Venue);
        Assert.Equal(29, longClosure.From.Day);
        Assert.DoesNotContain(rules, r => r.From.Day == 21);
    }

    [Theory]
    [InlineData("Closed December 26 to 28", 72)]
    [InlineData("Closed December 31 to January 2", 72)]
    [InlineData("Close 1 p.m. December 20, closed to December 22", 59)]
    [InlineData("Closes at 2:30 p.m. on December 20", 9.5)]
    public void AcceptExactClosingTimesAndInclusiveDateRanges(string entry, double duration)
    {
        var interval = Assert.Single(Rules(Notice.Replace(Schedule, entry)), r => r.Venue == "Gallery Annex");
        Assert.Equal(TimeSpan.FromHours(duration), interval.Until - interval.From);
    }

    [Theory]
    [InlineData("December 18, 2034", "December 18, 2033")]
    [InlineData("mississauga.ca/public-service/", "mississauga.ca.unrelated.example/public-service/")]
    [InlineData("December 22", "December 32")]
    [InlineData("noon", "around noon")]
    [InlineData("closed December 22", "closed in December 22")]
    [InlineData("December 22", "June 4")]
    [InlineData("article:published_time", "article:modified_time")]
    [InlineData("07:00:00-05:00", "07:00:00-04:00")]
    [InlineData("service hours", "holiday events")]
    [InlineData("<main>", "<meta name=robots content=noindex><main>")]
    public void RejectUnverifiedOrUnclearBulletins(string before, string after) =>
        Assert.Throws<InvalidDataException>(() => Rules(Notice.Replace(before, after)));

    [Fact]
    public async Task OneNoticeProtectsTheEntireScheduleAndSurvivesABriefFeedFailure()
    {
        var pages = new CalendarIndexTests.Pages { Tag = "\"one\"" };
        var store = new FakeFeed();
        var clock = new Clock(Issued.AddHours(5));
        var handler = new RefreshHandler(store, pages, [reader], Infrastructure.LocalData.Load(), clock, new CalendarIndex());
        pages.Bodies[Calendar.Url.AbsolutePath] = "<a href='/events/art/'>Workshop</a></html>";
        pages.Bodies["/events/art/"] = """
            <h1 class="event-title">Workshop</h1><div aria-label="Event location"><a>Museum</a></div>
            <div aria-label="Event age groups"><span class="small">Family</span></div>
            <ul class="recurring-events-schedule">
            <li><a>Wednesday December 20, 2034</a><span class="event-time">11 a.m. to 12 p.m.</span></li>
            <li><a>Wednesday December 20, 2034</a><span class="event-time">11:30 a.m. to 2 p.m.</span></li>
            <li><a>Wednesday December 20, 2034</a><span class="event-time">12 p.m. to 4 p.m.</span></li>
            <li><a>Thursday December 21, 2034</a><span class="event-time">12 p.m. to 4 p.m.</span></li></ul></html>
            """;
        pages.Bodies[Policy.Url.AbsolutePath] = Index();
        pages.Bodies[new Uri(Page).AbsolutePath] = Notice;
        await handler.Handle(new(Calendar), default);
        Assert.Equal(4, pages.Visits.Count);
        var first = store.Latest!;
        Assert.Equal(2, first.Listings.Length);
        Assert.Equal([20, 21], first.Listings.Select(s => s.Start.Day));
        Assert.Null(first.Details!.Validators);
        Assert.Equal(0, first.Details.Failed);
        Assert.Equal(9, first.Details.Hours!.Closures.Length);
        store.Latest = JsonSerializer.Deserialize<FeedSnapshot>(JsonSerializer.Serialize(first));
        pages.Bodies.Remove(Policy.Url.AbsolutePath);
        clock.Advance(TimeSpan.FromHours(2));
        await handler.Handle(new(Calendar), default);
        Assert.Equal(1, store.Latest!.Details!.Failed);
        Assert.Equal(first.CheckedAt, store.Latest.Details.Hours!.CheckedAt);
        Assert.Equal(2, store.Latest.Listings.Length);
        pages.Bodies[Policy.Url.AbsolutePath] = Index();
        pages.Bodies[new Uri(Page).AbsolutePath] = Notice.Replace(Schedule, "open December 20");
        clock.Advance(TimeSpan.FromHours(2));
        await handler.Handle(new(Calendar), default);
        Assert.Equal(4, store.Latest.Listings.Length);
        Assert.Equal(0, store.Latest.Details!.Failed);
        Assert.DoesNotContain(pages.Visits, page => page.AbsolutePath == "/public-service/");
    }

    [Fact]
    public void RegistryRequiresSpecificNewsScopeAndKnownVenueAliases()
    {
        static Registry Load(ServiceNotice notice)
        {
            var source = Calendar with { Notices = notice };
            using var json = new MemoryStream(JsonSerializer.SerializeToUtf8Bytes(new Registry([source])));
            return Registry.Read(json);
        }
        Assert.Single(Load(Policy).Sources);
        Assert.Throws<InvalidDataException>(() => Load(Policy with { ArticlePath = "/" }));
        Assert.Throws<InvalidDataException>(() => Load(Policy with { Url = new Uri(Feed + "?p=1") }));
        Assert.Throws<InvalidDataException>(() => Load(Policy with { Terms = "https://other.example/" }));
        Assert.Throws<InvalidDataException>(() => Load(Policy with { VenueAliases = new() { ["Annex"] = "Unknown" } }));
    }
}
