// Acceptance Test
// Traces to: L2-056, L2-057
// Description: Verify the centre calendar reader keeps only explicit, corroborated facts and rejects ambiguous, conflicting or restricted evidence.
using System.Text.Json;
using Oggio.Application.Discovery;
using Oggio.Domain;
using Oggio.Infrastructure;
using Oggio.Infrastructure.Discovery;

namespace Oggio.Tests;

public class CentreCalendarTests
{
    private static readonly ProgrammePolicy Policy = new("Play", "Families with a caregiver", 0, 5,
        new("https://centre.example/families/"), Free: true);
    private static readonly Source Centre = CalendarIndexTests.Calendar with
    {
        Format = "local-centre", Url = new("https://centre.example/riverside/"), DetailPath = null,
        Venues = new() { ["River Centre"] = new(43, -79) { Street = "9 River Street" } },
        Programmes = [Policy]
    };
    private const string Page = """
        <html><head><link rel="canonical" href="https://centre.example/riverside/"></head><body><h1>River Centre</h1>
        <div class="mec-month-container" id="mec_timetable_month_mec42_203204">
        <div class="mec-timetable-events-list" id="mec_weekly_view_date_eventsmec42_20320407">
        <article class="mec-timetable-event mec-timetable-day-mec42-20320407">
        <span class="mec-timetable-event-time">9:15 am - 10:00 am</span>
        <span class="mec-timetable-event-title"><a href="https://centre.example/events/makers/">River&nbsp;makers</a></span>
        <span class="mec-timetable-event-location">River Centre</span></article></div></div>
        <script type="application/ld+json">
        {"@context":"http://schema.org","@type":"Event","eventStatus":"https://schema.org/EventScheduled",
        "eventAttendanceMode":"https://schema.org/OfflineEventAttendanceMode",
        "startDate":"2032-04-07T09:15:00-04:00","endDate":"2032-04-07T10:00:00-04:00",
        "url":"https://centre.example/events/makers/","name":"River makers",
        "description":"Children and families play together with puppets and crafts.",
        "location":{"@type":"Place","name":"River Centre","address":"9 River Street"},
        "offers":{"price":"0","priceCurrency":"CAD","url":"https://centre.example/events/makers/",
        "availability":"https://schema.org/InStock"}}</script></body></html>
        """;
    private readonly CentreCalendar reader = new(LocalData.Load());

    [Fact]
    public void JointCalendarAndTimetableEvidenceCanEstablishASingleVisitInAnotherSeason()
    {
        var item = Assert.Single(reader.Parse(Centre, Page));
        Assert.Equal("River makers", item.Title);
        Assert.Equal("River Centre", item.Venue);
        Assert.Equal(new DateTimeOffset(2032, 4, 7, 13, 15, 0, TimeSpan.Zero), item.Start);
        Assert.Equal(TimeSpan.FromMinutes(45), item.End - item.Start);
        Assert.True(item.ChildRequired);
        Assert.Equal(5, item.MaxAge);
        Assert.Equal(0, item.Price);
        Assert.Contains("Crafts", item.Tags);
        Assert.Contains("Play", item.Tags);
        Assert.Contains("Theatre", item.Tags);
        Assert.DoesNotContain("play together", JsonSerializer.Serialize(item));
        Assert.Single(reader.Parse(Centre, Page.Replace("CAD", "USD")));
    }

    [Theory]
    [InlineData("9:15 am", "9:45 am")]
    [InlineData("10:00 am", "11:00 am")]
    [InlineData("20320407", "20320408")]
    [InlineData("T09:15:00-04:00", "T09:15:00-05:00")]
    [InlineData("River&nbsp;makers", "Other makers")]
    [InlineData("9 River Street", "7 River Street")]
    [InlineData("</article>", "<b>Sold out</b></article>")]
    [InlineData("play together", "play online only")]
    [InlineData("play together", "play for ages 3–5")]
    [InlineData("play together", "play for ages four and up")]
    [InlineData("Children and families", "Virtual: Children and families")]
    [InlineData("play together", "play for 18 months and up")]
    [InlineData("play together", "play with a $2 materials fee")]
    [InlineData("play together", "play. Open only for dads")]
    [InlineData("EventScheduled", "EventCancelled")]
    [InlineData("OfflineEvent", "OnlineEvent")]
    [InlineData("InStock", "SoldOut")]
    [InlineData("price\":\"0", "price\":\"5")]
    [InlineData("/events/makers/", "/account/")]
    [InlineData("/events/makers/", "/events/makers/?booking=2")]
    [InlineData("centre.example/events", "tickets.example/events")]
    [InlineData("<a href", "<a rel=nofollow href")]
    [InlineData("<article class", "<article hidden class")]
    public void RequiresTheSamePublicUnrestrictedSessionInBothSources(string previous, string changed)
    {
        var text = Page.Replace(previous, changed);
        Assert.NotEqual(Page, text);
        Assert.Empty(reader.Parse(Centre, text));
    }

