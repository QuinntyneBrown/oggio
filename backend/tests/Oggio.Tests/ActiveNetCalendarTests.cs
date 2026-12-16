// Acceptance Test
// Traces to: L2-054, L2-055, L2-056, L2-057
// Description: Verify the Active Mississauga catalogue reader lists only confirmed library sessions, posts just the reviewed search and treats one host's redirected robots policy as absent.
using System.Net;
using System.Text.Json;
using System.Text.Json.Nodes;
using Oggio.Application.Discovery;
using Oggio.Domain;
using Oggio.Infrastructure;
using Oggio.Infrastructure.Discovery;

namespace Oggio.Tests;

public class ActiveNetCalendarTests
{
    private static readonly Source Source = new("Local", "local-activenet",
        new("https://book.example/town/rest/activities/list?locale=en-US"), "America/Toronto", true,
        "https://book.example/town/terms", new() { ["Lake Library"] = new(43.6, -79.6) })
    {
        Activities = new(["7"], ["5"])
    };
    private static readonly DateOnly First = new(2032, 3, 10);
    private readonly ActiveNetCalendar reader = new();

    // Wednesday 10 March 2032. The clocks change on Sunday 14 March.
    private static JsonObject Entry(int id = 41, string name = "Family Storytime", bool single = true) => JsonNode.Parse($$"""
        {
          "id":{{id}},"name":"{{name}}","item_type":1,"parent_activity":false,"num_of_sub_activities":0,
          "only_one_day":{{(single ? "true" : "false")}},"total_open":25,
          "urgent_message":{"group_id":0,"status_description":""},
          "location":{"label":"Lake Library"},
          "age_min_year":0,"age_min_month":0,"age_min_week":0,"age_max_year":0,"age_max_month":0,"age_max_week":0,
          "ages":"Any","date_range_start":"{{(single ? "2032-03-12" : "2032-01-07")}}","date_range_end":"{{(single ? "" : "2032-03-31")}}",
          "days_of_week":"{{(single ? "Fri" : "Wed")}}","time_range":"11:00 AM - Noon","search_from_price":null,
          "detail_url":"https://elsewhere.example/town/Activity_Search/family-storytime/{{id}}?locale=en-US"
        }
        """)!.AsObject();

    private static string List(JsonObject[] rows, int page = 1, int? total = null) => JsonSerializer.Serialize(new
    {
        headers = new
        {
            page_info = new
            {
                page_number = page, total_records_per_page = 20, total_records = total ?? rows.Length,
                total_page = Math.Max(1, ((total ?? rows.Length) + 19) / 20)
            }
        },
        body = new { activity_items = rows }
    });

    private static JsonObject Run(string begin = "2032-01-07", string end = "2032-03-31", string days = "Wed",
        string from = "18:30:00", string to = "19:00:00") => JsonNode.Parse($$"""
        {"beginning_date":"{{begin}}","ending_date":"{{end}}","weeks_of_month":"","exception_dates":[],
         "pattern_dates":[{"weekdays":"{{days}}","starting_time":"{{from}}","ending_time":"{{to}}"}]}
        """)!.AsObject();

    private static string Dates(int id, params JsonObject[] runs) => JsonSerializer.Serialize(new
    {
        body = new
        {
            meeting_and_registration_dates = new
            {
                activity_id = id, no_meeting_dates = false, additional_dates = Array.Empty<string>(), activity_patterns = runs
            }
        }
    });

    private static readonly Uri Pattern = new("https://book.example/town/rest/activity/detail/meetingandregistrationdates/52?locale=en-US");

    private Listing[] Read(Action<JsonObject> change)
    {
        var item = Entry();
        change(item);
        return reader.Parse(Source, List([item])).ToArray();
    }

    private Listing[] Weekly(Action<JsonObject>? change = null, params JsonObject[] runs)
    {
        var item = Entry(52, single: false);
        change?.Invoke(item);
        return reader.Repeats(Source, List([item]), Pattern, Dates(52, runs), First).ToArray();
    }

    private sealed class Posts : IFetcher
    {
        public Dictionary<string, string> Bodies { get; } = [];
        public List<Source> Visits { get; } = [];
        public Task<Download?> Read(Source source, FeedSnapshot? previous, CancellationToken token)
        {
            Visits.Add(source);
            return Task.FromResult<Download?>(Bodies.TryGetValue(source.Url.PathAndQuery, out var body) ? new(body) : null);
        }
    }

