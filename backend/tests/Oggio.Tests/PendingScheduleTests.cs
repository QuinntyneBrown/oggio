// Acceptance Test
// Traces to: L2-056, L2-057, L2-370
// Description: Verify the pending schedule reader keeps only explicit, corroborated facts and rejects ambiguous, conflicting or restricted evidence.
using System.Text.Json;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Oggio.Application.Discovery;
using Oggio.Domain;
using Oggio.Infrastructure;
using Oggio.Infrastructure.Discovery;

namespace Oggio.Tests;

public class PendingScheduleTests
{
    private static readonly Source Board = LinkIndexTests.Site with
    {
        Format = "local-program", Url = new("https://www.mississauga.ca/programmes/")
    };
    private const string Path = "/events/print/?eventdate=2032-05-08T12%253A00%253A00&schedule=22";
    private const string Page = """
        <html><head><link rel="canonical"
            href="https://www.mississauga.ca/calendar/print/?eventdate=2032-05-08T12%3A00%3A00&schedule=22">
        <script type="application/ld+json">{"@type":"Event","name":"Open Studio",
            "location":{"name":"Hall"},"startDate":"2032-05-08T12:00:00","endDate":"2032-05-08T13:30:00",
            "eventStatus":"EventScheduled","eventAttendanceMode":"OfflineEventAttendanceMode"}</script></head>
        <body><main><section class=single-event><h1 class=event-title>Open Studio</h1>
        <div class=event-content><p>Printmaking workshop</p></div>
        <aside><div aria-label="Event date">Saturday, May 8, 2032</div>
        <div aria-label="Event time">12:00 p.m. - 1:30 p.m.</div>
        <div aria-label="Event location"><a>Hall</a></div></aside>
        </section></main></body></html>
        """;
    private const string Sessions = """
        <ul class=recurring-events-schedule>
        <li><span class=font-weight-bold>Saturday May 8, 2032</span>
          <span class=event-time>12:00 p.m. to 1:30 p.m.</span></li>
        <li><a href="?eventdate=2032-05-15T09%253A00%253A00&schedule=24">Saturday May 15, 2032</a>
          <span class=event-time>9:00 a.m. to 10:00 a.m.</span></li>
        </ul>
        """;
    private readonly Clock clock = new(new(2032, 5, 7, 12, 0, 0, TimeSpan.Zero));

    private async Task<FeedSnapshot> Refresh(string html)
    {
        var pages = new LinkIndexTests.Pages();
        var store = new FakeFeed();
        pages.Bodies[Board.Url.AbsolutePath] = $"<html><a href='{Path}'>Open Studio</a></html>";
        pages.Bodies[Path] = html;
        var handler = new RefreshHandler(store, pages, [new LocalProgramAdapter()], LocalData.Load(), clock, new LinkIndex());
        await handler.Handle(new(Board), default);
        Assert.Equal(2, pages.Visits.Count);
        return store.Latest!;
    }

    [Fact]
    public async Task ExactTimeIsVisibleOnlyInAnInventoryFromTheSameRead()
    {
        var snapshot = await Refresh(Page);
        Assert.Empty(snapshot.Listings);
        Assert.Empty(Verification.Merge([snapshot], clock.GetUtcNow()));
        Assert.Equal(1, snapshot.Details!.MissingAudiences);
        var time = Assert.Single(snapshot.Details.PendingAudience!);
        Assert.Equal(new PendingSchedule("Open Studio", "Hall",
            new(2032, 5, 8, 16, 0, 0, TimeSpan.Zero), new(2032, 5, 8, 17, 30, 0, TimeSpan.Zero),
            new Uri(Board.Url, Path).AbsoluteUri), time);
        Assert.DoesNotContain("Printmaking workshop", JsonSerializer.Serialize(snapshot));

        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        await using var db = new FamilyDb(new DbContextOptionsBuilder<FamilyDb>().UseSqlite(connection).Options);
        await db.Database.MigrateAsync();
        using var index = new PublicEventIndex(clock, new([Board]));
        var store = new FeedStore(db, index);
        await store.Put(snapshot, default);
        Assert.Empty(await store.Read(default));
        var inventory = await store.ReadInventory(default);
        Assert.Empty(inventory.Listings);
        Assert.Equal(time, Assert.Single(inventory.PendingAudience));
        using var removed = new PublicEventIndex(clock, new([]));
        Assert.Empty((await new FeedStore(db, removed).ReadInventory(default)).PendingAudience);
        // The time stays on offer until the source is read again, however long that takes (L2-370).
        clock.Advance(Verification.MaxAge);
        Assert.Equal(time, Assert.Single((await store.ReadInventory(default)).PendingAudience));
    }

    [Theory]
    [InlineData("schedule=22", "schedule=25")]
    [InlineData("/calendar/print/", "/calendar/paint/")]
    [InlineData("www.mississauga.ca", "events.example.org")]
    [InlineData("12:00 p.m.", "12:30 p.m.")]
    [InlineData("Saturday, May 8", "Sunday, May 9")]
    [InlineData("13:30:00", "14:30:00")]
    [InlineData(">Hall<", ">Studio<")]
    [InlineData(">Open Studio<", ">Another show<")]
    [InlineData("EventScheduled", "EventCancelled")]
    [InlineData("OfflineEventAttendanceMode", "OnlineEventAttendanceMode")]
    [InlineData("Printmaking workshop", "Adults only")]
    [InlineData("Printmaking workshop", "Sold out")]
    [InlineData("<aside>", "<aside hidden>")]
    [InlineData("<aside>", "<aside><div aria-label='Event age groups'>Teen</div>")]
    [InlineData("<head>", "<head><meta name=robots content=noindex>")]
    public async Task OnlyACorroboratedSessionWithMissingLabelsIsRecorded(string before, string after)
    {
        var html = Page.Replace(before, after);
        Assert.NotEqual(Page, html);
        var snapshot = await Refresh(html);
        Assert.Empty(snapshot.Listings);
        Assert.Null(snapshot.Details!.PendingAudience);
    }

    [Fact]
    public async Task EachRecurringTimeNeedsItsOwnMatchingLinkAndOnlyUpcomingTimesAreKept()
    {
        var html = Page.Replace("</aside>", "</aside>" + Sessions);
        var snapshot = await Refresh(html);
        Assert.Empty(snapshot.Listings);
        var times = snapshot.Details!.PendingAudience!;
        Assert.Equal(2, times.Length);
        Assert.Equal(new DateTimeOffset(2032, 5, 15, 13, 0, 0, TimeSpan.Zero), times[1].Start);
        var wrong = await Refresh(html.Replace("T09%253A", "T11%253A"));
        Assert.Equal(times[0], Assert.Single(wrong.Details!.PendingAudience!));
        var different = await Refresh(html.Replace("to 1:30 p.m.", "to 1:45 p.m."));
        Assert.Null(different.Details!.PendingAudience);
        clock.Advance(TimeSpan.FromDays(3));
        var later = await Refresh(html);
        Assert.Equal(times[1], Assert.Single(later.Details!.PendingAudience!));
    }
}
