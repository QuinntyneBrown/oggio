// Acceptance Test
// Traces to: L2-056, L2-057
// Description: Verify the season calendar reader keeps only explicit, corroborated facts and rejects ambiguous, conflicting or restricted evidence.
using System.Text.Json;
using Oggio.Application.Discovery;
using Oggio.Domain;
using Oggio.Infrastructure;
using Oggio.Infrastructure.Discovery;

namespace Oggio.Tests;

public class SeasonCalendarTests
{
    private const string Venue = "Pine Hall";
    private const string Intro = "https://theatre.example/family";
    private const string Current = "https://theatre.example/shows/this-run";
    private const string Directory = "https://tourism.example/guide/";
    private const string Office = "https://venue.example/tickets/";
    private const string Story = "Can a pair of shy siblings convince their neighbours to move the parade indoors when the winter storm arrives?";
    private static readonly Source Programme = new("Town", "local-season", new(Intro),
        "America/Toronto", true, "https://theatre.example/terms", new() { [Venue] = new(44, -78) { Street = "14 Pine Street" } })
    {
        BookingPath = new(Office),
        DetailPath = "/shows/",
        Series = new(["now-playing"], [])
        {
            Companion = new(new(Directory), "/guide/", "https://tourism.example/use", true)
        }
    };
    private static readonly DateTimeOffset Now = new(2030, 12, 27, 15, 0, 0, TimeSpan.Zero);

    private static string Page(string url, string body) =>
        $"<html><head><link rel='canonical' href='{url}'></head><body>{body}</body></html>";

    private static Dictionary<string, string> Calendar() => new()
    {
        [Intro] = Page(Intro, $"""
            <nav><a href="{Current}">Now playing</a></nav>
            <main><section><h3>FOR ALL AGES</h3><h6>FAMILY MUSICAL</h6></section>
              <section><a href="{Current}">Latest show</a></section></main>
            """),
        [Current] = Page(Current, $"""
            <main><section><h6>FAMILY MUSICAL</h6>
            <h2>December 31st @ 2:00PM &amp; 7:15pm<br>January 2nd @ 11:00 am</h2>
            <h2>PINE HALL</h2><h2>14 Pine Street, Town</h2>
            <p>{Story}</p><a href="{Office}parade">Book</a></section></main>
            """),
        [Directory] = Page(Directory, "<nav><a href='/guide/parade'>Snow - A Family Musical</a></nav>"),
        [Directory + "parade"] = Page(Directory + "parade", $"""
            <h1>Snow – A Family Musical</h1>
            <section class="event-content">
              <p>Dec 31, 2030 - Jan 2, 2031</p>
              <p>Snow - A Family Musical</p><p>Location: Pine Hall, 14 Pine St, Town</p>
              <p>{Story}</p><a href="{Office}parade">Learn more</a>
            </section>
            """)
    };

    private sealed class Pages(Dictionary<string, string> pages) : IFetcher
    {
        public List<string> Requests { get; } = [];
        public Task<Download?> Read(Source source, FeedSnapshot? previous, CancellationToken token)
        {
            Assert.Null(previous);
            Requests.Add(source.Url.AbsoluteUri);
            return Task.FromResult<Download?>(new(pages[source.Url.AbsoluteUri]));
        }
    }

    private static Registry Load(Source source) => Registry.Read(new MemoryStream(
        JsonSerializer.SerializeToUtf8Bytes(new Registry([source]))));

    [Fact]
    public async Task ARunNeedsBothCalendarsAndOnlyCreatesListedStarts()
    {
        var source = Assert.Single(Load(Programme).Sources);
        var clock = new Clock(Now);
        var store = new FakeFeed();
        var fetch = new Pages(Calendar());
        var catalog = LocalData.Load();
        var budget = await CalendarEstimate.Read([source], store, catalog, Now, default);
        Assert.Equal(4, budget.PageLimit);
        Assert.Equal(2, budget.PolicyLimit);
        var command = new RefreshHandler(store, fetch, [new SeasonCalendar()], catalog, clock, new CalendarIndex());
        await command.Handle(new(source), default);
        Assert.Equal([Intro, Current, Directory, Directory + "parade"], fetch.Requests);
        var rows = store.Latest!.Listings;
        Assert.Equal(3, rows.Length);
        Assert.All(rows, row =>
        {
            Assert.Equal("Snow – A Family Musical", row.Title);
            Assert.Equal(Venue, row.Venue);
            Assert.Equal(Current, row.Url);
            Assert.Contains("Theatre", row.Interests);
            Assert.True(row.UnknownEnd);
            Assert.Null(row.Price);
            Assert.Null(row.VerifiedAt);
        });
        Assert.Equal(Now.AddDays(4).AddHours(4), rows[0].Start);
        Assert.Equal(Now.AddDays(4).AddHours(9).AddMinutes(15), rows[1].Start);
        Assert.Equal(Now.AddDays(6).AddHours(1), rows[2].Start);
        Assert.Equal("Not due", await command.Handle(new(source), default));
        Assert.Equal(4, fetch.Requests.Count);
    }

