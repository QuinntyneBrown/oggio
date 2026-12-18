// Acceptance Test
// Traces to: L2-054, L2-056, L2-390
// Description: Verify the registry rejects duplicate or invalid sources and library subscriptions keep only complete, eligible programs.
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Oggio.Application.Discovery;
using Oggio.Domain;
using Oggio.Infrastructure.Discovery;

namespace Oggio.Tests;

public class PublicEventsTests
{
    private static readonly Source Library = new("Toronto", "toronto-library",
        new Uri("https://events.example/data"), "America/Toronto", true, "https://events.example/licence",
        new() { ["Centre"] = new(43.65, -79.38, "Centre Library") });

    private const string Program = """
        {"EventID":"66660fca51da852800c49e66","Title":"Build a kite","StartTime":"2026-07-11T14:00:00",
         "EndTime":"2026-07-11T15:30:00","StartDateLocal":"2026-07-11","LocationName":"Centre",
         "Audiences":"School Age Children (6-12)","EventTypes":"Crafts & Hobbies","IsFull":"False",
         "RegistrationClosed":"false","Status":"ACTIVE","RegistrationIsFull":"None"}
        """;
    private const string Performance = """
        {"@type":"Event","name":"Acoustic night","license":"https://creativecommons.org/publicdomain/zero/1.0/",
         "sel:licenseStatus":"cc0","url":"https://club.example/shows/1","startDate":"2026-07-11T19:00:00-04:00",
         "endDate":"2026-07-11T21:00:00-04:00","location":{"name":"Music &amp; Arts",
         "geo":{"latitude":43.64,"longitude":-79.38}}}
        """;
    private const string Market = """
        {"title":"Local makers","starts_at":"2026-07-11T18:00:00Z","all_day":false,"recurrence_kind":"single",
         "venue_name":"Park","latitude":45.45,"longitude":-75.7,"genre":"market","genre_label":"Market",
         "age_group":"all_ages","url":"https://market.example/listing","is_paid":false}
        """;

    private static string Replace(string data, string field, string? text)
    {
        var row = JsonNode.Parse(data)!.AsObject();
        row[field] = text;
        return row.ToJsonString();
    }

    private static Listing[] Programs(string row) => new LibraryAdapter().Parse(Library,
        $$$"""{"success":true,"result":{"total":1,"records":[{{{row}}}]}}""").ToArray();

    [Fact]
    public void ABranchEventPageProvidesDirectionsWithoutVerifyingOrReplacingAnEvent()
    {
        var point = Library.Venues["Centre"] with { BranchCode = "WST" };
        var source = Library with { Venues = new() { ["Centre"] = point } };
        var input = $$$"""{"success":true,"result":{"total":1,"records":[{{{Program}}}]}}""";
        var item = Assert.Single(new LibraryAdapter().Parse(source, input));
        var original = Assert.Single(Programs(Program));
        Assert.Equal("https://tpl.bibliocommons.com/v2/events?locations=WST", item.VenueCalendarUrl);
        Assert.Null(original.VenueCalendarUrl);
        Assert.Equal(JsonSerializer.Serialize(original), JsonSerializer.Serialize(item with { VenueCalendarUrl = null }));
        Assert.Null(item.VerifiedAt);
        Assert.Null(item.Corroboration);
        Assert.Equal(1, item.Sources);
    }

    [Fact]
    public void KeepsPublisherRecordClockSeparateFromEventTimeAndDownloadTime()
    {
        var record = Replace(Program, "LastUpdatedOn", "2026-01-04T12:15:45");
        var item = Assert.Single(Programs(record));
        Assert.Equal(new DateTimeOffset(2026, 1, 4, 17, 15, 45, TimeSpan.Zero), item.PublisherUpdatedAt);
        Assert.Equal(new DateTimeOffset(2026, 7, 11, 18, 0, 0, TimeSpan.Zero), item.Start);
        Assert.Null(item.VerifiedAt);
        Assert.Empty(Programs(Replace(Program, "LastUpdatedOn", "yesterday")));
        Assert.Empty(Programs(Replace(Program, "LastUpdatedOn", "2026-11-01T01:30:00")));
        var dated = Library with { Url = new(Library.Url, "?fields=Title,LastUpdatedOn") };
        Assert.Empty(new LibraryAdapter().Parse(dated,
            $$$"""{"success":true,"result":{"total":1,"records":[{{{Program}}}]}}"""));
    }

