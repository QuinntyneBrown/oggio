// Acceptance Test
// Traces to: L2-056, L2-057
// Description: Verify the destination calendar reader keeps only explicit, corroborated facts and rejects ambiguous, conflicting or restricted evidence.
using System.Text.Json;
using Oggio.Application.Discovery;
using Oggio.Infrastructure.Discovery;

namespace Oggio.Tests;

public partial class DestinationCalendarTests
{
    private static readonly Source Source = new("Local", "local-venue", new("https://travel.example/calendar"),
        "America/Toronto", true, "https://travel.example/terms", new() { ["Gallery"] = new(43.62, -79.55) })
    {
        NewVenues = new(43.6, 43.8, -79.8, -79.4),
        DetailPath = "/public/",
        Series = new(["theatre", "classes"], new() { ["Gallery"] = new("https://gallery.example/kids") })
    };

    private static object Card(string slug, string start, string end, string[]? tags = null, string venue = "Stage",
        string description = "All ages") => new
    {
        title = slug, slug, venue, description,
        startDate = start + "T16:00:00Z", endDate = end + "T19:00:00Z",
        categories = tags ?? ["event-kids-family", "live-music"], coordinates = new { lat = 43.62, lng = -79.55 }
    };

    private static string Board(params object[] events)
    {
        var frame = "a:" + JsonSerializer.Serialize(new object?[] { "$", "$b", null, new { events } });
        return "<script>self.__next_f.push([1," + JsonSerializer.Serialize(frame) + "])</script></html>";
    }

    [Fact]
    public void RequiresTheSameEventAndUnambiguousWorkshopTimesOnTheSecondPage()
    {
        var data = Infrastructure.LocalData.Load();
        var parser = new LocalVenueAdapter(data);
        var index = Board(Card("pottery", "2033-05-04", "2033-05-11",
            ["event-kids-family", "classes-and-workshops"]));
        var link = Assert.Single(parser.Index(Source, index, new(2033, 5, 1)).Series);
        var start = new DateTimeOffset(2033, 5, 4, 16, 0, 0, TimeSpan.Zero);
        var html = """
            <main><h1>pottery</h1>
            <section><h2>Event Overview</h2>
            <p>All ages. Join our workshop on Wednesdays from 12 until 3 pm.</p></section></main>
            <script type="application/ld+json">
            {"@graph":[{"@type":"Event","name":"pottery","url":"https://travel.example/public/pottery",
             "description":"All ages. Join our workshop on Wednesdays from 12 until 3 pm.",
             "startDate":"2033-05-04T16:00:00Z","endDate":"2033-05-11T19:00:00Z",
             "location":{"name":"Stage","geo":{"latitude":43.62,"longitude":-79.55}},
             "offers":{"priceCurrency":"CAD","price":7,"availability":"InStock"}}]}</script>
            """ + PublishedSessionsTests.Page(PublishedSessionsTests.Row(start),
                PublishedSessionsTests.Row(start.AddDays(7))) + "</html>";
        Oggio.Domain.Listing[] Check(string page) => parser.Sessions(Source with { Url = link.Url }, link, page).ToArray();
        var matches = Check(html);
        Assert.Equal([start, start.AddDays(7)], matches.Select(m => m.Start));
        Assert.All(matches, m => Assert.Equal(7m, m.Price));
        var topical = Check(html.Replace("All ages.", "All ages. Explore exhibitions and dinosaurs through creative play."));
        var verified = Oggio.Domain.Verification.Check(null, topical, start.AddDays(-1), data);
        Assert.Equal(2, verified.Length);
        var searchable = Oggio.Application.Outings.SearchTopics.Include(verified, data);
        Assert.All(searchable, x =>
        {
            Assert.Contains("Dinosaurs", x.Interests);
            Assert.Contains("Museums", x.Interests);
            Assert.Contains("Animals", x.Interests);
            Assert.Contains("Play", x.Interests);
            Assert.Empty(x.Tags);
            Assert.DoesNotContain("Explore", x.Category);
        });
        Assert.DoesNotContain("Animals", Oggio.Application.Outings.SearchTopics.Include(matches, data)[0].Interests);
        Assert.Empty(Check(html.Replace("Wednesdays", "Mondays")));
        Assert.Empty(Check(html.Replace("12 until 3 pm", "12 until 4 pm")));
        Assert.Empty(Check(html.Replace("on Wednesdays from 12 until 3 pm", "over the holidays")));
        Assert.Empty(Check(html.Replace("All ages", "Ages 10–14")));
        Assert.Empty(Check(html.Replace("Stage", "Elsewhere")));
        Assert.Empty(Check(html.Replace("-79.55", "-79.56")));
        Assert.Empty(Check(html.Replace("public/pottery", "public/pottery-2")));
        Assert.Empty(Check(html.Replace("<h1>pottery", "<h1>another")));
        Assert.Empty(Check(html.Replace("InStock", "SoldOut")));
        Assert.Empty(Check(html.Replace("</p>", " Sold <strong>out</strong></p>")));
        Assert.Empty(Check(html.Replace("<p>All ages", "<p>Adults only. All ages")));
        Assert.Empty(Check(html.Replace("pm.</p>", "pm!</p>")));
        Assert.Empty(Check(html.Replace("Join our", "Virtual workshop. Join our")));
    }