    [Theory]
    [InlineData(Intro, "FOR ALL AGES", "FOR ALL AGES 16+")]
    [InlineData(Intro, "FOR ALL AGES", "For subscribers")]
    [InlineData(Intro, "Now playing", "Archive")]
    [InlineData(Intro, "href=\"https://theatre.example/shows/this-run\">Latest", "href=\"/other\">Latest")]
    [InlineData(Current, "FAMILY MUSICAL", "OTHER MUSICAL")]
    [InlineData(Current, "14 Pine Street", "15 Pine Street")]
    [InlineData(Current, "January 2nd", "January 3rd")]
    [InlineData(Current, "January 2nd", "January 2th")]
    [InlineData(Current, "7:15pm", "2:00pm")]
    [InlineData(Current, "11:00 am", "11:00")]
    [InlineData(Current, "11:00 am", "00:00 am")]
    [InlineData(Current, "Book", "Book only the noon performance")]
    [InlineData(Current, "</section>", "<h2>January 4th</h2></section>")]
    [InlineData(Current, "</section>", "<a href='https://venue.example/tickets/rain?extra=1'>Reserve</a></section>")]
    [InlineData(Current, "<h2>December", "<h2 hidden>December")]
    [InlineData(Current, "Book", "Sold out")]
    [InlineData(Directory, "</nav>", "<a href='/guide/rain'>Rain - A Family Musical</a></nav>")]
    [InlineData(Directory, "/guide/parade", "/guide/off/parade")]
    [InlineData(Directory + "parade", "Dec 31, 2030", "Dec 30, 2030")]
    [InlineData(Directory + "parade", "2031", "2032")]
    [InlineData(Directory + "parade", "Snow", "Rain")]
    [InlineData(Directory + "parade", "14 Pine St", "14 Pine Lane")]
    [InlineData(Directory + "parade", "Town", "Village")]
    [InlineData(Directory + "parade", "parade indoors", "show outside")]
    [InlineData(Directory + "parade", "tickets/parade", "tickets/rain")]
    [InlineData(Directory + "parade", "Learn more", "For ages 14 and up")]
    [InlineData(Directory + "parade", "Learn more", "Rescheduled")]
    [InlineData(Directory + "parade", "Learn more", "Time: 3pm")]
    [InlineData(Directory + "parade", "Learn more", "Time: 13:45")]
    public async Task RejectsUncertainShowsWithoutInventingTimes(string key, string original, string replacement)
    {
        var pages = Calendar();
        Assert.Contains(original, pages[key]);
        pages[key] = pages[key].Replace(original, replacement);
        var reader = new SeasonCalendar();
        Assert.Empty(reader.Parse(Programme, pages[Intro]));
        foreach (var link in reader.Index(Programme, pages[Intro], new(2030, 12, 27)).Series)
        {
            Assert.Empty(reader.Sessions(Programme, link, pages[Current]));
            Assert.Empty(await reader.Sessions(Programme with { Url = link.Url }, link, pages[Current],
                url => Task.FromResult(pages[url.AbsoluteUri])));
        }
    }

    [Fact]
    public void ReviewsBothHostsAndTheTicketPrefixSeparately()
    {
        var series = Programme.Series!;
        var companion = series.Companion!;
        Assert.Throws<InvalidDataException>(() => Load(Programme with { BookingPath = null }));
        Assert.Throws<InvalidDataException>(() => Load(Programme with { Series = null }));
        Assert.Throws<InvalidDataException>(() => Load(Programme with { BookingPath = new(Directory) }));
        Assert.Throws<InvalidDataException>(() => Load(Programme with { Venues = [] }));
        foreach (var invalid in new[] { companion with { Approved = false }, companion with { DetailPath = "/" },
            companion with { Terms = Intro }, companion with { Url = new(Current) } })
            Assert.Throws<InvalidDataException>(() => Load(Programme with { Series = series with { Companion = invalid } }));
    }
}
