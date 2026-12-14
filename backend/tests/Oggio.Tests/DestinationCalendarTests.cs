using System.Text.Json;
using Oggio.Application.Discovery;
using Oggio.Infrastructure.Discovery;

namespace Oggio.Tests;

public class DestinationCalendarTests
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