    [Fact]
    public async Task ReadsSingleDatesFromTheSearchAndWeeklyDatesFromEachProgrammePage()
    {
        var pages = new Posts();
        var missing = Entry(53, "Chess Club", single: false);
        pages.Bodies["/town/rest/activities/list?locale=en-US"] =
            List([Entry(), Entry(52, "Baby Storytime", single: false), missing]);
        pages.Bodies[Pattern.PathAndQuery] = Dates(52, Run());
        var store = new FakeFeed();
        var now = new DateTimeOffset(2032, 3, 10, 14, 0, 0, TimeSpan.Zero);
        await new RefreshHandler(store, pages, [reader], LocalData.Load(), new Clock(now)).Handle(new(Source), default);

        var search = pages.Visits[0];
        Assert.Equal(Source.Url, search.Url);
        using var form = JsonDocument.Parse(search.Post!.Body);
        var filter = form.RootElement.GetProperty("activity_search_pattern");
        Assert.Equal("2032-03-10", filter.GetProperty("date_after").GetString());
        Assert.Equal("2032-03-23", filter.GetProperty("date_before").GetString());
        Assert.Equal("7", filter.GetProperty("activity_type_ids")[0].GetString());
        Assert.Equal("5", filter.GetProperty("activity_department_ids")[0].GetString());
        Assert.Equal("""{"order_by":"","page_number":1,"total_records_per_page":20}""", search.Post.PageInfo);
        Assert.Equal([Pattern.AbsoluteUri, Pattern.AbsoluteUri.Replace("/52?", "/53?")],
            pages.Visits.Skip(1).Select(visit => visit.Url.AbsoluteUri));
        Assert.All(pages.Visits.Skip(1), visit => Assert.Null(visit.Post));

        var events = store.Latest!.Listings.OrderBy(x => x.Start).ToArray();
        Assert.Equal(["Baby Storytime", "Family Storytime", "Baby Storytime"], events.Select(x => x.Title));
        // 6:30 pm before and after the clocks change.
        Assert.Equal([23, 16, 22], events.Select(x => x.Start.UtcDateTime.Hour));
        Assert.Equal(new DateTimeOffset(2032, 3, 12, 17, 0, 0, TimeSpan.Zero), events[1].End);
        Assert.All(events, x =>
        {
            Assert.Equal("Lake Library", x.Venue);
            Assert.Equal("Library", x.Category);
            Assert.Equal("All ages", x.Audience);
            Assert.True(x.ChildRequired);
            Assert.Null(x.Price);
            Assert.False(x.UnknownEnd);
        });
        Assert.Equal("https://book.example/town/activity/search/detail/41", events[1].Url);
    }

    [Fact]
    public void CountsOnlyWholeYearsInsideThePublishedAgeRange()
    {
        var baby = Assert.Single(Read(row => { row["age_max_year"] = 1; row["age_max_month"] = 6; row["ages"] = "Less than 1&#189;"; }));
        Assert.Equal((0, 0, "Less than 1½"), (baby.MinAge, baby.MaxAge, baby.Audience));
        var tween = Assert.Single(Read(row => { row["name"] = "Tween STEAM"; row["age_min_year"] = 9; row["age_max_year"] = 13; row["ages"] = "At least 9 but less than 13"; }));
        Assert.Equal((9, 12, true), (tween.MinAge, tween.MaxAge, tween.ChildRequired));
        var chess = Assert.Single(Read(row => { row["name"] = "Chess Club"; row["age_min_year"] = 6; row["ages"] = "6 and up"; }));
        Assert.Equal((6, 120, "Ages 6+", false), (chess.MinAge, chess.MaxAge, chess.Audience, chess.ChildRequired));
        var toddler = Assert.Single(Read(row => { row["age_min_month"] = 6; row["age_max_year"] = 3; }));
        Assert.Equal((1, 2), (toddler.MinAge, toddler.MaxAge));
        Assert.Empty(Read(row => { row["age_min_year"] = 55; row["ages"] = "55 and up"; }));
        Assert.Empty(Read(row => { row["age_min_month"] = 3; row["age_max_month"] = 9; }));
        Assert.Empty(Read(row => row["age_max_week"] = 2));
        Assert.Empty(Read(row => row.Remove("age_min_year")));
    }

    [Fact]
    public void ExcludesFullUnmappedOrInconsistentSessions()
    {
        Assert.Single(Read(_ => { }));
        Assert.Single(Read(row => row["total_open"] = -1));
        Assert.Empty(Read(row => row["urgent_message"]!["status_description"] = "Full"));
        Assert.Empty(Read(row => row["total_open"] = 0));
        Assert.Empty(Read(row => row["location"]!["label"] = "Other Library"));
        Assert.Empty(Read(row => row["name"] = "Storytime - Cancelled"));
        Assert.Empty(Read(row => row["days_of_week"] = "Thu"));
        Assert.Empty(Read(row => row["time_range"] = "11:00 AM"));
        Assert.Empty(Read(row => row["time_range"] = "Noon - 11:00 AM"));
        Assert.Empty(Read(row => row["date_range_start"] = "March 12, 2032"));
        Assert.Empty(Read(row => row["item_type"] = 2));
        Assert.Empty(Read(row => row["parent_activity"] = true));
        Assert.Empty(Read(row => row["only_one_day"] = false));
        Assert.Throws<InvalidDataException>(() => reader.Parse(Source, "{}").ToArray());
    }

