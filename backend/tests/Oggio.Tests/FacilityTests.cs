// Acceptance Test
// Traces to: L2-056, L2-057
// Description: Verify the facility reader keeps only explicit, corroborated facts and rejects ambiguous, conflicting or restricted evidence.
using Oggio.Application.Discovery;
using Oggio.Application.Outings;
using Oggio.Domain;
using Oggio.Infrastructure;
using Oggio.Infrastructure.Discovery;

namespace Oggio.Tests;

public class FacilityTests
{
    private static readonly Source City = Registry.Load().Sources.Single(s => s.Format == "toronto-drop-in") with
    {
        Venues = new() { ["332"] = new(43, -79, "Practice Rink") }
    };
    private static readonly DateTimeOffset Now = new(2030, 1, 1, 14, 0, 0, TimeSpan.Zero);
    private static readonly Listing Session = new("Leisure Skate", Now.AddHours(1), Now.AddHours(2), "Practice Rink",
        43, -79, "https://city.example.org/location/?id=332", 0, 0, 120, [], Now);

    private const string Indoors = """{"success":true,"result":{"total":1,"records":[{"locationid":"332"}]}}""";
    private const string Alert = """
        {"locations":{"id_332":[{"LocationID":332,"Status":2,"Category":"Skate"}],"id_44":[]}}
        """;

    [Theory]
    [InlineData(true, false, true, 4, Notice.Alert)]
    [InlineData(true, true, true, 4, Notice.Unknown)]
    [InlineData(false, false, true, 2, null)]
    [InlineData(true, false, false, 2, null)]
    public async Task SharesTwoOptionalRequestsAcrossTheCalendarAndPreservesItOnFailure(
        bool approved, bool fail, bool ice, int requests, Notice? expected)
    {
        var source = City with { Facilities = City.Facilities! with { Approved = approved } };
        var store = new FakeFeed();
        var web = new Responses(fail, ice);
        var importer = new RefreshHandler(store, web, [new TorontoAdapter()], LocalData.Load(), new Clock(Now));
        Assert.Equal("Checked 1 listings", await importer.Handle(new(source), default));
        var result = Assert.Single(store.Latest!.Listings);
        Assert.Equal(expected, result.Facility?.Status);
        Assert.Equal(requests, web.Requests.Count);
        Assert.Equal(requests, web.Requests.Distinct().Count());
        Assert.Equal("Not due", await importer.Handle(new(source), default));
        Assert.Equal(requests, web.Requests.Count);
    }

    private sealed class Responses(bool fail, bool ice) : IFetcher
    {
        public List<Uri> Requests { get; } = [];
        public Task<Download?> Read(Source source, FeedSnapshot? previous, CancellationToken token)
        {
            Requests.Add(source.Url);
            if (source.Url == City.Facilities!.Indoor) return Task.FromResult<Download?>(new(Indoors));
            if (source.Url == City.Facilities.Notices)
            {
                if (fail) throw new HttpRequestException();
                return Task.FromResult<Download?>(new(Alert));
            }
            const string session = """
                {"success":true,"result":{"total":1,"records":[
                  {"Location ID":332,"Course Title":"Leisure Skate","Age Min":"0","Age Max":"None",
                   "First Date":"2030-01-01","Last Date":"2030-01-01","DayOftheWeek":"Tuesday",
                   "Start Hour":10,"Start Minute":0,"End Hour":11,"End Min":0}
                ]}}
                """;
            return Task.FromResult<Download?>(new(Requests.Count == 1 ? ice ? session : session.Replace("Skate", "Swim")
                : """{"success":true,"result":{"total":0,"records":[]}}"""));
        }
    }