    [Fact]
    public void ExcludesAmbiguousStructuredDataAndRegularProgrammesOnTheMainDropInFeed()
    {
        var script = Page[Page.IndexOf("<script", StringComparison.Ordinal)..Page.IndexOf("</body>", StringComparison.Ordinal)];
        Assert.Empty(reader.Parse(Centre, Page.Replace("</body>", script + "</body>")));
        Assert.Empty(reader.Parse(Centre, Page.Replace("</body>", script.Replace("04-07T", "04-14T") + "</body>")));
        Assert.Throws<InvalidDataException>(() => reader.Parse(Centre, Page.Replace("River Centre</h1>", "West</h1>")).ToArray());
    }

    private static string Babies => Page.Replace("River&nbsp;makers", "Baby makers (River)")
        .Replace("River makers", "Baby makers (River)")
        .Replace("Children and families play together", "Baby makers (Birth to 18 months) Caregivers and babies of similar ages play");

    private static string NextWeek(string html, string next)
    {
        var first = next.IndexOf("<div class=\"mec-timetable", StringComparison.Ordinal);
        var day = next[first..next.IndexOf("</div></div>", StringComparison.Ordinal)] + "</div>";
        var script = next[next.IndexOf("<script", StringComparison.Ordinal)..next.IndexOf("</body>", StringComparison.Ordinal)];
        return html.Replace("</div></div>", "</div>" + day.Replace("20320407", "20320414") + "</div>")
            .Replace("</body>", script.Replace("04-07T", "04-14T") + "</body>");
    }

    [Fact]
    public void EachMonthLimitedAppointmentNeedsItsOwnVisibleAndStructuredDate()
    {
        var results = reader.Parse(Centre, NextWeek(Babies, Babies)).OrderBy(e => e.Start).ToArray();
        Assert.Equal([7, 14], results.Select(e => e.Start.Day));
        Assert.All(results, e =>
        {
            Assert.True(e.FitsAges([0]));
            Assert.False(e.FitsAges([1]));
            Assert.False(e.FitsAges([0, 1]));
            Assert.Equal(18, e.BirthToMonths);
            Assert.Contains("Birth to 18 months", e.Audience);
            Assert.Contains("check age in months", e.Audience);
        });
        foreach (var limit in new[] { 12, 15, 23 })
            Assert.Equal(limit, Assert.Single(reader.Parse(Centre, Babies.Replace("18 months", $"{limit} months"))).BirthToMonths);
        Assert.Empty(reader.Parse(Centre, NextWeek(Page, Page)));
        Assert.Empty(reader.Parse(Centre, NextWeek(Babies, Babies).Replace("20320414", "20320407")));
        Assert.Empty(reader.Parse(Centre, NextWeek(Babies, Babies).Replace("04-14T", "04-07T")));
    }

    [Theory]
    [InlineData("18 months", "9 months")]
    [InlineData("18 months", "24 months")]
    [InlineData("18 months", "18 years")]
    [InlineData("Birth to", "6 to")]
    [InlineData("Baby makers (Birth", "Older group (Birth")]
    [InlineData("similar ages", "ages 1-2")]
    [InlineData("similar ages", "at least six months")]
    [InlineData("puppets", "members only")]
    [InlineData("puppets", "registration required")]
    [InlineData("puppets", "pre-register before attending")]
    [InlineData("puppets", "for non-walking babies")]
    [InlineData("puppets", "no siblings")]
    [InlineData("9:15 am", "9:30 am")]
    [InlineData("InStock", "SoldOut")]
    public void NeverBorrowsAnAgeBandOrAnotherDatesAdmission(string before, string after)
    {
        var next = Babies.Replace(before, after);
        Assert.NotEqual(Babies, next);
        Assert.Empty(reader.Parse(Centre, next));
        Assert.Equal(7, Assert.Single(reader.Parse(Centre, NextWeek(Babies, next))).Start.Day);
    }

