// Acceptance Test
// Traces to: L2-045, L2-056
// Description: Verify two years of changing calendars reach fresh household picks and adult lineups.
using System.Globalization;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Oggio.Application.Discovery;
using Oggio.Application.Outings;
using Oggio.Domain;
using Oggio.Infrastructure;
using Oggio.Infrastructure.Discovery;

namespace Oggio.Tests;

public class YearRoundDiscoveryTests
{
    [Fact]
    public async Task TwoYearsOfChangingCalendarsReachFreshHouseholdPicksAndAdultLineups()
    {
        var sources = Registry.Load(includeLocal: true).Sources;
        var city = sources.Single(s => s.Url.Host == "www.mississauga.ca");
        var arena = sources.Single(s => s.Url.Host == "tourismhamilton.com");
        var digest = sources.Single(s => s.Url.Host == "oakvilledigest.ca");
        var registry = new Registry([city, arena, digest]);
        var catalog = LocalData.Load();
        var travel = new StraightLine(catalog);
        var home = Place.Find("Mississauga", catalog)!;
        var family = new Household(new()
        {
            ["travel"] = ["120"], ["child1-age"] = ["8"], ["child1-name"] = ["Sam"],
            ["child1-interests"] = ["Science", "Books", "Swimming", "Painting"]
        }, home);
        var origin = new DateTimeOffset(2026, 12, 14, 11, 0, 0, TimeSpan.Zero);
        var clock = new Clock(origin);
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        await using var db = new FamilyDb(new DbContextOptionsBuilder<FamilyDb>().UseSqlite(connection).Options);
        await db.Database.MigrateAsync();
        using var index = new PublicCalendarIndex(clock, registry);
        var store = new FeedStore(db, index);
        var monitor = new CalendarMonitor(db, clock);
        var pages = new CalendarIndexTests.Pages();
        var refresh = new RefreshHandler(store, pages,
            [new LocalProgramAdapter(), new LocalVenueAdapter(), new LocalSchemaAdapter()], catalog, clock, new CalendarIndex());
        var dates = Enumerable.Range(0, 27).Select(origin.AddMonths)
            .Concat([origin.AddMonths(1).AddDays(-14), origin.AddMonths(14).AddDays(15),
                origin.AddMonths(15).AddDays(-2), origin.AddMonths(23).AddDays(-9)]).Order().ToArray();
        Assert.Contains(dates, d => d.Month == 2 && d.Day == 29);
        foreach (var date in dates)
        {
            clock.Advance(date - clock.GetUtcNow());
            var day = DateOnly.FromDateTime(date.Date);
            var key = day.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            var interest = day.Month switch { 12 or 1 or 2 => "Books", <= 5 => "Science", <= 8 => "Swimming", _ => "Painting" };
            var page = city.DetailPath + "new-" + key + "/";
            var concert = arena.DetailPath + "show-" + key + "/";
            pages.Bodies.Clear();
            var guide = Assert.IsType<CalendarGuide>(city.Guide);
            var notices = Assert.IsType<ServiceNotice>(city.Notices);
            pages.Bodies[notices.Url.AbsolutePath] = $$"""
                <rss xmlns:atom="http://www.w3.org/2005/Atom"><channel>
                <atom:link href="{{notices.Url}}" rel="self"/>
                <item><title>New community centre</title></item>
                </channel></rss>
                """;
            var current = guide.ArticlePrefix + key + "/";
            pages.Bodies[guide.Url.AbsolutePath] = $"<a href='{current}'>Guide</a></html>";
            pages.Bodies[current] = $"<a href='{new Uri(city.Url, page)}?eventdate={key}T16:00:00&amp;schedule=123'>Guide link</a></html>";
            pages.Bodies[city.Url.AbsolutePath] = $"<a href='{page}?eventdate={key}T16:00:00&amp;schedule=123'>New</a></html>";
            pages.Bodies[page + $"?eventdate={key}T16:00:00&schedule=123"] = $$"""
                <h1 class="event-title">Discovery {{key}}</h1>
                <div aria-label="Event location"><a>Living Arts Centre</a></div>
                <div aria-label="Event age groups"><span class="small">All Ages</span></div>
                <div aria-label="Event categories"><span class="small">{{interest}}</span></div>
                <script type="application/ld+json">
                {"@type":"Event","name":"Discovery {{key}}","location":{"name":"Living Arts Centre"},
                 "startDate":"{{key}}T16:00","endDate":"{{key}}T17:00"}</script></html>
                """;
            pages.Bodies[arena.Url.AbsolutePath] = $"<a href='{concert}'>Show</a></html>";
            pages.Bodies[concert] = $$"""
                <h1 class="banner__title-content">Headline {{key}}</h1>
                <a href="/events-calendar/category/music">Music</a>
                <h2 class="info__date">{{day.ToString("MMMM d, yyyy", CultureInfo.InvariantCulture)}}<br>8:00 pm</h2>
                <a href="/partner/arena">TD Coliseum</a></html>
                """;
            pages.Bodies[digest.Url.AbsolutePath] = $$$"""
                <script type="application/ld+json">
                {"@type":"Event","name":"Outdoor {{{key}}}","description":"All ages","url":"/events/outdoor-{{{key}}}/",
                 "location":{"name":"New park {{{key}}}","geo":{"latitude":43.45,"longitude":-79.71}},
                 "keywords":["hiking"],"startDate":"{{{key}}}T14:00","endDate":"{{{key}}}T15:00"}</script></html>
                """;
            foreach (var source in registry.Sources)
                Assert.StartsWith("Checked 1 listings", await refresh.Handle(new(source), default));
            db.ChangeTracker.Clear();
            var initial = await store.Read(default);
            Assert.Equal(3, initial.Length);
            Assert.All(initial, item => Assert.Null(item.VerifiedAt));
            Assert.Empty(Schedule.Build(family, initial, travel, date, 1, catalog)[0].Picks);
            clock.Advance(TimeSpan.FromHours(2));
            foreach (var source in registry.Sources)
            {
                await refresh.Handle(new(source), default);
                Assert.Equal("ok", (await monitor.Read(source, default))!.Status(clock.GetUtcNow()));
            }
            db.ChangeTracker.Clear();
            var confirmed = await store.Read(default);
            Assert.Equal(3, confirmed.Length);
            Assert.All(confirmed, item =>
            {
                Assert.Contains(key, item.Title);
                Assert.Equal(clock.GetUtcNow(), item.VerifiedAt);
                Assert.NotEmpty(item.Interests);
            });
            var picks = Schedule.Build(family, confirmed, travel, clock.GetUtcNow(), 1, catalog)[0].Picks;
            Assert.Equal("Discovery " + key, picks[0].Title);
            Assert.DoesNotContain(picks, pick => pick.Title.StartsWith("Headline", StringComparison.Ordinal));
            var adult = Assert.Single(LiveLineup.Find(home, confirmed, travel, clock.GetUtcNow(), catalog));
            Assert.Equal("Headline " + key, adult.Event.Title);
            Assert.Equal(20, TimeZoneInfo.ConvertTimeBySystemTimeZoneId(adult.Event.Start, home.Zone).Hour);
        }
    }
}