    [Fact]
    public void MatchesExactIdsAndDoesNotExtendRinkNoticesToOtherServices()
    {
        var items = new TorontoAdapter().Annotate([Session, Session with { Title = "Leisure Swim" },
                Session with { Url = "https://city.example.org/location/?id=44" },
                Session with { Url = "https://city.example.org/location/?id=3" }],
            City.Facilities!, Indoors, Alert, Now);
        Assert.Equal(new FacilityCheck(City.Facilities!.Page.AbsoluteUri, true, Notice.Alert, Now), items[0].Facility);
        Assert.Null(items[1].Facility);
        Assert.Equal(Notice.NoneListed, items[2].Facility?.Status);
        Assert.False(items[2].Facility?.ConfirmedIndoor);
        Assert.Equal(Notice.Unknown, items[3].Facility?.Status);
        Assert.Null(items[3].Facility?.CheckedAt);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("<html>")]
    [InlineData("{}")]
    [InlineData("""{"locations":{"id_332":[{"LocationID":99,"Status":1,"Category":"Skate"}]}}""")]
    [InlineData("""{"locations":{"id_332":[{"LocationID":332,"Status":1,"Category":"Pool"}]}}""")]
    [InlineData("""{"locations":{"id_332":[],"id_332":[]}}""")]
    [InlineData("""{"locations":{"id_332":[{"LocationID":332,"Status":9,"Category":"Skate"}]}}""")]
    public void BadSupplementsNeverCreateAClaimOfAvailability(string? data)
    {
        var reader = new TorontoAdapter();
        var one = Assert.Single(reader.Annotate([Session], City.Facilities!,
            Indoors.Replace("total\":1", "total\":2"), data, Now));
        Assert.Equal(Notice.Unknown, one.Facility?.Status);
        Assert.False(one.Facility?.ConfirmedIndoor);
        Assert.Null(one.Facility?.CheckedAt);
    }

    [Fact]
    public void IndoorConfirmationCanBreakATieButDoesNotOverrideAShorterTripOrChildAudience()
    {
        var query = new FamilyQuery("home", new(43, -79, "America/Toronto"), 2, [7], false, 45,
            Enum.GetValues<DayOfWeek>(), new(8, 0), new(20, 0), AdmissionPreference.Any, ["Skating"]);
        var catalog = LocalData.Load();
        var today = Session with { Interests = ["Skating"] };
        var indoor = today with { Facility = new("https://city.example.org/hours", true, Notice.NoneListed, Now) };
        var nearby = today with { Venue = "A rink" };
        var further = indoor with { Venue = "South", Latitude = 42.90 };
        var ageGroup = today with { Venue = "Youth", MinAge = 6, MaxAge = 9, ChildRequired = true };
        var options = Assert.Single(FamilySearch.Find([query], [nearby, indoor, further, ageGroup],
            new StraightLine(catalog), Now, catalog)).Options;
        Assert.Equal(["Youth", "Practice Rink", "A rink", "South"], options.Select(o => o.Event.Venue));
    }

    [Fact]
    public void HideSameDayServiceIssuesAndKeepFutureSessionsWithWarnings()
    {
        var query = new FamilyQuery("house", new(43, -79, "America/Toronto"), 2, [4, 6], false, 35,
            Enum.GetValues<DayOfWeek>(), new(8, 0), new(20, 0), AdmissionPreference.Free, ["Skating"]);
        var data = LocalData.Load();
        var warning = new TorontoAdapter().Annotate([Session], City.Facilities!,
            Indoors, Alert.Replace("\"Status\":2", "\"Status\":0"), Now).Single();
        Assert.Equal(Notice.ClosureReported, warning.Facility?.Status);
        var later = warning with { Start = warning.Start.AddDays(1), End = warning.End.AddDays(1) };
        var normal = later with { Venue = "Ice Pad", Facility = warning.Facility! with { Status = Notice.NoneListed } };
        var family = Assert.Single(FamilySearch.Find([query],
            [warning, later, normal with { Venue = "A Park", Facility = normal.Facility! with { ConfirmedIndoor = false } }, normal],
            new StraightLine(data), Now, data));
        Assert.Equal(["Ice Pad", "A Park", "Practice Rink"], family.Options.Select(x => x.Event.Venue));
        Assert.Equal(Notice.ClosureReported, family.Options[^1].Event.Facility?.Status);
    }
}