    [Fact]
    public void RepeatingWholeAgeGroupsRequireTheReviewedBandOnThatActivityAndDate()
    {
        var art = Page.Replace("Children and families play together",
            "River makers (Birth to 5 years) Caregivers and children play");
        var rows = reader.Parse(Centre, NextWeek(art, art)).OrderBy(e => e.Start).ToArray();
        Assert.Equal([7, 14], rows.Select(e => e.Start.Day));
        Assert.All(rows, row => Assert.Equal((0, 5, true), (row.MinAge, row.MaxAge, row.ChildRequired)));
        foreach (var claim in new[] { "Birth to 4 years", "Birth to 7 years", "Birth to 5 months",
            "Birth to 5 years) for walkers only (", "Birth to 5 years) registration required (",
            "Birth to 5 years) for children age four and up (" })
        {
            var change = art.Replace("Birth to 5 years", claim);
            Assert.Equal(7, Assert.Single(reader.Parse(Centre, NextWeek(art, change))).Start.Day);
        }
        var wrongTitle = art.Replace("River makers (Birth to", "Other class (Birth to");
        Assert.Empty(reader.Parse(Centre, wrongTitle));
    }

    [Fact]
    public async Task AReviewedOperatorAndBranchCanCorroborateOneDirectoryEntryWithoutTransferringVerification()
    {
        var centre = Centre with { Programmes = [Policy with { Qualifier = "Local Club" }] };
        var board = Centre with { Format = "local-drop-in", Url = new("https://directory.example/river/"), Programmes = null };
        var primary = Assert.Single(reader.Parse(centre, Babies));
        var reported = primary with { Title = "Baby makers (Local Club)", Category = "Early years play",
            Provider = board.Url.Host, Audience = "Birth to 18 months", Url = board.Url.AbsoluteUri + "#d-2032-04-07" };
        var now = primary.Start.AddHours(-6);
        async Task<Listing[]> Merge(Listing item, params Listing[] main)
        {
            using var index = new PublicCalendarIndex(new Clock(now), new([centre, board]));
            FeedSnapshot[] feeds = [new(centre.Url.AbsoluteUri, now, null, null, main),
                new(board.Url.AbsoluteUri, now, null, null, [item])];
            return await index.Read(_ => Task.FromResult(feeds.ToDictionary(f => f.Source, f => (DateTimeOffset?)f.CheckedAt)),
                (_, _) => Task.FromResult(feeds), default);
        }
        var joined = Assert.Single(await Merge(reported, primary with { VerifiedAt = now }));
        Assert.Equal(reported.Title, joined.Title);
        Assert.Equal(reported.Url, joined.Url);
        Assert.Null(joined.VerifiedAt);
        Assert.Equal(2, joined.Sources);
        Assert.Equal(primary.Url, joined.OrganizerUrl);
        Assert.Equal(primary.Title, joined.Corroboration?.PublisherTitle);
        Assert.Equal(2, (await Merge(reported with { Title = "Baby makers (Other Club)" }, primary)).Length);
        Assert.Equal(2, (await Merge(reported with { End = reported.End.AddMinutes(15) }, primary)).Length);
        Assert.Equal(2, (await Merge(reported with { MaxAge = 2 }, primary)).Length);
        Assert.Equal(2, (await Merge(reported with { Price = null }, primary)).Length);
        Assert.Equal(2, (await Merge(reported with { Latitude = 43.1 }, primary)).Length);
        Assert.Equal(3, (await Merge(reported, primary, primary with { Title = "Baby makers" })).Length);
        Assert.Null(Assert.Single(await Merge(reported)).OrganizerUrl);
    }

