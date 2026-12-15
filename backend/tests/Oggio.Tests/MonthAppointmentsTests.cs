// Acceptance Test
// Traces to: L2-056, L2-057
// Description: Verify the month appointments reader keeps only explicit, corroborated facts and rejects ambiguous, conflicting or restricted evidence.
using System.Text.Json;
using Oggio.Application.Discovery;
using Oggio.Infrastructure.Discovery;

namespace Oggio.Tests;

public partial class MonthCalendarTests
{
    private static readonly AppointmentBoard Programme = new(new("https://museum.example/public/Events_Calendar.aspx"),
        "https://museum.example/terms", true, "Art Centre Inc.", "8 Pine Street", "New City",
        "8 Pine Street, New City ON, L2W 1Y4");
    private static Source Exhibitions => Calendar with
    {
        Series = Calendar.Series! with { Appointments = Programme }
    };

    private static Show Workshop => new(Winter, "creative-lab/2034-12-30", "Creative lab",
        "Explore our exhibitions with self-guided art projects. Included in admission. Members are free.");
    private static string Included(string page) => page
        .Replace("\"price\":6", "\"price\":\"included in admission\"")
        .Replace("$6", "included in admission")
        .Replace("status-publish", "status-publish tribe-recurring-event");

    private const string Appointment = """
        {"domElements":["entry-5"],"id":"public5","visible":true,"subject":"Creative lab","toolTip":"Creative lab",
        "timeZoneID":"","start":"2034/12/30 12:00","end":"2034/12/30 15:00",
        "attributes":{"StartText":"Start: 12/30/2034","EndText":"End: 12/30/2034"}}
        """;

    private static string ProgrammePage(string record = Appointment) => $$"""
        <link rel="canonical" href="{{Programme.Url}}">
        <div class="rsHeader"><h2>Dec, 2034</h2></div>
        <table class="rsContentTable"><tr><td>
        <a class="rsDateHeader" href="#2034-12-30" title="12/30/2034">30</a>
        <div class="rsApt" id="entry-5" title="Creative lab"><div class="rsAptContent">Creative lab</div></div>
        </td></tr></table>
        <script>$create(Telerik.Web.UI.RadScheduler, {"appointments":{{JsonSerializer.Serialize("[" + record + "]")}}}, null);</script>
        <footer><p>8 Pine Street, New City ON, L2W 1Y4</p></footer></html>
        """;

    [Fact]
    public async Task UsesOnePublicTimetableForMuseumDropInsAndDoesNotAssumeFreeAdmission()
    {
        var store = new FakeFeed();
        var pages = new CalendarIndexTests.Pages();
        var clock = new Clock(new DateTimeOffset(2034, 12, 30, 13, 0, 0, TimeSpan.Zero));
        var handler = new RefreshHandler(store, pages, [reader], Infrastructure.LocalData.Load(), clock, new CalendarIndex());
        pages.Bodies[Exhibitions.Url.AbsolutePath] = Included(Board(Winter, Workshop));
        pages.Bodies[Programme.Url.AbsolutePath] = ProgrammePage();
        pages.Bodies["/events/month/2035-01/"] = Board(Winter.AddMonths(1));
        pages.Bodies[Workshop.Path] = Included(Workshop.Detail);
        await handler.Handle(new(Exhibitions), default);
        var item = Assert.Single(store.Latest!.Listings);
        Assert.Equal(0, store.Latest.Details!.Failed);
        Assert.Null(item.Price);
        Assert.True(item.FitsAges([3, 6, 10, 12]));
        Assert.Equal(TimeSpan.FromHours(3), item.End - item.Start);
        var search = Oggio.Application.Outings.SearchTopics.Include([item], Infrastructure.LocalData.Load());
        Assert.Contains("Crafts", Assert.Single(search).Interests);
        Assert.Equal(Workshop.Path, new Uri(item.Url).AbsolutePath);
        Assert.Equal(1, pages.Visits.Count(v => v.IdnHost == Programme.Url.IdnHost));
    }

    [Theory]
    [InlineData("12:00", "11:00")]
    [InlineData("15:00", "14:00")]
    [InlineData("2034/12/30", "2034/12/31")]
    [InlineData("true", "false")]
    [InlineData("entry-5", "entry-6")]
    [InlineData("Creative lab", "Ceramics lab")]
    [InlineData("12/30/2034", "12/31/2034")]
    public void ConfirmEachDayAgainstPublicHoursBeforeRequestingDetails(string before, string after)
    {
        var links = reader.Index(Exhibitions, Included(Board(Winter, Workshop)), Winter).Series;
        Assert.Single(links);
        var changed = Appointment.Replace(before, after);
        Assert.NotEqual(Appointment, changed);
        Assert.Empty(reader.MatchAppointments(Exhibitions, links, Winter, ProgrammePage(changed)));
    }

