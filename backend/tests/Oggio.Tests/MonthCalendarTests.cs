// Acceptance Test
// Traces to: L2-056, L2-057
// Description: Verify the month calendar reader keeps only explicit, corroborated facts and rejects ambiguous, conflicting or restricted evidence.
using System.Globalization;
using Oggio.Application.Discovery;
using Oggio.Infrastructure.Discovery;

namespace Oggio.Tests;

public partial class MonthCalendarTests
{
    private const string Root = "https://calendar.example/events/";
    private static readonly DateOnly Winter = new(2034, 12, 30);
    private static readonly CultureInfo English = CultureInfo.InvariantCulture;
    private static readonly Source Calendar = CalendarIndexTests.Calendar with
    {
        Format = "local-month", Url = new(Root + "month/"), Venues = [],
        NewVenues = new(43.5, 43.8, -79.8, -79.4), Series = new(["kids", "family"], [])
    };
    private readonly MonthCalendar reader = new(Infrastructure.LocalData.Load());

    private sealed record Show(DateOnly Date, string Slug = "winter", string Title = "Printmaking",
        string Description = "For ages 7–12", int Price = 6)
    {
        public string Path => "/events/" + Slug + "/";
        private string Day => Date.ToString("yyyy-MM-dd", English);
        private string Url => Root + Slug + "/";
        private string Cost => Price == 0 ? "Free" : "$" + Price;
        private string Data => $$"""
            <script type="application/ld+json">
            {"@type":"Event","name":"{{Title}}","url":"{{Url}}",
            "eventAttendanceMode":"https://schema.org/OfflineEventAttendanceMode",
            "eventStatus":"https://schema.org/EventScheduled",
            "startDate":"{{Day}}T12:00:00-05:00","endDate":"{{Day}}T15:00:00-05:00",
            "offers":{"@type":"Offer","priceCurrency":"CAD","price":{{Price}},"url":"{{Url}}","availability":"inStock"},
            "location":{"@type":"Place","name":"Art Centre Inc.",
              "geo":{"latitude":43.61,"longitude":-79.61},
              "address":{"streetAddress":"8 Pine Street","addressLocality":"New City"}
            }
            }
            </script>
            """;
        public string Card => Data + $$"""
            <article class="tribe-events-calendar-month__calendar-event status-publish tribe_events_cat-kids tribe_events_cat-family">
            <span class="tribe-events-calendar-month__calendar-event-datetime">
            <time datetime="12:00">12:00 pm</time><time datetime="15:00">3:00 pm</time></span>
            <a class="tribe-events-calendar-month__calendar-event-title-link" rel="bookmark" href="{{Url}}">{{Title}}</a>
            </article>
            """;
        public string Detail => Data + $$"""
            <link rel="canonical" href="{{Url}}">
            <h1 class="tribe-events-single-event-title">{{Title}}</h1>
            <div class="tribe-events-schedule">
            <span class="tribe-event-date-start">{{Date.ToString("MMMM d, yyyy", English)}} @ 12:00 pm</span>
            <span class="tribe-event-time">3:00 pm</span><span class="tribe-events-cost">{{Cost}}</span></div>
            <div class="tribe-events-single-event-description"><p>{{Description}}</p></div>
            <span class="tribe-venue">Art Centre Inc.</span><span class="tribe-street-address">8 Pine Street</span>
            <span class="tribe-locality">New City</span><span class="tribe-events-event-cost">{{Cost}}</span>
            <div class="tribe-events-event-categories">
            <a rel="tag" href="{{Root}}category/kids/">Kids</a><a rel="tag" href="{{Root}}category/family/">Family</a></div>
            </html>
            """;
    }

    private static string Board(DateOnly date, params Show[] items)
    {
        var cells = Enumerable.Range(1, DateTime.DaysInMonth(date.Year, date.Month)).Select(day =>
        {
            var key = new DateOnly(date.Year, date.Month, day);
            var cards = string.Concat(items.Where(s => s.Date == key).Select(s => s.Card));
            return $"<td id='tribe-events-calendar-day-{key:yyyy-MM-dd}'>{cards}</td>";
        });
        return $$"""
            <link rel="canonical" href="{{Root}}">
            <time class="tribe-events-c-top-bar__datepicker-time" datetime="{{date:yyyy-MM}}">
            <span class="tribe-events-c-top-bar__datepicker-desktop">{{date.ToString("MMMM yyyy", English)}}</span></time>
            <a class="tribe-events-c-top-bar__nav-link--next" rel="next" href="{{Root}}month/{{date.AddMonths(1):yyyy-MM}}/">Next</a>
            <table class="tribe-events-calendar-month"><tr>{{string.Concat(cells)}}</tr></table>
            </html>
            """;
    }

    [Fact]
    public void NewlyLinkedVenueAndExactTimesNeedCurrentMatchingCard()
    {
        var show = new Show(Winter);
        var card = Assert.Single(reader.Index(Calendar, Board(Winter, show), Winter).Series);
        var listing = Assert.Single(reader.Sessions(Calendar with { Url = card.Url }, card, show.Detail));
        Assert.True(card.Matches(listing));
        Assert.Equal("Art Centre Inc.", listing.Venue);
        Assert.Equal(6, listing.Price);
        Assert.Equal(7, listing.MinAge);
        Assert.Equal(12, listing.MaxAge);
        Assert.True(listing.ChildRequired);
        Assert.Equal(TimeSpan.FromHours(3), listing.End - listing.Start);
        Assert.Empty(reader.Index(Calendar, Board(Winter, show, show), Winter).Series);
        Assert.Empty(reader.Index(Calendar, Board(Winter, show with { Slug = "repeat/2034-12-30" }), Winter).Series);
        Assert.Empty(reader.Sessions(Calendar, card, show.Detail));
    }

