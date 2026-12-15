// Acceptance Test
// Traces to: L2-056, L2-057
// Description: Verify the month grid reader keeps only explicit, corroborated facts and rejects ambiguous, conflicting or restricted evidence.
using Oggio.Application.Discovery;
using Oggio.Domain;
using Oggio.Infrastructure.Discovery;

namespace Oggio.Tests;

public class MonthGridTests
{
    private static readonly Source Calendar = CalendarIndexTests.Calendar with { Format = "local-program", ConfirmStarts = true };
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
    public async Task ImportsTheConfirmedStartWithoutGuessingADurationAndDetectsChanges()
    {
        const string detail = """
            <link rel="canonical" href="https://calendar.example/events/show/">
            <section class="event-hero">
              <h1>Summer Story</h1>
              <time datetime="2036-07-06T13:15:00">Jul 6 <span>• 1:15 - 4 PM</span></time>
              <a href="/places/art">Hall</a>
              <p>Bring the whole family to this performance.</p>
              <p>Try our board games.</p><p hidden>Plus a craft table.</p>
            </section></html>
            """;
        var pages = new CalendarIndexTests.Pages();
        var store = new FakeFeed();
        var clock = new Clock(new DateTimeOffset(2036, 7, 5, 12, 0, 0, TimeSpan.Zero));
        var reader = new LocalProgramAdapter(Infrastructure.LocalData.Load());
        var handler = new RefreshHandler(store, pages, [reader], Infrastructure.LocalData.Load(), clock, new CalendarIndex());
        pages.Bodies["/whats-on/"] = Grid;
        pages.Bodies["/events/show/"] = detail;
        await handler.Handle(new(Calendar), default);
        var show = Assert.Single(Verification.Merge([store.Latest!], clock.GetUtcNow()));
        Assert.Equal("Summer Story", show.Title);
        Assert.Contains("Board games", ActivitySearch.AfterStorage(show).Interests);
        Assert.DoesNotContain("Crafts", ActivitySearch.AfterStorage(show).Interests);
        Assert.True(show.UnknownEnd);
        Assert.Equal(new ProgrammeWindow(show.Start, show.Start.AddMinutes(165)), show.ProgrammeWindow);
        Assert.Equal(2, pages.Visits.Count);
        clock.Advance(TimeSpan.FromHours(2));
        pages.Bodies["/whats-on/"] = Grid.Replace("1:15 pm", "2:30 pm");
        await handler.Handle(new(Calendar), default);
        Assert.Empty(store.Latest!.Listings);

        var source = Calendar with { Url = new(show.Url) };
        foreach (var alternative in new[] { "1:15 PM", "1:15 PM - TBD", "1:15 PM - 11 AM", "1:15 PM - 4:74 PM" })
        {
            var partial = Assert.Single(reader.Parse(source, detail.Replace("1:15 - 4 PM", alternative)));
            Assert.True(partial.UnknownEnd);
            Assert.Null(partial.ProgrammeWindow);
        }
        Assert.Empty(reader.Parse(source, detail.Replace("<span>", "<span hidden>")));
        foreach (var pair in new[] { ("1:15", "3:15"), ("Jul 6", "Jul 5"), ("Jul 6", "Jul 6 - 7"),
            ("/show/", "/other/"), ("Hall", "Not Hall"), ("whole family", "company"),
            ("Bring", "Cancelled. Bring"), ("Bring", "Ages 14+. Bring") })
            Assert.Empty(reader.Parse(source, detail.Replace(pair.Item1, pair.Item2)));
    }

    [Fact]
    public async Task RefusesUndatedNavigationAndAvoidsFetchingPastStarts()
    {
        var pages = new CalendarIndexTests.Pages();
        var store = new FakeFeed();
        var clock = new Clock(new DateTimeOffset(2036, 7, 6, 17, 16, 0, TimeSpan.Zero));
        var handler = new RefreshHandler(store, pages, [new LocalProgramAdapter()],
            Infrastructure.LocalData.Load(), clock, new CalendarIndex());
        pages.Bodies["/whats-on/"] = Grid.Replace("post-listing__month", "replacement");
        await Assert.ThrowsAsync<InvalidDataException>(() => handler.Handle(new(Calendar), default));
        Assert.Null(store.Latest);
        pages.Bodies["/whats-on/"] = Grid;
        await handler.Handle(new(Calendar), default);
        Assert.Empty(store.Latest!.Listings);
        Assert.Equal(2, pages.Visits.Count);
    }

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