    [Fact]
    public async Task AUniqueClockConflictKeepsTheCentreTimeAndNeitherConfirmation()
    {
        var centre = Centre with { Programmes = [Policy with { Qualifier = "Arts" }] };
        var board = Centre with { Format = "local-drop-in", Url = new("https://directory.example/river/"), Programmes = null };
        var start = new DateTimeOffset(2032, 4, 7, 20, 30, 0, TimeSpan.FromHours(-4));
        var now = start.AddDays(-1);
        var actual = Assert.Single(reader.Parse(centre, Page)) with
        {
            Start = start, End = start.AddMinutes(50), VerifiedAt = now
        };
        var other = actual with
        {
            Title = "River makers (Arts)", Provider = board.Url.Host, Category = "Early years play",
            Url = board.Url.AbsoluteUri + "#d-2032-04-07",
            Start = start.AddHours(-4).ToUniversalTime(), End = actual.End.AddHours(-4).ToUniversalTime()
        };
        async Task<Listing[]> Merge(Listing[] main, Listing[] copies)
        {
            using var index = new PublicCalendarIndex(new Clock(now), new([centre, board]));
            FeedSnapshot[] feeds = [new(centre.Url.AbsoluteUri, now, null, null, main),
                new(board.Url.AbsoluteUri, now, null, null, copies)];
            return await index.Read(_ => Task.FromResult(feeds.ToDictionary(f => f.Source, f => (DateTimeOffset?)f.CheckedAt)),
                (_, _) => Task.FromResult(feeds), default);
        }
        var warning = Assert.Single(await Merge([actual], [other]));
        Assert.Equal(actual.Start, warning.Start);
        Assert.Equal(actual.Url, warning.Url);
        Assert.Equal(new ScheduleConflict(other.Url, other.Start), warning.StartConflict);
        Assert.Equal(1, warning.Sources);
        Assert.Null(warning.VerifiedAt);
        Assert.Null(warning.Corroboration);
        var prior = other with { Start = other.Start.AddHours(-1), End = other.End.AddHours(-1) };
        var ambiguous = await Merge([actual], [prior, other]);
        Assert.Equal(3, ambiguous.Length);
        Assert.DoesNotContain(ambiguous, x => x.StartConflict != null);
        var changedDay = other with { Start = start.AddHours(4), End = actual.End.AddHours(4) };
        Assert.Equal(2, (await Merge([actual], [changedDay])).Length);
        Assert.Equal(2, (await Merge([actual], [other with { MaxAge = 4 }])).Length);
        var same = other with { Start = start.ToUniversalTime(), End = actual.End.ToUniversalTime() };
        Assert.Equal(2, Assert.Single(await Merge([actual], [same])).Sources);
    }

    [Fact]
    public void BothPublishedIdentitiesMustAgree()
    {
        var second = "<link rel=canonical href='https://centre.example/riverside/'></head>";
        Assert.Single(reader.Parse(Centre, Page.Replace("</head>", second)));
        Assert.Throws<InvalidDataException>(() => reader.Parse(Centre,
            Page.Replace("</head>", second.Replace("riverside", "lakeside"))).ToArray());
    }

    [Fact]
    public void AReviewedAgeBandAndIndependentAdmissionEvidenceAreRequired()
    {
        static Registry Load(Source source) =>
            Registry.Read(new MemoryStream(JsonSerializer.SerializeToUtf8Bytes(new Registry([source]))));
        Assert.Single(Load(Centre).Sources);
        Assert.Throws<InvalidDataException>(() => Load(Centre with { Programmes = null }));
        Assert.Throws<InvalidDataException>(() => Load(Centre with { Programmes = [Policy with { Free = false }] }));
        Assert.Throws<InvalidDataException>(() => Load(Centre with { Programmes = [Policy with { MaxAge = 120 }] }));
        Assert.Throws<InvalidDataException>(() => Load(Centre with { Programmes = [Policy with { Evidence = Centre.Url }] }));
        Assert.Throws<InvalidDataException>(() => Load(Centre with { Programmes = [Policy with { Activity = "One class" }] }));
        Assert.Throws<InvalidDataException>(() => Load(Centre with { Programmes = [Policy with { Qualifier = "20/20" }] }));
    }
}