    [Theory]
    [InlineData("2034-12-01", "2034-11-30")]
    [InlineData("December 2034", "December 2033")]
    [InlineData("href=\"" + Root + "\"", "href=\"https://other.example/\"")]
    [InlineData("application/ld+json", "text/plain")]
    [InlineData("</html>", "")]
    public void BrokenBoardsAreNotEmptyMonths(string original, string changed)
    {
        var html = Board(Winter, new Show(Winter));
        Assert.Contains(original, html);
        Assert.Throws<InvalidDataException>(() => reader.Index(Calendar, html.Replace(original, changed), Winter));
        Assert.True(reader.Index(Calendar, Board(Winter), Winter).ConfirmedEmpty);
    }

    [Theory]
    [InlineData("12:00 pm", "11:00 pm")]
    [InlineData("datetime=\"15:00\"", "datetime=\"17:00\"")]
    [InlineData("status-publish", "status-private")]
    [InlineData("rel=\"bookmark\"", "rel=\"nofollow\"")]
    [InlineData("43.61", "41.61")]
    [InlineData("inStock", "https://example.org/InStock")]
    [InlineData("T12:00:00-05:00", "T12:00:00-04:00")]
    [InlineData("CAD", "USD")]
    public void SkipConflictsBeforeFetchingDetails(string original, string changed)
    {
        var html = Board(Winter, new Show(Winter));
        Assert.Empty(reader.Index(Calendar, html.Replace(original, changed), Winter).Series);
    }

    [Theory]
    [InlineData("ages 7–12", "ages 18+")]
    [InlineData("ages 7–12", "ages 10+ and ages 13–16")]
    [InlineData("ages 7–12", "members only")]
    [InlineData("ages 7–12", "sold out")]
    [InlineData("ages 7–12", "ages 7+ with additional $5 cost")]
    [InlineData("inStock", "SoldOut")]
    [InlineData("EventScheduled", "EventCancelled")]
    [InlineData("8 Pine", "5 Pine")]
    [InlineData("category/kids", "category/adults")]
    [InlineData("12:00 pm", "2:00 pm")]
    [InlineData("$6", "$7")]
    public void DiscardChangedOrRestrictedDetails(string original, string changed)
    {
        var show = new Show(Winter);
        var card = Assert.Single(reader.Index(Calendar, Board(Winter, show), Winter).Series);
        Assert.Empty(reader.Sessions(Calendar with { Url = card.Url }, card, show.Detail.Replace(original, changed)));
    }

    private async Task<FakeFeed> Refresh(CalendarIndexTests.Pages pages, DateOnly day, Source? source = null)
    {
        var store = new FakeFeed();
        var clock = new Clock(new DateTimeOffset(day.ToDateTime(new TimeOnly(12, 0)), TimeSpan.Zero));
        var handler = new RefreshHandler(store, pages, [reader], Infrastructure.LocalData.Load(), clock, new CalendarIndex());
        await handler.Handle(new(source ?? Calendar), default);
        return store;
    }

    [Fact]
    public async Task OnlyVisitPublishedNextMonthInsideFourteenLocalDays()
    {
        var pages = new CalendarIndexTests.Pages();
        var today = new Show(Winter);
        var last = new Show(Winter.AddDays(13), "next", "Next workshop");
        var later = new Show(Winter.AddDays(14), "later");
        pages.Bodies[Calendar.Url.AbsolutePath] = Board(Winter, today);
        pages.Bodies[today.Path] = today.Detail;
        pages.Bodies["/events/month/2035-01/"] = Board(last.Date, last, later);
        pages.Bodies[last.Path] = last.Detail;
        var snapshot = (await Refresh(pages, Winter)).Latest!;
        Assert.Equal(2, snapshot.Listings.Length);
        Assert.Equal(0, snapshot.Details!.Failed);
        Assert.Equal(4, pages.Visits.Count);
        Assert.DoesNotContain(pages.Visits, u => u.AbsolutePath == later.Path);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task PartialCalendarKeepsThisMonthWithoutGuessingFutureLinks(bool external)
    {
        var pages = new CalendarIndexTests.Pages();
        var today = new Show(Winter);
        var root = Board(Winter, today);
        pages.Bodies[Calendar.Url.AbsolutePath] = external ? root.Replace(Root + "month", "https://other.example/month") : root;
        pages.Bodies[today.Path] = today.Detail;
        var snapshot = (await Refresh(pages, Winter)).Latest!;
        Assert.Single(snapshot.Listings);
        Assert.Equal(1, snapshot.Details!.Failed);
        Assert.Equal(external ? 2 : 3, pages.Visits.Count);
        Assert.All(pages.Visits, u => Assert.Equal(Calendar.Url.Host, u.Host));
    }

    [Fact]
    public async Task MonthWithManyEventsNeedsAtMostFourEventPages()
    {
        var pages = new CalendarIndexTests.Pages();
        var items = Enumerable.Range(0, 10).Select(i => new Show(Winter, "class-" + i, "Pottery " + i)).ToArray();
        pages.Bodies[Calendar.Url.AbsolutePath] = Board(Winter, items);
        foreach (var item in items) pages.Bodies[item.Path] = item.Detail;
        var snapshot = (await Refresh(pages, Winter.AddDays(-12))).Latest!;
        Assert.Equal(4, snapshot.Listings.Length);
        Assert.Equal(6, snapshot.Details!.Deferred);
        Assert.Equal(5, pages.Visits.Count);
    }
}