    [Fact]
    public void RegistryRetainsEmptyMapsAndRejectsDuplicateOrInvalidEntries()
    {
        static Registry Read(params Source[] sources)
        {
            using var stream = new MemoryStream(Encoding.UTF8.GetBytes(JsonSerializer.Serialize(new { Sources = sources })));
            return Registry.Read(stream);
        }
        var publicFeed = Library with { Format = "613cal", Venues = [], Url = new("https://public.example") };
        Assert.Equal(2, Read(Library, publicFeed).Sources.Length);
        Assert.Throws<InvalidDataException>(() => Read(Library, Library));
        Assert.Throws<InvalidDataException>(() => Read(Library, publicFeed with { Approved = true, Url = new("https://localhost") }));
        Assert.Throws<InvalidDataException>(() => Read(publicFeed with { Format = "unknown" }));
        Assert.Throws<InvalidDataException>(() => Read(publicFeed with { HolidayProvince = "ON" }));
        Assert.Throws<InvalidDataException>(() => Read(Library with { HolidayProvince = "UNKNOWN" }));
        Assert.Throws<InvalidDataException>(() => Read(publicFeed with { Terms = "" }));
        var point = Library.Venues["Centre"] with { BranchCode = "XY" };
        var map = Library with { Venues = new() { ["Centre"] = point } };
        Assert.Equal("XY", Read(map).Sources.Single().Venues["Centre"].BranchCode);
        Assert.Throws<InvalidDataException>(() => Read(publicFeed with { Venues = map.Venues }));
        Assert.Throws<InvalidDataException>(() => Read(Library with { Venues = new() { ["A"] = point, ["B"] = point } }));
        foreach (var code in new[] { "", "X", "wx", "W1", "XY&z=1", "AÉ", "ABCDEFGHI" })
            Assert.Throws<InvalidDataException>(() => Read(Library with
                { Venues = new() { ["Centre"] = point with { BranchCode = code } } }));
        Assert.Throws<InvalidDataException>(() => Read(Library with { Venues = new() { ["x"] = new(999, 2) } }));
        using var missing = new MemoryStream("""{"Sources":[{"Region":"Toronto"}]}"""u8.ToArray());
        Assert.Throws<JsonException>(() => Registry.Read(missing));
    }

    [Fact]
    public void MatchesActualLibraryAudienceAndUsesTheBranchClock()
    {
        var item = Assert.Single(Programs(Program));
        Assert.Equal(new DateTimeOffset(2026, 7, 11, 18, 0, 0, TimeSpan.Zero), item.Start);
        Assert.Equal("Centre Library", item.Venue);
        Assert.Equal("https://tpl.bibliocommons.com/events/66660fca51da852800c49e66", item.Url);
        Assert.Equal("Crafts & Hobbies", item.Category);
        Assert.Null(item.Price);
        Assert.True(item.FitsAges([6, 12]));
        Assert.False(item.FitsAges([4, 8]));
        Assert.False(item.FitsAges([]));
        var mixed = Assert.Single(Programs(Replace(Program, "Audiences", "Adults (18+), Preschool Children (0-5)")));
        Assert.True(mixed.FitsAges([]));
        Assert.True(mixed.FitsAges([3]));
        Assert.False(mixed.FitsAges([10]));
        var adults = Assert.Single(Programs(Replace(Program, "Audiences", "Adults (18+), Older Adults")));
        Assert.True(adults.FitsAges([]));
        Assert.False(adults.FitsAges([12]));
    }

    [Theory]
    [InlineData("Family Time", true)]
    [InlineData("Baby Time", true)]
    [InlineData("Toddler Time", true)]
    [InlineData("Preschool Time", true)]
    [InlineData("EarlyON Together Time", true)]
    [InlineData("EarlyON Music and Movement", true)]
    [InlineData("EarlyON Together Time fundraiser", false)]
    [InlineData("Baby Time + craft materials", false)]
    [InlineData("LEGO Free Play", false)]
    public void OnlyNamedLibraryProgramsHaveConfirmedFreeAdmission(string title, bool free)
    {
        var listing = Assert.Single(Programs(Replace(Replace(Program, "Title", title), "Audiences", "Preschool Children (0-5)")));
        Assert.Equal(free ? 0m : (decimal?)null, listing.Price);
    }

    [Fact]
    public void AfterSchoolClubRequiresSchoolAgeEvenIfTheFeedConflicts()
    {
        var club = Replace(Program, "Title", "After School Club");
        Assert.Empty(Programs(Replace(club, "Audiences", "Preschool Children (0-5)")));
        Assert.True(Assert.Single(Programs(club)).FitsAges([7]));
        Assert.Null(Assert.Single(Programs(club)).Price);
    }

