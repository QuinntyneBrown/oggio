// Acceptance Test
// Traces to: L2-056, L2-057
// Description: Verify the daily calendar reader keeps only explicit, corroborated facts and rejects ambiguous, conflicting or restricted evidence.
using Oggio.Application.Discovery;
using Oggio.Domain;
using Oggio.Infrastructure;
using Oggio.Infrastructure.Discovery;

namespace Oggio.Tests;

public class DailyCalendarTests
{
    private readonly Clock clock = new(new DateTimeOffset(2031, 12, 23, 13, 0, 0, TimeSpan.Zero));
    private static readonly Catalog Catalog = LocalData.Load();
    private static readonly Source Venue = CalendarIndexTests.Calendar with
    {
        Format = "local-daily", DetailPath = null,
        Venues = new() { ["Civic Hall"] = new(43, -79) { Street = "23 Elm St, Town" } }
    };
    private const string Activity = """
        <tr><td class=time-slot><p>Daily event at</p><h3>1:15 p.m.</h3></td>
        <td class=event-description>Civic Hall offers a daily puppet show, featuring wildlife stories.</td></tr>
        """;
    private static string Page => $"""
        <html><link rel=canonical href="{Venue.Url}"><div class=opening-info>
        <span class=admission>Admission is FREE!</span>
        <span class=open-when>Open daily, year-round, including public holidays.</span>
        <span class=time>10 a.m. – 4 p.m.</span></div><h4>All ages</h4>
        <a class=location-link>23 Elm St, Town</a><table class=event-table>{Activity}</table></html>
        """;

    [Fact]
    public void ExpandsTheScheduledActivityWithoutInferringTheFinishOrRetainingTheDescription()
    {
        var adapter = new DailyCalendar(Catalog, clock);
        var shows = Verification.Check(null, adapter.Parse(Venue, Page), clock.GetUtcNow(), Catalog);
        Assert.Equal(30, shows.Length);
        Assert.Equal(new DateTimeOffset(2031, 12, 23, 18, 15, 0, TimeSpan.Zero), shows[0].Start);
        Assert.Equal(shows[0].Start.AddDays(29), shows[^1].Start);
        Assert.All(shows, s =>
        {
            Assert.Equal("Daily puppet show", s.Title);
            Assert.Equal("Civic Hall", s.Venue);
            Assert.True(s.UnknownEnd);
            Assert.Equal(0, s.Price);
            Assert.Contains("Theatre", s.Interests);
            Assert.Contains("Animals", s.Interests);
            Assert.Empty(s.Tags);
        });
        Assert.DoesNotContain(Registry.Load().Sources, x => x.Format == adapter.Format);
        Assert.Contains(Registry.Load(true).Sources, x => x.Format == adapter.Format);
    }

    [Fact]
    public async Task RollsTheWindowAtLocalMidnightEvenForAnUnchangedVenuePage()
    {
        var pages = new CalendarIndexTests.Pages { Tag = "\"evergreen\"" };
        pages.Bodies[Venue.Url.AbsolutePath] = Page;
        var store = new FakeFeed();
        var refresh = new RefreshHandler(store, pages, [new DailyCalendar(Catalog, clock)], Catalog, clock);
        clock.Advance(TimeSpan.FromHours(15.5));
        await refresh.Handle(new(Venue), default);
        var today = store.Latest!.Listings[^1].Start;
        clock.Advance(TimeSpan.FromHours(1));
        await refresh.Handle(new(Venue), default);
        Assert.Equal(today.AddDays(1), store.Latest!.Listings[^1].Start);
        Assert.Equal(2, pages.Visits.Count);
    }

    [Theory]
    [InlineData("Daily event at", "Open from")]
    [InlineData("Daily event at", "Some days at")]
    [InlineData("1:15 p.m.", "5:15 p.m.")]
    [InlineData("1:15 p.m.", "1:15 p.m. and 2:15 p.m.")]
    [InlineData("All ages", "Not family friendly")]
    [InlineData("including public holidays", "except holidays")]
    [InlineData("year-round", "in summer")]
    [InlineData("is FREE!", "is free for members")]
    [InlineData("daily puppet show", "weekly puppet show")]
    [InlineData("stories.", "stories. Registration required.")]
    [InlineData("stories.", "stories. Ages 9+.")]
    [InlineData("stories.", "stories. $6.")]
    [InlineData("stories.", "stories. On weekends only.")]
    [InlineData("stories.", "stories. SUSPENDED until June.")]
    [InlineData("<tr>", "<tr hidden>")]
    [InlineData("</html>", "<p>Closed December 25.</p></html>")]
    public void OpeningHoursCannotSubstituteForAnUnrestrictedDailyEvent(string before, string after)
    {
        var adapter = new DailyCalendar(Catalog, clock);
        Assert.Empty(adapter.Parse(Venue, Page.Replace(before, after)));
        Assert.Empty(adapter.Parse(Venue, Page.Replace(Activity, "")));
    }

    [Fact]
    public void RequiresMatchingVenueIdentityAndAVisibleUnambiguousTime()
    {
        var adapter = new DailyCalendar(Catalog, clock);
        Assert.Throws<InvalidDataException>(() => adapter.Parse(Venue, Page.Replace("23 Elm", "28 Elm")).ToArray());
        Assert.Throws<InvalidDataException>(() => adapter.Parse(Venue, Page.Replace("<html>", "<html><base href='/new/'>")).ToArray());
        clock.Advance(TimeSpan.FromDays(70));
        var show = adapter.Parse(Venue, Page).ToArray();
        Assert.Equal(18, show[0].Start.UtcDateTime.Hour);
        Assert.Equal(17, show[^1].Start.UtcDateTime.Hour);
    }
}
