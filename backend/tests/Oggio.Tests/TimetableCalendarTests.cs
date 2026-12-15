// Acceptance Test
// Traces to: L2-056, L2-057
// Description: Verify the timetable calendar reader keeps only explicit, corroborated facts and rejects ambiguous, conflicting or restricted evidence.
using System.Globalization;
using System.Text.Json;
using Oggio.Application.Discovery;
using Oggio.Infrastructure;
using Oggio.Infrastructure.Discovery;

namespace Oggio.Tests;

public class TimetableCalendarTests
{
    private readonly TimetableCalendar reader = new(LocalData.Load());
    private static readonly Source Board = CalendarIndexTests.Calendar with
    {
        Format = "local-timetable", Series = new(["kids", "culture"], [])
    };
    private static readonly Source Detail = Board with { Url = new(Board.Url, "/events/family-day/") };
    private static readonly DateOnly Day = new(2033, 2, 20);
    private static string Date(DateOnly day) => day.ToString("ddd, MMM d, yyyy", CultureInfo.InvariantCulture);

    private static string Index(DateOnly day) => $"""
        <html><link rel=canonical href="{Board.Url}"><div class=wo-event>
        <div class=term-tags><div>Kids</div></div><div class=price-note>FREE</div>
        <a class=col href="{Detail.Url}"><div class=date-copy>
        <div>{Date(day)}<span>•</span>3:00pm</div><div>Studio Day</div></div></a></div></html>
        """;

    private static string Page(DateOnly day) => $"""
        <html><link rel=canonical href="{Detail.Url}"><body><header><div>
        <p>{Date(day)} ↑ Various times</p><h1>Studio Day</h1><p>Intergenerational arts</p></div></header>
        <section id=about>Drop in for a new experience.</section>
        <section id=datetime><div class=leftcol>
        <div class=row><div>{day.ToString("ddd, MMMM d", CultureInfo.InvariantCulture)}</div>
          <div class="col-auto text-end">3:00pm ↑ 3:20pm<sup>1</sup></div></div>
        <div class=row><div></div><div class="col-auto text-end">3:30pm ↑ 4:00pm<sup>2</sup></div></div>
        <div class=text-end><sup>1</sup>Family songs</div><div class=text-end><sup>2</sup>Our stories</div>
        <div class=row><span>Free admission</span><span>No tickets required</span></div></div></section>
        <section id=venue><div class=pt-2>Hall</div></section></body></html>
        """;

    [Theory]
    [InlineData(2033, 2, 20, 20)]
    [InlineData(2034, 7, 13, 19)]
    [InlineData(2036, 2, 29, 20)]
    [InlineData(2041, 1, 2, 20)]
    public async Task ResolvesEveryPublishedTimeAndItsOwnTopicAcrossSeasons(int year, int month, int number, int hour)
    {
        var day = new DateOnly(year, month, number);
        var pages = new CalendarIndexTests.Pages();
        pages.Bodies[Board.Url.AbsolutePath] = Index(day);
        pages.Bodies[Detail.Url.AbsolutePath] = Page(day);
        var store = new FakeFeed();
        var clock = new Clock(new DateTimeOffset(year, month, number, hour, 0, 0, TimeSpan.Zero).AddDays(-5));
        var refresh = new RefreshHandler(store, pages, [reader], LocalData.Load(), clock, new CalendarIndex());
        await refresh.Handle(new(Board), default);
        var rows = store.Latest!.Listings;
        Assert.Equal(2, pages.Visits.Count);
        Assert.Equal(2, rows.Length);
        Assert.Equal(hour, rows[0].Start.UtcDateTime.Hour);
        Assert.Equal(20, (rows[0].End - rows[0].Start).TotalMinutes);
        Assert.Equal(30, (rows[1].End - rows[1].Start).TotalMinutes);
        Assert.Equal("Live music", rows[0].Category);
        Assert.Equal("Books", rows[1].Category);
        Assert.All(rows, e => Assert.Equal(0, e.Price));
    }

    [Theory]
    [InlineData("Intergenerational", "Private")]
    [InlineData("Intergenerational", "Not for all ages")]
    [InlineData("Drop in", "Ages 18+")]
    [InlineData("Drop in", "Sold out")]
    [InlineData("Drop in", "Virtual workshop")]
    [InlineData("Drop in", "Admission fee $15")]
    [InlineData("No tickets required", "Reserve")]
    [InlineData("Hall", "Other")]
    [InlineData("Studio Day", "Winter Studio")]
    [InlineData("3:00pm", "3:05pm")]
    [InlineData("3:30pm", "3:10pm")]
    [InlineData("3:20pm", "3:00pm")]
    [InlineData("<sup>2</sup>Our", "<sup>3</sup>Our")]
    [InlineData("<sup>2</sup>Our", "<sup>1</sup>Our")]
    [InlineData("2033", "2035")]
    [InlineData("<link", "<meta name=robots content=noindex><link")]
    public void ChangedOrAmbiguousDetailsReceiveNoCredit(string old, string replacement)
    {
        var run = Assert.Single(reader.Index(Board, Index(Day), Day).Series);
        Assert.Empty(reader.Sessions(Detail, run, Page(Day).Replace(old, replacement)));
    }

    [Fact]
    public void ASharedTimetableProtectsItsEarliestPublishedDay()
    {
        var later = Index(Day.AddDays(3));
        var html = Index(Day).Replace("</html>", later[later.IndexOf("<div class=wo-event>", StringComparison.Ordinal)..]);
        var run = Assert.Single(reader.Index(Board, html, Day).Series);
        var local = new DateTimeOffset(Day.ToDateTime(TimeOnly.MinValue), TimeSpan.FromHours(-5));
        Assert.True(run.CanPauseEmpty(local.AddMinutes(-1)));
        Assert.False(run.CanPauseEmpty(local));
        Assert.False(run.CanPauseEmpty(local.AddDays(1)));
    }

    [Fact]
    public void RejectsUnknownScopesAndUntrustedLinks()
    {
        static Registry Load(Source source)
        {
            using var file = new MemoryStream(JsonSerializer.SerializeToUtf8Bytes(new Registry([source])));
            return Registry.Read(file);
        }
        Assert.Equal(Board.Url, Load(Board).Sources.Single().Url);
        Assert.Throws<InvalidDataException>(() => Load(Board with { Series = null }));
        Assert.Throws<InvalidDataException>(() => Load(Board with { DetailPath = null }));
        Assert.Throws<InvalidDataException>(() => Load(Board with { Venues = [] }));
        Assert.Empty(reader.Index(Board, Index(Day), Day.AddDays(1)).Series);
        var unavailable = reader.Index(Board, Index(Day).Replace("FREE", "FREE*"), Day);
        Assert.Empty(unavailable.Series);
        Assert.True(unavailable.ConfirmedEmpty);
        Assert.False(reader.Index(Board, Index(Day).Replace("wo-event", "other"), Day).ConfirmedEmpty);
        Assert.DoesNotContain(Registry.Load().Sources, s => s.Format == "local-timetable");
        Assert.Empty(reader.Index(Board, Index(Day).Replace(Detail.Url.AbsoluteUri, "/other/item"), Day).Series);
        Assert.Empty(reader.Index(Board, Index(Day).Replace("<a ", "<a rel=nofollow "), Day).Series);
    }
}