    [Theory]
    [InlineData("Baby Time", "Preschool Children (0-5)", 0, 1, "Birth to 18 months")]
    [InlineData("Toddler Time", "Preschool Children (0-5)", 1, 3, "19 months to 3 years")]
    [InlineData("Preschool Time", "Preschool Children (0-5)", 3, 5, "Ages 3–5")]
    [InlineData("3D design for kids (9+)", "School Age Children (6-12)", 9, 12, "Ages 9–12")]
    [InlineData("Robotics (Ages 9-11)", "School Age Children (6-12)", 9, 11, "Ages 9–11")]
    [InlineData("Creative arts (Ages 16 & up)", "Teens (13-17)", 16, 17, "Ages 16–17")]
    [InlineData("Puppet lab, ages 4 to 7", "Preschool Children (0-5), School Age Children (6-12)", 4, 7, "Ages 4–7")]
    [InlineData("Building for ages 9 and up", "School Age Children (6-12)", 9, 12, "Ages 9–12")]
    [InlineData("Aged 8 or older", "School Age Children (6-12)", 8, 12, "Ages 8–12")]
    [InlineData("Ages: 6 through 8", "School Age Children (6-12)", 6, 8, "Ages 6–8")]
    [InlineData("Puzzles ( 9—15 )", "School Age Children (6-12)", 9, 12, "Ages 9–12")]
    public void NarrowsBroadAudienceBandsWhenTheProgramHasSpecificAgeLimits(string title, string band, int min, int max, string label)
    {
        var listing = Assert.Single(Programs(Replace(Replace(Program, "Title", title), "Audiences", band)));
        Assert.Equal((min, max, label), (listing.MinAge, listing.MaxAge, listing.Audience));
        Assert.False(listing.FitsAges([max + 1]));
        Assert.False(listing.FitsAges([]));
    }

    [Fact]
    public void DescribesBroadAudienceGroupsAndCallsOutExperienceRequirements()
    {
        var group = Assert.Single(Programs(Program));
        Assert.Contains("confirm exact ages", group.Audience);
        Assert.DoesNotContain("prerequisites", group.Audience);
        var timed = Assert.Single(Programs(Replace(Program, "Title", "Craft club (2–4 p.m.)")));
        Assert.Equal(group.Audience, timed.Audience);
        var skilled = Assert.Single(Programs(Replace(Program, "Title", "Intermediate art club")));
        Assert.Contains("confirm exact ages", skilled.Audience);
        Assert.Contains("check prerequisites", skilled.Audience);
        Assert.Contains("check prerequisites", Assert.Single(Programs(Replace(Program, "Title", "Advanced games (10+)"))).Audience);
    }

    [Theory]
    [InlineData("Title", "Crafts ages 7-9 or ages 11-12")]
    [InlineData("Title", "Club for children under 7")]
    [InlineData("Title", "Discovery for ages 8 only")]
    [InlineData("Title", "Drama ages 9 to 7")]
    [InlineData("Title", "Families (ages 8+), siblings under 6")]
    [InlineData("Title", "Puzzles for grades 3+")]
    [InlineData("Title", "Games for 9-year-olds")]
    [InlineData("Title", "Ages 6+ months")]
    [InlineData("Title", "Restricted (Ages 14–16)")]
    [InlineData("Title", "Crafts (Ages 7–٩)")]
    [InlineData("Title", "Crafts 55+")]
    [InlineData("IsFull", "True")]
    [InlineData("RegistrationClosed", "true")]
    [InlineData("RegistrationIsFull", "True")]
    [InlineData("Status", "CANCELLED")]
    [InlineData("Status", "ENDED")]
    [InlineData("LocationName", "Centre - Closed")]
    [InlineData("Audiences", "Older Adults")]
    [InlineData("Audiences", "Preschool Children (0-5), Teens (13-17)")]
    [InlineData("Title", "Cancelled: art for kids")]
    [InlineData("EventID", "bad/url")]
    [InlineData("StartDateLocal", "2026-07-10")]
    [InlineData("EndTime", null)]
    [InlineData("StartTime", "14:00")]
    public void IncompleteOrUnavailableProgramsAreExcluded(string field, string? value) =>
        Assert.Empty(Programs(Replace(Program, field, value)));