    [Fact]
    public void WeeklyDatesFollowBreaksAndExceptionsAndFailClosed()
    {
        Assert.Equal([10, 17], Weekly(null, Run()).Select(x => x.Start.ToOffset(TimeSpan.FromHours(-4)).Day));
        // A break is published as two runs.
        Assert.Equal([17], Weekly(null, Run(end: "2032-03-03"), Run(begin: "2032-03-17")).Select(x => x.Start.UtcDateTime.Day));
        var skipped = Run();
        skipped["exception_dates"] = new JsonArray("2032-03-17");
        Assert.Equal([10], Weekly(null, skipped).Select(x => x.Start.UtcDateTime.Day));
        Assert.Equal(4, Weekly(null, Run(days: "Wed, Sat")).Length);

        var unknown = Run();
        unknown["exception_dates"] = new JsonArray(new JsonObject { ["date"] = "2032-03-17" });
        Assert.Empty(Weekly(null, unknown));
        var monthly = Run();
        monthly["weeks_of_month"] = "1,3";
        Assert.Empty(Weekly(null, monthly));
        Assert.Empty(Weekly(null, Run(days: "Weekdays")));
        Assert.Empty(Weekly(null, Run(from: "6:30 PM")));
        Assert.Empty(Weekly(null, Run(), Run()));
        Assert.Empty(Weekly(null));
        Assert.Empty(Weekly(row => row["urgent_message"]!["status_description"] = "Full", Run()));
        Assert.Empty(reader.Repeats(Source, List([Entry(52, single: false)]), Pattern, Dates(51, Run()), First));
        Assert.Empty(reader.Repeats(Source, List([Entry(52)]), Pattern, Dates(52, Run()), First));
        Assert.Empty(reader.Patterns(Source, List([Entry()]), First));
        var ended = Entry(52, single: false);
        ended["date_range_end"] = "2032-03-09";
        Assert.Empty(reader.Patterns(Source, List([ended]), First));
        Assert.Equal(new DateOnly(2032, 3, 10), Assert.Single(reader.Patterns(Source, List([Entry(52, single: false)]), First)).Next);
    }

    [Fact]
    public async Task ChecksOnlyTheTwentySoonestWeeklyProgrammesInOnePass()
    {
        var pages = new Posts();
        var rows = Enumerable.Range(60, 20).Select(id => Entry(id, single: false)).ToArray();
        var later = Enumerable.Range(80, 5).Select(id =>
        {
            var row = Entry(id, single: false);
            row["days_of_week"] = id == 84 ? "Thu" : "Sat";
            return row;
        }).ToArray();
        pages.Bodies["/town/rest/activities/list?locale=en-US"] = List(later.Take(4).Concat(rows.Take(16)).ToArray(), 1, 25);
        pages.Bodies["/town/rest/activities/list?locale=en-US&page=2"] = List(rows.Skip(16).Append(later[4]).ToArray(), 2, 25);
        var now = new DateTimeOffset(2032, 3, 10, 14, 0, 0, TimeSpan.Zero);
        await new RefreshHandler(new FakeFeed(), pages, [reader], LocalData.Load(), new Clock(now)).Handle(new(Source), default);
        var checkedIds = pages.Visits.Skip(2).Select(visit => int.Parse(visit.Url.Segments[^1])).ToArray();
        // Twenty Wednesday programmes come first, so Thursday and Saturday wait.
        Assert.Equal(Enumerable.Range(60, 20), checkedIds.Order());
        Assert.Equal(22, pages.Visits.Count);
    }

    [Fact]
    public void PagesOnlyAlongCompleteSequentialResults()
    {
        var rows = Enumerable.Range(0, 20).Select(i => Entry(i + 1)).ToArray();
        Assert.Equal("2", reader.NextCursor(List(rows, 1, 21)));
        Assert.Null(reader.NextCursor(List([Entry()], 2, 21), 2));
        Assert.Null(reader.NextCursor(List([])));
        Assert.Throws<InvalidDataException>(() => reader.NextCursor(List([Entry()], 1, 2)));
        Assert.Throws<InvalidDataException>(() => reader.NextCursor(List([Entry()], 2, 21), 1));
        Assert.Throws<InvalidDataException>(() => reader.NextCursor(List(rows, 1, 241)));
        Assert.Throws<InvalidDataException>(() => reader.Page(Source, First, "2&locale=fr"));
        Assert.Equal("?locale=en-US&page=2", reader.Page(Source, First, "2").Query);
        Assert.Contains("\"page_number\":2,", reader.Form(Source, First, "2")!.PageInfo);
    }