    [Theory]
    [InlineData("creative-lab/2035-12-30")]
    [InlineData("creative-lab/2034-12-31")]
    [InlineData("creative-lab/2034-02-30")]
    [InlineData("creative-lab/2034-12-30/order")]
    [InlineData("other/creative-lab/2034-12-30")]
    [InlineData("creative-lab/%32%30%33%34-12-30")]
    [InlineData("creative-lab/2034-12-30?checkout=yes")]
    public void RecurringUrlsOnlyAllowThePublishedIsoDay(string path)
    {
        var html = Included(Board(Winter, Workshop with { Slug = path }));
        Assert.Empty(reader.Index(Exhibitions, html, Winter).Series);
    }

    [Fact]
    public void NeverTrustAHiddenEntryOrAnAmbiguousClock()
    {
        var links = reader.Index(Exhibitions, Included(Board(Winter, Workshop)), Winter).Series;
        Assert.Empty(reader.MatchAppointments(Exhibitions, links, Winter, ProgrammePage(Appointment + "," + Appointment)));
        Assert.Empty(reader.MatchAppointments(Exhibitions, links, Winter, ProgrammePage().Replace("<td>", "<td hidden>")));
        Assert.Empty(reader.MatchAppointments(Exhibitions, links, Winter,
            ProgrammePage().Replace("#2034-12-30", "#2034-12-29")));
        var link = Assert.Single(links);
        var detail = Exhibitions with { Url = link.Url };
        Assert.Empty(reader.Sessions(detail, link, Included(Workshop.Detail)));
        var confirmed = Assert.Single(reader.MatchAppointments(Exhibitions, links, Winter, ProgrammePage()));
        Assert.Empty(reader.Sessions(detail, confirmed, Included(Workshop.Detail).Replace("Members are free", "Adults only")));
        Assert.Empty(reader.Sessions(detail, confirmed, Included(Workshop.Detail).Replace("included in admission", "Free")));
    }

    [Theory]
    [InlineData("8 Pine", "8 Elm")]
    [InlineData("Dec, 2034", "Dec, 2035")]
    [InlineData("RadScheduler", "Changed")]
    [InlineData("Events_Calendar.aspx", "SignIn.aspx")]
    public void WrongVenueOrTimetableCannotConfirmAnOtherwiseMatchingSeries(string before, string after)
    {
        var links = reader.Index(Exhibitions, Included(Board(Winter, Workshop)), Winter).Series;
        Assert.Throws<InvalidDataException>(() =>
            reader.MatchAppointments(Exhibitions, links, Winter, ProgrammePage().Replace(before, after)));
    }

    [Fact]
    public async Task FailureIsReportedAndOrdinaryEventsRemainAvailable()
    {
        var store = new FakeFeed();
        var pages = new CalendarIndexTests.Pages();
        var clock = new Clock(new DateTimeOffset(2034, 12, 30, 13, 0, 0, TimeSpan.Zero));
        var handler = new RefreshHandler(store, pages, [reader], Infrastructure.LocalData.Load(), clock, new CalendarIndex());
        var single = new Show(Winter, "pottery", "Paper folding", Price: 9);
        pages.Bodies[Exhibitions.Url.AbsolutePath] = Included(Board(Winter, Workshop, single));
        pages.Bodies["/events/month/2035-01/"] = Board(Winter.AddMonths(1));
        pages.Bodies[single.Path] = single.Detail;
        await handler.Handle(new(Exhibitions), default);
        Assert.Equal(single.Title, Assert.Single(store.Latest!.Listings).Title);
        Assert.Equal(1, store.Latest.Details!.Failed);
        Assert.DoesNotContain(pages.Visits, v => v.AbsolutePath == Workshop.Path);
    }

    [Fact]
    public async Task DisabledBoardsNeverExpandMonthlyScopeOrRequestLimits()
    {
        var disabled = Exhibitions with { Series = Exhibitions.Series! with { Appointments = Programme with { Approved = false } } };
        var board = Included(Board(Winter, Workshop));
        Assert.Empty(reader.Index(disabled, board, Winter).Series);
        var now = new DateTimeOffset(2034, 12, 30, 13, 0, 0, TimeSpan.Zero);
        var catalog = Infrastructure.LocalData.Load();
        var enabled = await CalendarEstimate.Read([Exhibitions], null, catalog, now, default);
        var plain = await CalendarEstimate.Read([disabled], null, catalog, now, default);
        Assert.Equal(plain.PageLimit + 1, enabled.PageLimit);
        Assert.Equal(1, Assert.Single(enabled.Publishers, p => p.Host == Programme.Url.Host).PageLimit);
    }
}
