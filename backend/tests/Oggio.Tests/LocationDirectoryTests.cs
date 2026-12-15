// Acceptance Test
// Traces to: L2-056, L2-057
// Description: Verify the location directory reader keeps only explicit, corroborated facts and rejects ambiguous, conflicting or restricted evidence.
using System.Text.Json;
using Oggio.Application.Discovery;
using Oggio.Application.Outings;
using Oggio.Domain;
using Oggio.Infrastructure;
using Oggio.Infrastructure.Discovery;

namespace Oggio.Tests;

public class LocationDirectoryTests
{
    private static readonly DateTimeOffset Now = new(2035, 2, 5, 12, 0, 0, TimeSpan.Zero);
    private static readonly IndoorDirectory Directory = new(new("https://town.example.org/list/"),
        "/places/", "https://town.example.org/terms", true);
    private static readonly Source Source = new("Region", "local-drop-in", new("https://calendar.example.org/times/"),
        "America/Toronto", true, "https://calendar.example.org/terms",
        new() { ["Lake Centre"] = new(43, -79) { Street = "24 Blue Blvd W" } })
    {
        IndoorLocations = Directory,
        BookingPath = new("https://booking.example.org/visit/"),
        Programmes = [
            new("skate", "All ages", 3, 120, new("https://town.example.org/skate/"), "Open", "Skate"),
            new("swim", "All ages", 0, 120, new("https://town.example.org/swim/"), "Open", "Swim")
        ]
    };

    private const string Schedule = """
        <html><h1>Lake Centre</h1><div class="visit-a">24 Blue Blvd W, Town</div>
        <p class="trust"><b>Last checked: 2035-02-05</b></p>
        <section class="day" id="d-2035-02-06"><ul><li class="session cat-skate">
          <p class="s-time"><bdi>10:00 am</bdi> to <bdi>11:00 am</bdi></p>
          <p class="s-title">Open Skate <span class="tag">All ages</span></p>
          <p class="s-meta">Free</p>
          <a href="https://booking.example.org/visit/open-skate/4123" class="s-go">Book</a>
        </li></ul></section></html>
        """;
    private const string Row = """
        <tr class="location-row" data-location-index="0" data-location-types="arenas indoor-pools community-centres">
          <td class="locations-list-column-branch">
            <a class="location-name" href="https://town.example.org/places/lake/">Lake Centre</a>
            <div class="location-address">24 Blue Boulevard West</div>
          </td>
        </tr>
        """;
    private const string NoticeRow = """
        <tr class="alert-wrapper"><td><div class="location-alerts">Planned pool maintenance</div></td></tr>
        """;
    private static string Table(string rows) => """
        <html><head><link rel="canonical" href="https://town.example.org/list/"></head>
        <body><main><table class="locations-table"><tbody>
        """ + rows + "</tbody></table></main></body></html>";

    private readonly DropInCalendar reader = new();
    private Listing Session(string rows, string schedule = Schedule) =>
        Assert.Single(reader.Read(Source, schedule, reader.Directory(Directory, Table(rows), Now)).Listings);

    [Fact]
    public void RequiresSameStreetActivityAndLocationAndUsesOnlyTheAdjacentNotice()
    {
        var other = Row.Replace("\"0\"", "\"1\"").Replace("/lake/", "/west/").Replace("Lake Centre", "West Centre");
        var skate = Session(Row + other + NoticeRow);
        Assert.Equal(new FacilityCheck("https://town.example.org/places/lake/", true, Notice.NoneListed, Now), skate.Facility);
        Assert.Equal(Notice.SiteNotice, Session(Row + NoticeRow + other).Facility?.Status);
        var swim = Schedule.Replace("Skate", "Swim").Replace("skate", "swim");
        Assert.True(Session(Row, swim).Facility?.ConfirmedIndoor);
        Assert.Null(Session(Row.Replace("arenas ", "")).Facility);
        Assert.Null(Session(Row.Replace("indoor-pools", "outdoor-pools"), swim).Facility);
        Assert.Null(Session(Row.Replace("arenas", "arenas outdoor-rinks")).Facility);
        Assert.Null(Session(Row.Replace("indoor-pools", "indoor-pools outdoor-pools"), swim).Facility);
        Assert.Null(Session(Row.Replace("Lake Centre", "Lake Centre South")).Facility);
        foreach (var change in new[] { "24 Blue Blvd", "24 Blue Blvd E", "24 Blue Road W", "240 Blue Blvd W" })
            Assert.Null(Session(Row.Replace("24 Blue Boulevard West", change)).Facility);
        var different = reader.Directory(Directory with { DetailPath = "/more/" },
            Table(Row.Replace("/places/", "/more/")), Now);
        Assert.NotNull(different);
        Assert.Null(Assert.Single(reader.Read(Source, Schedule, different).Listings).Facility);
        Assert.Null(Assert.Single(reader.Parse(Source, Schedule)).Facility);
    }

    [Fact]
    public void IgnoresAnAmbiguousOrUnavailableDirectoryAndKeepsTheCalendar()
    {
        var second = Row.Replace("\"0\"", "\"1\"");
        foreach (var rows in new[] { Row + Row, Row + second.Replace("/lake/", "/west/"),
            Row + second.Replace("Lake Centre", "Second"), Row + NoticeRow + NoticeRow, NoticeRow + Row,
            Row + "<tr><td>Other notice</td></tr>", Row.Replace("class=\"location-name\"", "hidden class=\"location-name\""),
            Row.Replace("<td ", "<td style='display:none' "), Row.Replace("town.example.org", "elsewhere.example.org"),
            Row.Replace("/places/", "/other/"), Row.Replace("/lake/", "/lake/?tab=1"), Row.Replace("/lake/", "/../lake/") })
            Assert.Null(Session(rows).Facility);
        foreach (var html in new[] { Table(Row).Replace("</html>", ""), Table(Row).Replace("list/", "list/old/"),
            Table(Row).Replace("<head>", "<head><meta name=robots content=noindex>"),
            Table(Row).Replace("<head>", "<head><base href='https://elsewhere.example.org/'>") })
            Assert.Null(reader.Directory(Directory, html, Now));
        Assert.Null(reader.Directory(Directory with { Approved = false }, Table(Row), Now));
    }