    [Fact]
    public void RejectsAmbiguousOrNonexistentLocalTimes()
    {
        Assert.Null(Facts.ParseDate("2026-11-01T01:15:00", Library.Zone));
        Assert.Null(Facts.ParseDate("2026-03-08T02:15:00", Library.Zone));
        Assert.NotNull(Facts.ParseDate("2026-11-01T01:15:00-04:00", Library.Zone));
    }

    private static Listing[] Ottawa(string row) => new OttawaAdapter().Parse(Library,
        $$"""{"schema_version":1,"generated_at":"2026-07-11T09:00:00Z","count":1,"events":[{{row}}]}""").ToArray();

    [Fact]
    public void PreservesUnknownFinishesAndOnlyLabelsConfirmedFreeListings()
    {
        var item = Assert.Single(Ottawa(Market));
        Assert.True(item.UnknownEnd);
        Assert.Equal(new DateTimeOffset(2026, 7, 12, 4, 0, 0, TimeSpan.Zero), item.End);
        Assert.Equal(0, item.Price);
        Assert.Equal("613cal", item.Provider);
        Assert.Null(Assert.Single(Ottawa(Replace(Market, "is_paid", null))).Price);
        Assert.False(Assert.Single(Ottawa(Replace(Market, "title", "Concert 19+"))).FitsAges([16]));
        Assert.Empty(Ottawa(Replace(Market, "genre", "nightlife")));
        Assert.Empty(Ottawa(Replace(Market, "recurrence_kind", "series")));
        Assert.Empty(Ottawa(Replace(Market, "ends_at", "bad-time")));
        Assert.Empty(Ottawa(Replace(Market, "latitude", null)));
        Assert.Empty(Ottawa(Replace(Market, "url", "https://user@market.example/")));
        Assert.Empty(Ottawa(Replace(Market, "url", "javascript:alert(1)")));
    }

    [Fact]
    public void SharedFeedKeepsOnlyScheduledCc0PublicFacts()
    {
        static Listing[] Parse(string row) => new SharedEventsAdapter().Parse(Library,
            $$"""{"items":[{{row}}],"next_cursor":""}""").ToArray();
        var show = Assert.Single(Parse(Performance));
        Assert.Equal("Music & Arts", show.Venue);
        Assert.False(show.FitsAges([10]));
        Assert.True(Assert.Single(Parse(Replace(Performance, "name", "All ages concert"))).FitsAges([5]));
        Assert.Empty(Parse(Replace(Performance, "sel:licenseStatus", "unknown")));
        Assert.Empty(Parse(Replace(Performance, "license", "")));
        Assert.Empty(Parse(Replace(Performance, "url", "https://tpl.bibliocommons.com/events/a")));
        Assert.Empty(Parse(Replace(Performance, "eventStatus", "EventPostponed")));
        Assert.Empty(Parse(Replace(Performance, "eventAttendanceMode", "OnlineEventAttendanceMode")));
        Assert.Empty(Parse(Replace(Performance, "eventAttendanceMode", "https://schema.org/MixedEventAttendanceMode")));
        Assert.Empty(Parse(Replace(Performance, "name", "Sold Out: Show")));
        Assert.Empty(Parse(Replace(Performance, "startDate", "2026-07-11")));
    }

    [Fact]
    public void CoordinatesDoNotTurnOnlineEventsOrClosuresIntoOutings()
    {
        static Listing[] Parse(string title, string venue) => new SharedEventsAdapter().Parse(Library,
            $$"""{"items":[{{Replace(Performance.Replace("Music &amp; Arts", venue), "name", title)}}]}""").ToArray();
        foreach (var title in new[] { "Virtual: Ballet", "Closed For The Holidays", "Happy Holidays (CLOSED)",
            "Meet the author (online)", "Webinaire en français", "Online concert" })
            Assert.Empty(Parse(title, "Club"));
        foreach (var location in new[] { "Online", " Virtual ", "Zoom", "TBD", "En ligne", "Online event" })
            Assert.Empty(Parse("Gathering", location));
        foreach (var title in new[] { "Virtual Reality Demo", "Closed captions", "Protect Yourself Online",
            "Digital Life Skills for Seniors: Online Safety" })
            Assert.Single(Parse(title, "Lecture hall or by Zoom"));
    }