    [Fact]
    public void KeepsOnlyMatchingOrganizerLinksOnReviewedDomains()
    {
        const string direct = "https://gallery.example/exhibitions/studio-tales";
        const string tracked = direct + "?utm_source=community&utm_medium=calendar";
        var parser = new LocalVenueAdapter();
        var board = Board(Card("studio-tales", "2033-05-04", "2033-05-11", ["exhibition"], "Gallery"));
        var link = Assert.Single(parser.Index(Source, board, new(2033, 5, 1)).Series);
        var start = new DateTimeOffset(2033, 5, 4, 16, 0, 0, TimeSpan.Zero);
        var html = """
            <main><h1>studio-tales</h1>
            <section><h2>Event Overview</h2><p>All ages.</p></section>
            <a data-track=booking data-item-name=studio-tales href="LINK">Tickets</a></main>
            <script type="application/ld+json">
            {"@graph":[{"@type":"Event","name":"studio-tales","url":"https://travel.example/public/studio-tales",
             "description":"All ages.","startDate":"2033-05-04T16:00:00Z","endDate":"2033-05-11T19:00:00Z",
             "location":{"name":"Gallery","geo":{"latitude":43.62,"longitude":-79.55}},
             "offers":{"priceCurrency":"CAD","price":7,"url":"OFFER"}}]}</script>
            """ + PublishedSessionsTests.Page(PublishedSessionsTests.Row(start),
                PublishedSessionsTests.Row(start.AddDays(7))) + "</html>";
        string? Read(string offer, string? display = null, string attr = "")
        {
            var page = html.Replace("LINK", display ?? offer).Replace("OFFER", offer).Replace("<a ", $"<a {attr} ");
            var result = parser.Sessions(Source with { Url = link.Url }, link, page).ToArray();
            Assert.Equal(2, result.Length);
            Assert.All(result, row => Assert.Equal(link.Url.AbsoluteUri, row.Url));
            return Assert.Single(result.Select(row => row.OrganizerUrl).Distinct());
        }
        Assert.Equal(direct, Read(tracked));
        Assert.Equal(direct, Read(direct));
        Assert.Null(Read(tracked, direct));
        Assert.Null(Read(tracked, attr: "hidden"));
        Assert.Null(Read(tracked, attr: "rel=nofollow"));
        Assert.Null(Read(direct.Replace("gallery.", "outside.")));
        Assert.Null(Read(direct.Replace("https:", "http:")));
        Assert.Null(Read(direct + "#other"));
        Assert.Null(Read(direct + "?event=other"));
        Assert.Null(Read(tracked + "&next=elsewhere"));
        Assert.Null(Read("https://gallery.example/tickets"));
        html = html.Replace("<a ", """<template id="B:3"></template></main><div hidden id="S:3"><a """)
            .Replace("</a></main>", """</a></div><script>$RC("B:3","S:3")</script>""");
        Assert.Equal(direct, Read(tracked));
        html = html.Replace("$RC", "$other");
        Assert.Null(Read(tracked));
    }