    [Fact]
    public void RegistryKeepsTheCatalogueLocalAndItsScopeNarrow()
    {
        static Registry Load(Source source)
        {
            using var data = new MemoryStream(JsonSerializer.SerializeToUtf8Bytes(new Registry([source])));
            return Registry.Read(data);
        }
        Assert.Single(Load(Source).Sources);
        Assert.Throws<InvalidDataException>(() => Load(Source with { Activities = null }));
        Assert.Throws<InvalidDataException>(() => Load(Source with { Activities = new([], ["5"]) }));
        Assert.Throws<InvalidDataException>(() => Load(Source with { Activities = new(["7"], ["all"]) }));
        Assert.Throws<InvalidDataException>(() => Load(Source with { Url = new("https://book.example/town/rest/activities/list") }));
        Assert.Throws<InvalidDataException>(() => Load(Source with { Url = new("https://book.example/town/rest/enroll?locale=en-US") }));
        Assert.Throws<InvalidDataException>(() => Load(Source with { Venues = [] }));
        Assert.Throws<InvalidDataException>(() => Load(CalendarIndexTests.Calendar with { Activities = Source.Activities }));
        Assert.DoesNotContain(Registry.Load().Sources, source => source.Format == "local-activenet");
        var city = Assert.Single(Registry.Load(includeLocal: true).Sources, source => source.Format == "local-activenet");
        Assert.Equal(16, city.Venues.Count);
    }

    private sealed class Catalogue(HttpStatusCode robots) : HttpMessageHandler
    {
        public List<HttpRequestMessage> Calls { get; } = [];
        public List<string?> Sent { get; } = [];
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken token)
        {
            Calls.Add(request);
            Sent.Add(request.Content == null ? null : await request.Content.ReadAsStringAsync(token));
            if (request.RequestUri!.AbsolutePath != "/robots.txt") return new() { Content = new StringContent("{}") };
            var policy = new HttpResponseMessage(robots);
            if (robots != HttpStatusCode.OK) policy.Headers.Location = new("http://www.vendor.example/");
            return policy;
        }
    }

    [Fact]
    public async Task PostsOnlyTheReviewedSearchAndTreatsOneHostsRedirectedPolicyAsAbsent()
    {
        var live = Registry.Load(includeLocal: true).Sources.Single(source => source.Format == "local-activenet");
        var search = live with { Post = new("{\"q\":1}", "{\"page_number\":1}") };
        using var stub = new Catalogue(HttpStatusCode.MovedPermanently);
        using var client = new HttpClient(stub);
        var fetch = new PoliteFetcher(client, (_, _) => Task.CompletedTask);
        Assert.Equal("{}", (await fetch.Read(search, null, default))!.Body);
        Assert.Equal("{}", (await fetch.Read(live with { Url = new(live.Url, "../activity/detail/meetingandregistrationdates/1?locale=en-US") }, null, default))!.Body);
        Assert.Null(await fetch.Read(search with { Url = new(live.Url, "../enroll?locale=en-US") }, null, default));
        Assert.Null(await fetch.Read(search with { Format = "local-kakiout" }, null, default));
        // The policy request, one search and one date page. Nothing follows the redirect.
        Assert.Equal(["/robots.txt", live.Url.AbsolutePath, "/activemississauga/rest/activity/detail/meetingandregistrationdates/1"],
            stub.Calls.Select(call => call.RequestUri!.AbsolutePath));
        Assert.All(stub.Calls, call => Assert.Equal(live.Url.Host, call.RequestUri!.Host));
        Assert.Equal([HttpMethod.Get, HttpMethod.Post, HttpMethod.Get], stub.Calls.Select(call => call.Method));
        Assert.Equal("{\"q\":1}", stub.Sent[1]);
        Assert.Equal("{\"page_number\":1}", Assert.Single(stub.Calls[1].Headers.GetValues("page_info")));
        Assert.Equal("application/json", stub.Calls[1].Headers.Accept.Single().MediaType);

        using var other = new Catalogue(HttpStatusCode.MovedPermanently);
        using var second = new HttpClient(other);
        var elsewhere = new PoliteFetcher(second, (_, _) => Task.CompletedTask);
        Assert.Null(await elsewhere.Read(Source with { Post = search.Post }, null, default));
        Assert.Single(other.Calls);
    }
}
