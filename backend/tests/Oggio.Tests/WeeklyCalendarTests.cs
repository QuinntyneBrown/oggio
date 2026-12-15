// Acceptance Test
// Traces to: L2-056, L2-057
// Description: Verify the weekly calendar reader keeps only explicit, corroborated facts and rejects ambiguous, conflicting or restricted evidence.
using System.Globalization;
using System.Text.Json;
using Oggio.Application.Discovery;
using Oggio.Domain;
using Oggio.Infrastructure;
using Oggio.Infrastructure.Discovery;

namespace Oggio.Tests;

public class WeeklyCalendarTests
{
    private static readonly Source Board = new("Local", "local-weekly",
        new("https://club.example.org/classes/week/?event_type=81&embedded=1&pref_club=100"),
        "America/Toronto", true, "https://example.org/policy", new()
        {
            ["Riverside Centre"] = new(43.6, -79.5, "Riverside") { Street = "10 Water Road" }
        })
    {
        Weekly = new("Children and families", "ON", new("https://example.org/centre"))
    };
    private static readonly DateOnly Monday = new(2030, 3, 4);
    private const string Activity = "Indoor Futsal (7-11 yrs.)";
    private const string Centre = """
        <html><head><link rel=canonical href="https://example.org/centre"></head>
        <body><h1>Riverside</h1><address>10 Water Road</address>
        <iframe src="https://club.example.org/classes/week/?event_type=81&amp;embedded=1&amp;pref_club=100"></iframe>
        </body></html>
        """;

    private static Source Scope(DateOnly monday) => Board with
    {
        Url = new(Board.Url, FormattableString.Invariant($"{monday:yyyy-MM-dd}{Board.Url.Query}"))
    };

    private static string Fixture(DateOnly monday)
    {
        var days = Enumerable.Range(0, 7).Select(monday.AddDays).ToArray();
        var labels = string.Concat(days.Select(day =>
            FormattableString.Invariant($"<div class=day_head><span class=day_name_long>{day:dd dddd MMM}</span></div>")));
        var slots = string.Concat(days.Select(day => FormattableString.Invariant($"""
            <div class=cal_column><div class="class internal-event-day-{day:dd-MM-yyyy}">
            <div class=c_holder><span class=classname>{Activity}</span>
            <span class=time>03:20 pm - 04:45 pm</span></div></div></div>
            """)));
        return $"""
            <html><head><title>Riverside Centre - Online Fitness System | Schedule</title></head><body>
            <span class=week-title>Children and families Week {ISOWeek.GetWeekOfYear(monday.ToDateTime(TimeOnly.MinValue))}</span>
            <a href="https://example.net/booking">next</a>
            <div id=week_schedule><div id=schedule_header>{labels}</div><div id=schedule_content>{slots}</div></div>
            </body></html>
            """;
    }

    [Fact]
    public void ReadsLocalClocksOverTheOffsetChangeAndOmitsUnknownAdmission()
    {
        var items = new WeeklyCalendar().Parse(Scope(Monday), Fixture(Monday)).ToArray();
        Assert.Equal(7, items.Length);
        Assert.All(items, item =>
        {
            Assert.Equal(TimeSpan.FromMinutes(85), item.End - item.Start);
            Assert.Equal("Riverside", item.Venue);
            Assert.True(item.FitsAges([7, 11]));
            Assert.False(item.FitsAges([6, 11]));
            Assert.False(item.FitsAges([]));
            Assert.Null(item.Price);
            Assert.Equal(Scope(Monday).Url.AbsoluteUri, item.Url);
        });
        Assert.Equal(20, items[0].Start.UtcDateTime.Hour);
        Assert.Equal(19, items[^1].Start.UtcDateTime.Hour);
    }

    [Theory]
    [InlineData("Indoor Futsal (7-11 yrs.) ⓡ")]
    [InlineData("Basketball (7-11 yrs.) ⓢ")]
    [InlineData("Members Only Soccer (6-9 years)")]
    [InlineData("Underwater Hockey (18-21 yrs.)")]
    [InlineData("Gym (4-3 yrs)")]
    [InlineData("Climbing (9-12 months)")]
    [InlineData("Basketball")]
    [InlineData("Family Volleyball (7-11 yrs.) - cancelled")]
    [InlineData("Closed (7-11 yrs.)")]
    [InlineData("League Soccer (7-11 yrs.)")]
    public void OnlyUnqualifiedChildSessionsAreEligible(string title)
    {
        var html = Fixture(Monday).Replace(Activity, title);
        Assert.Empty(new WeeklyCalendar().Parse(Scope(Monday), html));
    }

    [Theory]
    [InlineData("class=c_holder", "class=c_holder hidden")]
    [InlineData("class=c_holder", "class=c_holder style='display: none'")]
    [InlineData("class=classname", "class=classname style='visibility:hidden'")]
    [InlineData("class=time", "class=time hidden")]
    [InlineData("03:20 pm", "05:20 pm")]
    [InlineData("03:20 pm", "unconfirmed")]
    [InlineData("<span class=time>", "<span>ⓡ</span><span class=time>")]
    public void OmitsUnusableSlots(string from, string to)
    {
        var html = Fixture(Monday).Replace(from, to);
        Assert.Empty(new WeeklyCalendar().Parse(Scope(Monday), html));
    }

    [Fact]
    public void OmitsTheNonexistentLocalTimeOnTheSpringTransition()
    {
        var html = Fixture(Monday).Replace("03:20 pm", "02:15 am");
        Assert.Equal(6, new WeeklyCalendar().Parse(Scope(Monday), html).Count());
    }

