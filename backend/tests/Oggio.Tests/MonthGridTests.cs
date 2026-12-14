using Oggio.Application.Discovery;
using Oggio.Domain;
using Oggio.Infrastructure.Discovery;

namespace Oggio.Tests;

public class MonthGridTests
{
    private static readonly Source Calendar = CalendarIndexTests.Calendar with { Format = "local-program" };
    private const string Grid = """
        <a href="/events/other">Other story</a>
        <a href="/events/show/">Also promoted here</a>
        <section class="post-listing__month" aria-labelledby="month-2036-07">
        <div class="post-listing__day"><span class="post-listing__day-number">6</span>
          <a class="post-listing__day-event" href="/events/show/">
            <span class="post-listing__day-time">1:15 pm</span>
            <span class="post-listing__day-title">Summer <b>Story</b></span>
          </a>
        </div></section></html>
        """;

    [Fact]
    public void UsesDatedGridEntriesAndRejectsConflicts()
    {
        var parser = new CalendarIndex();
        var entry = Assert.Single(parser.Details(Calendar, Grid));
        Assert.Equal(new DateOnly(2036, 7, 6), entry.Day);
        Assert.Equal("/events/show/", entry.Url.AbsolutePath);
        var start = new DateTimeOffset(2036, 7, 6, 17, 15, 0, TimeSpan.Zero);
        var item = new Listing("Summer Story", start, start.AddHours(1), "Hall", 43.6, -79.6,
            entry.Url.AbsoluteUri, null, 0, 99, [], null);
        Assert.True(entry.Matches(item));
        Assert.False(entry.Matches(item with { Title = "New Story" }));
        Assert.False(entry.Matches(item with { Start = start.AddDays(1) }));
        Assert.Empty(parser.Details(Calendar, Grid.Replace("1:15 pm", "13:90")));
        Assert.Empty(parser.Details(Calendar, Grid.Replace("2036-07", "2036-13")));
        Assert.Empty(parser.Details(Calendar, Grid.Replace(">6<", ">45<")));
        Assert.Empty(parser.Details(Calendar, Grid.Replace("Summer", "Sold out")));
        Assert.Empty(parser.Details(Calendar, Grid.Replace("/events/show/", "/events/show/?next=new")));
    }
}