    [Fact]
    public async Task PublicationAgeSurvivesNotModifiedAndPreventsStaleVerification()
    {
        var source = Library with { Format = "613cal", Venues = [] };
        var now = new DateTimeOffset(2026, 7, 11, 10, 0, 0, TimeSpan.Zero);
        var date = now.AddHours(-44);
        var clock = new Clock(now);
        var feed = new FakeFeed();
        var handler = new RefreshHandler(feed, feed, [new OttawaAdapter()], new([], []), clock);
        Task Run() => handler.Handle(new(source), default);
        Download Page(string stamp) => new($$"""{"schema_version":1,"generated_at":"{{stamp}}","count":1,"events":[{{Market}}]}""", "tag");
        foreach (var stamp in new[] { "bad", "2026-07-11T10:06:00Z", "2026-07-09T10:00:00Z" })
        {
            feed.Response = Page(stamp);
            await Assert.ThrowsAsync<InvalidDataException>(Run);
            Assert.Null(feed.Latest);
        }
        feed.Response = Page(date.ToString("O"));
        await Run();
        Assert.Equal(date, feed.Latest!.GeneratedAt);
        clock.Advance(TimeSpan.FromHours(2));
        feed.Response = new(null);
        await Run();
        var fresh = feed.Latest!;
        Assert.Equal(date, fresh.GeneratedAt);
        Assert.Equal(clock.GetUtcNow(), Assert.Single(fresh.Listings).VerifiedAt);
        clock.Advance(TimeSpan.FromHours(2));
        await Assert.ThrowsAsync<InvalidDataException>(Run);
        Assert.Same(fresh, feed.Latest);
        // The old file verifies nothing new. The last good read keeps its event listed (L2-390).
        Assert.Single(Verification.Merge([fresh], clock.GetUtcNow()));
    }

    [Fact]
    public async Task VenueChangesRequireFreshBytesBeforeUsingOldValidators()
    {
        var source = Library with { Format = "fake" };
        var clock = new Clock(new DateTimeOffset(2026, 7, 11, 10, 0, 0, TimeSpan.Zero));
        var store = new FakeFeed();
        var fetcher = new Pages("first", "remapped");
        var handler = new RefreshHandler(store, fetcher, [store], new([], []), clock);
        await handler.Handle(new(source), default);
        var before = store.Latest!.Mapping;
        Assert.Equal("Not due", await handler.Handle(new(source), default));
        clock.Advance(TimeSpan.FromMinutes(1));
        await handler.Handle(new(source with { Venues = new() { ["Centre"] = new(43.6, -79.4) } }), default);
        Assert.Equal(2, fetcher.Calls.Count);
        Assert.NotEqual(before, store.Latest!.Mapping);
    }

    private sealed class Pages(params string?[] bodies) : IFetcher
    {
        public List<Uri> Calls { get; } = [];
        public Task<Download?> Read(Source source, FeedSnapshot? previous, CancellationToken token)
        {
            Assert.Null(previous);
            Calls.Add(source.Url);
            return Task.FromResult(bodies[Calls.Count - 1] is { } body ? new Download(body) : null);
        }
    }

    [Theory]
    [InlineData("complete")]
    [InlineData("loop")]
    [InlineData("declined")]
    public async Task AWholeWindowIsRequiredBeforeSaving(string outcome)
    {
        var source = Library with { Format = "shared-events", Url = new("https://shows.example/list?domain=music") };
        var clock = new Clock(new DateTimeOffset(2026, 7, 11, 2, 0, 0, TimeSpan.Zero));
        const string page = """{"items":[],"next_cursor":"x&redirect=https://bad.example"}""";
        var fetch = new Pages(page, outcome switch
        {
            "loop" => page,
            "declined" => null,
            _ => $$"""{"items":[{{Performance}}],"next_cursor":""}"""
        });
        var store = new FakeFeed();
        var original = new FeedSnapshot(source.Url.AbsoluteUri, clock.GetUtcNow().AddDays(-1), "tag", null, []);
        store.Latest = original;
        var handler = new RefreshHandler(store, fetch, [new SharedEventsAdapter()], new([], []), clock);
        if (outcome == "complete")
        {
            await handler.Handle(new(source), default);
            Assert.Equal("Live music", Assert.Single(store.Latest!.Listings).Category);
        }
        else
        {
            await Assert.ThrowsAsync<InvalidDataException>(() => handler.Handle(new(source), default));
            Assert.Same(original, store.Latest);
        }
        Assert.Equal(2, fetch.Calls.Count);
        Assert.All(fetch.Calls, url => Assert.Equal("shows.example", url.Host));
        Assert.Contains("&startDate=2026-07-10&endDate=2026-08-09", fetch.Calls[0].Query);
        Assert.Contains("after=x%26redirect%3D", fetch.Calls[1].Query);
    }
}
