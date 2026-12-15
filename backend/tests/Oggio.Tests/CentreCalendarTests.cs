using System.Text.Json;
using Oggio.Application.Discovery;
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
    }
}