    [Theory]
    [InlineData("Riverside Centre", "Uptown Centre")]
    [InlineData("Children and families", "Other activities")]
    [InlineData("04 Monday Mar", "11 Monday Mar")]
    [InlineData("internal-event-day-04-03-2030", "internal-event-day-04-03-2029")]
    [InlineData("<head>", "<head><meta name=robots content=noindex>")]
    [InlineData("</html>", "")]
    public void AChangedVenueOrWeekCannotReplaceTheSchedule(string from, string to)
    {
        var html = Fixture(Monday).Replace(from, to);
        Assert.Throws<InvalidDataException>(() => new WeeklyCalendar().Parse(Scope(Monday), html).ToArray());
    }

    [Fact]
    public void ChecksTheFullYearOfEachSlotAndOmitsUnconfirmedHolidayHours()
    {
        var first = new DateOnly(2030, 12, 30);
        var dates = new WeeklyCalendar().Parse(Scope(first), Fixture(first)).Select(x => x.Start.UtcDateTime.Date).ToList();
        Assert.Equal(6, dates.Count);
        Assert.Contains(new DateTime(2030, 12, 31), dates);
        Assert.DoesNotContain(new DateTime(2031, 1, 1), dates);
        Assert.Contains(new DateTime(2031, 1, 2), dates);
    }

    private sealed class Timetables(bool incomplete = false) : IFetcher
    {
        public int CentreReads { get; private set; }
        public List<Uri> Urls { get; } = [];
        public Task<Download?> Read(Source source, FeedSnapshot? previous, CancellationToken token)
        {
            if (source.Url == Board.Weekly!.Centre)
            {
                CentreReads++;
                return Task.FromResult<Download?>(new(Centre));
            }
            var expected = Monday.AddDays(7 * Urls.Count);
            Assert.Equal(Scope(expected).Url, source.Url);
            Assert.Null(previous);
            Urls.Add(source.Url);
            return Task.FromResult<Download?>(incomplete && Urls.Count == 2 ? null : new(Fixture(expected)));
        }
    }

    [Theory]
    [InlineData(0, 2)]
    [InlineData(1, 3)]
    [InlineData(6, 3)]
    public async Task FetchesOnlyTheWeeksThatOverlapTheFortnight(int offset, int pages)
    {
        var clock = new Clock(new DateTimeOffset(2030, 3, 4, 8, 0, 0, TimeSpan.Zero).AddDays(offset));
        var f = new Timetables();
        var store = new FakeFeed();
        var refresh = new RefreshHandler(store, f, [new WeeklyCalendar()], LocalData.Load(), clock);
        await refresh.Handle(new(Board), default);
        Assert.Equal(14, store.Latest!.Listings.Length);
        Assert.All(store.Latest.Listings, l => Assert.Contains("Football", l.Interests));
        Assert.Equal("Not due", await refresh.Handle(new(Board), default));
        Assert.Equal(pages, f.Urls.Count);
        Assert.Equal(1, f.CentreReads);
    }

    [Fact]
    public async Task DoesNotSaveAPartialTimetable()
    {
        var clock = new Clock(new DateTimeOffset(2030, 3, 4, 8, 0, 0, TimeSpan.Zero));
        var store = new FakeFeed();
        var refresh = new RefreshHandler(store, new Timetables(true), [new WeeklyCalendar()], LocalData.Load(), clock);
        await Assert.ThrowsAsync<InvalidDataException>(() => refresh.Handle(new(Board), default));
        Assert.Null(store.Latest);
    }

    [Fact]
    public void RejectsAMovedCentreOrChangedProgrammeBeforeReadingTheSchedule()
    {
        var reader = new WeeklyCalendar();
        Assert.True(reader.ConfirmsCentre(Board, Centre));
        Assert.False(reader.ConfirmsCentre(Board, Centre.Replace("10 Water Road", "11 Water Road")));
        Assert.False(reader.ConfirmsCentre(Board, Centre.Replace("Riverside", "Northside")));
        Assert.False(reader.ConfirmsCentre(Board, Centre.Replace("club.example.org", "other.example.org")));
        Assert.False(reader.ConfirmsCentre(Board, Centre.Replace("pref_club=100", "pref_club=200")));
        Assert.False(reader.ConfirmsCentre(Board, Centre.Replace("event_type=81", "event_type=80")));
        Assert.False(reader.ConfirmsCentre(Board, Centre.Replace("<head>", "<head><meta name=robots content=noindex>")));
    }

    [Fact]
    public void RestrictsDirectoriesAndFiltersToPublicProgrammeViews()
    {
        static Registry Read(Source source) =>
            Registry.Read(new MemoryStream(JsonSerializer.SerializeToUtf8Bytes(new Registry([source]))));
        Assert.Single(Read(Board).Sources);
        Assert.DoesNotContain(Registry.Load().Sources, s => s.Format == "local-weekly");
        Assert.Throws<InvalidDataException>(() => Read(Board with { Weekly = null }));
        Assert.Throws<InvalidDataException>(() => Read(Board with { Venues = [] }));
        Assert.Throws<InvalidDataException>(() => Read(Board with { Url = new(Board.Url, "/user/") }));
        Assert.Throws<InvalidDataException>(() => Read(Board with { Url = new(Board.Url.AbsoluteUri + "&name=guest") }));
        Assert.Throws<InvalidDataException>(() => Read(Board with { Weekly = Board.Weekly! with { Province = "xx" } }));
    }
}