    [Fact]
    public void SpreadsLimitedDetailLookupsAcrossVenuesWithinTheWindow()
    {
        var board = Board(
            Card("one", "2032-11-01", "2032-11-08", ["exhibition"], "Gallery"),
            Card("two", "2032-11-01", "2032-11-09", ["exhibition"], "Gallery"),
            Card("three", "2032-11-01", "2032-11-10", ["exhibition"], "Gallery"),
            Card("alternate", "2032-11-05", "2032-11-12"),
            Card("another", "2032-11-15", "2032-11-22", venue: "Pier"));
        var index = new LocalVenueAdapter().Index(Source, board, new(2032, 11, 1));
        Assert.Equal(["one", "alternate", "two", "three", "another"],
            index.Series.Select(s => s.Url.Segments.Last()));
    }

    [Fact]
    public void PromotesOnlyOneDistinctHeadingAtAMultiProgrammeVenue()
    {
        var board = Board(
            Card("crafts-day", "2032-11-01", "2032-11-08", ["exhibition"], "Gallery"),
            Card("more-crafts", "2032-11-01", "2032-11-09", ["exhibition"], "Gallery"),
            Card("third", "2032-11-01", "2032-11-10", ["exhibition"], "Gallery", "Enjoy a nature walk."),
            Card("exhibition-of-board-games", "2032-11-01", "2033-01-10", ["exhibition"], "Gallery"),
            Card("guided-walk", "2032-11-01", "2033-02-10", ["exhibition"], "Gallery"),
            Card("alternate", "2032-11-05", "2032-11-12"),
            Card("another", "2032-11-15", "2032-11-22", venue: "Pier"));
        var adapter = new LocalVenueAdapter(Infrastructure.LocalData.Load());
        var links = adapter.Index(Source, board, new(2032, 11, 1)).Series;
        Assert.Equal(["crafts-day", "exhibition-of-board-games", "alternate", "more-crafts",
            "third", "guided-walk", "another"], links.Select(s => s.Url.Segments.Last()));
    }

    [Fact]
    public void LimitsDetailReadsToRelevantRunsInARollingLocalWindow()
    {
        var page = "<a rel=nofollow href='/public/hidden'>Not for indexing</a>" + Board(
            Card("solo", "2033-01-02", "2033-01-02"),
            Card("yesterday", "2032-11-01", "2032-12-29"),
            Card("ongoing", "2032-12-24", "2033-01-03"),
            Card("exhibit", "2033-01-01", "2033-05-01", ["exhibition"], "Gallery"),
            Card("unreviewed", "2033-01-01", "2033-05-01", ["exhibition"]),
            Card("concert", "2033-01-11", "2033-01-17", ["event-kids-family", "theatre"]),
            Card("next", "2033-01-22", "2033-01-28", ["exhibition"], "Gallery"),
            Card("later", "2033-02-01", "2033-02-05"),
            Card("hidden", "2033-01-01", "2033-01-09"),
            Card("duplicate", "2033-01-01", "2033-01-04"),
            Card("duplicate", "2033-01-02", "2033-01-04"),
            Card("../escape", "2033-01-02", "2033-01-04"),
            Card("conflict", "2033-01-02", "2033-01-04", description: "Adults only"));
        var parser = new LocalVenueAdapter();
        var overview = parser.Index(Source, page, new(2032, 12, 31));
        Assert.Equal("solo", Assert.Single(overview.Direct).Title);
        Assert.Equal(["/public/exhibit", "/public/concert", "/public/ongoing", "/public/next"],
            overview.Series.Select(s => s.Url.AbsolutePath));
        var after = parser.Index(Source, page, new(2033, 2, 2));
        Assert.Equal(["/public/exhibit", "/public/later"], after.Series.Select(s => s.Url.AbsolutePath));
        Assert.Throws<InvalidDataException>(() => parser.Index(Source,
            "<meta name=robots content=nofollow>" + page, new(2032, 12, 31)));
    }
}
