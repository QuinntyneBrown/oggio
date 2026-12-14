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
