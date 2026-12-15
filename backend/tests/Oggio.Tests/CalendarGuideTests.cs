// Acceptance Test
// Traces to: L2-056, L2-057
// Description: Verify the calendar guide reader keeps only explicit, corroborated facts and rejects ambiguous, conflicting or restricted evidence.
using System.Text.Json;
using Oggio.Application.Discovery;
using Oggio.Infrastructure.Discovery;

namespace Oggio.Tests;

public class CalendarGuideTests
{
    private static readonly CalendarGuide Guide = new(new("https://travel.example/"),
        "https://travel.example/terms", true, "/blog/this-month-");
    private static readonly Source Calendar = CalendarIndexTests.Calendar with { Guide = Guide };

    [Fact]
    public void OnlyReviewedLocalIndexesCanUseBoundedGuides()
    {
        static Registry Load(Source source)
        {
            using var data = new MemoryStream(JsonSerializer.SerializeToUtf8Bytes(new Registry([source])));
            return Registry.Read(data);
        }
        Assert.Equal(Guide, Load(Calendar).Sources.Single().Guide);
        Assert.Throws<InvalidDataException>(() => Load(Calendar with { DetailPath = null }));
        Assert.Throws<InvalidDataException>(() => Load(Calendar with { Format = "rss" }));
        foreach (var prefix in new[] { "/", "month-", "/a/../new-", "/*/", "/?page-", "/news", "/abc\\xyz-" })
            Assert.Throws<InvalidDataException>(() => Load(Calendar with { Guide = Guide with { ArticlePrefix = prefix } }));
        foreach (var url in new[] { "http://site.example", "https://127.0.0.1", "https://guest@site.example",
            "https://travel.example:9443/", "https://travel.example/?article=abc", "https://travel.example/#section" })
            Assert.Throws<InvalidDataException>(() => Load(Calendar with { Guide = Guide with { Url = new(url) } }));
        Assert.Throws<InvalidDataException>(() => Load(Calendar with { Guide = Guide with { Terms = "" } }));
    }

    [Fact]
    public void GuideCanOnlyNameOneInScopeArticleAndExplicitOrganiserLinks()
    {
        var index = new CalendarIndex();
        var article = index.Article(Guide, """
            <a href='/blog/this-month-old' rel=nofollow>No</a>
            <a href='/blog/this-month-a#more'>No</a><a href='/blog/this-month-b?next=x'>No</a>
            <a href='//other.example/blog/this-month-c/'>No</a>
            <a href='/blog/this-month-a/other'>No</a><a href='/blog/this-month-%2e%2e/'>No</a>
            <a href='/blog/this-month-first/'>Yes</a><a href='/blog/this-month-two/'>No</a></html>
            """);
        Assert.Equal("https://travel.example/blog/this-month-first/", article?.AbsoluteUri);
        var links = index.Details(Calendar, """
            <a href='/events/new/'>Wrong host</a>
            <a href='https://calendar.example/events/sub/next/'>Depth</a>
            <a href='https://calendar.example/events/next///'>Extra</a>
            <a href='https://calendar.example/events/stale' rel='nofollow'>Skip</a>
            <a href='https://calendar.example/events/start/'>Yes</a></html>
            """, article);
        Assert.Equal("https://calendar.example/events/start/", Assert.Single(links).Url.AbsoluteUri);
        Assert.Throws<InvalidDataException>(() => index.Article(Guide, "<meta name='robots' content='nofollow'></html>"));
    }

    [Fact]
    public void SessionLinksPrioritiseUpcomingAndOngoingSeriesWithoutTrustingArticleTimes()
    {
        var source = Calendar with { Url = new("https://www.mississauga.ca/") };
        var links = new CalendarIndex().Details(source, """
            <a href='/events/gone/?eventdate=2031-04-02T13:00:00&amp;schedule=1'>Past</a>
            <a href='/events/next/?eventdate=2031-06-30T13:00:00&amp;schedule=2'>Future</a>
            <p><a href='/events/series/?eventdate=2031-04-20T10%3A00%3A00&amp;schedule=3'>Series</a> through July</p>
            <a href='/events/open/?eventdate=2031-05-01T13%253A00%253A00&amp;schedule=4'>Today</a>
            <a href='/events/bad/?eventdate=2031-04-31T10:00:00&amp;schedule=5'>Invalid</a>
            </html>
            """);
        Assert.Equal(["/events/open/", "/events/series/", "/events/next/", "/events/gone/"],
            links.OrderBy(l => l.Priority(new(2031, 5, 1))).Select(l => l.Url.AbsolutePath));
    }

    [Fact]
    public async Task ReadsChangingArticlesAndRevalidatesOnlyPublisherEvidence()
    {
        var pages = new CalendarIndexTests.Pages();
        var store = new FakeFeed();
        var clock = new Clock(new DateTimeOffset(2031, 5, 1, 12, 0, 0, TimeSpan.Zero));
        var handler = new RefreshHandler(store, pages, [new LocalSchemaAdapter()], Infrastructure.LocalData.Load(),
            clock, new CalendarIndex());
        pages.Bodies["/whats-on/"] = "<a href='/events/original/'>First</a></html>";
        pages.Bodies["/events/original/"] = Page("Talk", "2031-05-02");
        for (var i = 0; i < 2; i++)
        {
            var article = $"/blog/this-month-season-{i}/";
            var detail = $"/events/different-{i}/";
            var current = clock.GetUtcNow().AddDays(1).ToString("yyyy-MM-dd");
            pages.Bodies["/"] = $"<a href='{article}'>New guide</a></html>";
            pages.Bodies[article] = $"<a href='https://calendar.example{detail}'>Wrong name, 7pm</a></html>";
            pages.Bodies[detail] = Page($"Updated {i}", current);
            pages.Visits.Clear();
            await handler.Handle(new(Calendar), default);
            Assert.Equal(5, pages.Visits.Count);
            var result = Assert.Single(store.Latest!.Listings, l => l.Title == $"Updated {i}");
            Assert.Equal(14, result.Start.Hour);
            Assert.Equal("https://calendar.example" + detail, result.Url);
            Assert.DoesNotContain(store.Latest.Listings, l => l.Title.StartsWith("Wrong"));
            Assert.Null(result.VerifiedAt);
            if (i == 0) clock.Advance(TimeSpan.FromDays(396));
        }
        clock.Advance(TimeSpan.FromHours(2));
        pages.Bodies["/"] = "<meta name=robots content=noindex></html>";
        pages.Bodies["/events/original/"] = Page("Replacement", "2032-06-01");
        await handler.Handle(new(Calendar), default);
        Assert.Equal(1, store.Latest!.Details!.Failed);
        Assert.Equal("Replacement", Assert.Single(store.Latest.Listings).Title);
        pages.Visits.Clear();
        await handler.Handle(new(Calendar with { Guide = Guide with { Approved = false } }), default);
        Assert.Equal(2, pages.Visits.Count);
        Assert.All(pages.Visits, u => Assert.Equal("calendar.example", u.Host));
    }

    private static string Page(string name, string day) => $$"""
        <script type="application/ld+json">
        {"@type":"Event","name":"{{name}}","startDate":"{{day}}T10:00","endDate":"{{day}}T12:00",
         "location":{"name":"Hall"},"description":"All ages welcome"}</script></html>
        """;
}