    [Fact]
    public async Task SharesOnePagePerPassAndNeverReusesOldFacilityEvidence()
    {
        var second = Source with { Url = new("https://calendar.example.org/other/") };
        var clock = new Clock(Now);
        var catalog = LocalData.Load();
        var plan = await CalendarEstimate.Read([Source, second], null, catalog, Now, default);
        Assert.Equal(3, plan.PageLimit);
        Assert.Equal(5, plan.RequestLimit);
        Assert.Equal(1, plan.Publishers.Single(p => p.Host == Directory.Url.Host).PageLimit);
        var pages = new CalendarIndexTests.Pages { Tag = "schedule" };
        pages.Bodies["/times/"] = pages.Bodies["/other/"] = Schedule;
        pages.Bodies["/list/"] = Table(Row + NoticeRow);
        var feeds = new[] { new FakeFeed(), new FakeFeed() };
        async Task RefreshBoth(Notice? expected)
        {
            var shared = new LocationDirectories();
            foreach (var (source, feed) in new[] { Source, second }.Zip(feeds))
            {
                var importer = new RefreshHandler(feed, pages, [reader], catalog, clock);
                var request = new Refresh(source) { Directories = shared };
                Assert.Equal("Checked 1 listings", await importer.Handle(request, default));
                Assert.Equal(expected, Assert.Single(feed.Latest!.Listings).Facility?.Status);
                Assert.Equal("Not due", await importer.Handle(request, default));
            }
        }
        await RefreshBoth(Notice.SiteNotice);
        Assert.Equal(3, pages.Visits.Count);
        Assert.Single(pages.Visits, u => u == Directory.Url);
        clock.Advance(TimeSpan.FromHours(2));
        pages.Bodies.Remove("/list/");
        await RefreshBoth(null);
        Assert.Equal(6, pages.Visits.Count);
        clock.Advance(TimeSpan.FromHours(2));
        pages.Bodies["/list/"] = Table(Row) + new string(' ', 512 * 1024);
        await RefreshBoth(null);
        Assert.Equal(9, pages.Visits.Count);
        clock.Advance(TimeSpan.FromHours(2));
        pages.Bodies["/list/"] = Table(Row);
        await RefreshBoth(Notice.NoneListed);
        Assert.Equal(12, pages.Visits.Count);
        Assert.DoesNotContain(pages.Visits, u => u.AbsolutePath.StartsWith("/places/", StringComparison.Ordinal));
    }

    [Fact]
    public async Task LimitsTheDirectoryToApprovedProgrammeOperators()
    {
        static Registry Read(Source board) =>
            Registry.Read(new MemoryStream(JsonSerializer.SerializeToUtf8Bytes(new Registry([board]))));
        Assert.Single(Read(Source).Sources);
        foreach (var item in new[] { Source with { Programmes = null },
            Source with { Venues = new() { ["Lake Centre"] = new(43, -79) } },
            Source with { IndoorLocations = Directory with { Terms = "https://different.example.org/terms" } },
            Source with { IndoorLocations = Directory with { DetailPath = "/../places/" } },
            Source with { IndoorLocations = Directory with { Url = new("https://town.example.org/list/?user=1") } },
            Source with { IndoorLocations = new(new("https://other.example.org/sites/"), "/places/",
                "https://other.example.org/terms", true) } })
            Assert.Throws<InvalidDataException>(() => Read(item));
        var disabled = Source with { IndoorLocations = Directory with { Approved = false } };
        var catalog = LocalData.Load();
        var plan = await CalendarEstimate.Read([disabled], null, catalog, Now, default);
        Assert.Equal(1, plan.PageLimit);
        var store = new FakeFeed { Response = new(Schedule) };
        await new RefreshHandler(store, store, [reader], catalog, new Clock(Now)).Handle(new(disabled), default);
        Assert.Equal(1, store.Reads);
        Assert.Null(Assert.Single(store.Latest!.Listings).Facility);
    }

    [Fact]
    public void GeneralNoticeIsNotAConfirmedServiceClosure()
    {
        var query = new FamilyQuery("house", new(43, -79, "America/Toronto"), 1, [8], false, 35,
            Enum.GetValues<DayOfWeek>(), new(8, 0), new(20, 0), AdmissionPreference.Free, ["Skating"]);
        var data = LocalData.Load();
        var item = Session(Row + NoticeRow);
        var today = item with { Start = item.Start.AddDays(-1), End = item.End.AddDays(-1),
            Interests = ["Skating"], VerifiedAt = Now };
        var normal = today with { Venue = "Other", Facility = null };
        var choices = FamilySearch.Find([query], [today, normal], new StraightLine(data), Now, data);
        Assert.Equal(["Other", "Lake Centre"], Assert.Single(choices).Options.Select(x => x.Event.Venue));
        var strict = new FamilyAvailability([]) { RequireScheduleCheck = true };
        var checkedOnly = FamilySearch.Find([query], [today, normal], new StraightLine(data), Now, data, 14, strict);
        Assert.Equal("Other", Assert.Single(Assert.Single(checkedOnly).Options).Event.Venue);
    }
}
