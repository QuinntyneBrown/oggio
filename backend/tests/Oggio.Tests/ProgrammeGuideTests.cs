// Acceptance Test
// Traces to: L2-056, L2-057
// Description: Verify the programme guide reader keeps only explicit, corroborated facts and rejects ambiguous, conflicting or restricted evidence.
using System.Text.Json;
using Oggio.Application.Discovery;
using Oggio.Domain;
using Oggio.Infrastructure;
using Oggio.Infrastructure.Discovery;

namespace Oggio.Tests;

public class ProgrammeGuideTests
{
    private static readonly ProgrammeGuide Policy = new(new("https://transit.example/updates"),
        "https://transit.example/terms", true, new("https://town.example/events/"), "events");
    private static readonly Uri Article = new("https://transit.example/updates/Community-events-in-May");
    private static readonly Source Source = CalendarIndexTests.Calendar with
    {
        Format = "local-venue", Series = new(["classes-and-workshops"], []) { Schedule = Policy }
    };
    private const string Guide = """
        <a href="/updates/Community-events-in-May">Community events in May</a></html>
        """;
    private const string Programme = """
        <h1>Community events in May</h1>
        <ul><li class=item>
        <div class=field-heading><h3>Music Workshop at Hall – book ahead</h3></div>
        <div class=field-content>
        <p>Hall, 12 Lake Drive</p><p>Workshop dates and times:</p>
        <ul><li>May 4 and 11, 2033</li><li>Sessions run at 12 p.m. and 2 p.m.</li></ul>
        <p><a href="https://town.example/events/?event_id=bf161c3f-9894-4357-b67c-11d36c95d748&amp;event_name=Music%20Workshop%20at%20Hall&amp;calendar_date=2033-05-04T12:00:00-04:00">Information</a></p>
        </div></li></ul></html>
        """;
    private static string Board()
    {
        var row = new
        {
            title = "At Hall: Music Workshop", slug = "instruments", venue = "Hall",
            startDate = "2033-05-04T16:00:00Z", endDate = "2033-05-11T19:00:00Z",
            categories = new[] { "classes-and-workshops", "event-kids-family" },
            coordinates = new { lat = 43.6, lng = -79.6 }, description = "Ages 7 to 13."
        };
        var json = "a:" + JsonSerializer.Serialize(new object?[] { "$", "$b", null, new { events = new[] { row } } });
        return "<script>self.__next_f.push([1," + JsonSerializer.Serialize(json) + "])</script></html>";
    }
    private static readonly DateTimeOffset Start = new(2033, 5, 4, 16, 0, 0, TimeSpan.Zero);
    private static readonly string Content = """
        <h1>At Hall: Music Workshop</h1>
        <section><h2>Event Overview</h2><p>Practice songs. Ages 7 to 13.</p></section>
        <script type="application/ld+json">
        {"@type":"Event","name":"At Hall: Music Workshop","url":"https://calendar.example/events/instruments",
         "description":"Practice songs. Ages 7 to 13.",
         "startDate":"2033-05-04T16:00:00Z","endDate":"2033-05-11T19:00:00Z",
         "location":{"name":"Hall","geo":{"latitude":43.6,"longitude":-79.6}}}</script>
        """ + PublishedSessionsTests.Page(PublishedSessionsTests.Row(Start),
            PublishedSessionsTests.Row(Start.AddDays(1)), PublishedSessionsTests.Row(Start.AddDays(7))) + "</html>";
    private readonly LocalVenueAdapter reader = new(LocalData.Load());

    [Fact]
    public async Task OnlyCorroboratedStartsSurviveAndLossOfEvidenceExpiresThem()
    {
        var pages = new CalendarIndexTests.Pages();
        pages.Bodies[Source.Url.AbsolutePath] = Board();
        pages.Bodies[Policy.Url.AbsolutePath] = Guide;
        pages.Bodies[Article.AbsolutePath] = Programme;
        pages.Bodies["/events/instruments"] = Content;
        var store = new FakeFeed();
        var clock = new Clock(Start.AddHours(-12));
        var refresh = new RefreshHandler(store, pages, [reader], LocalData.Load(), clock, new CalendarIndex());
        await refresh.Handle(new(Source), default);
        var results = store.Latest!.Listings;
        Assert.Equal([Start, Start.AddHours(2), Start.AddDays(7), Start.AddDays(7).AddHours(2)],
            results.Select(row => row.Start));
        Assert.All(results, row =>
        {
            Assert.True(row.UnknownEnd);
            var begins = row.Start.Day == Start.Day ? Start : Start.AddDays(7);
            Assert.Equal(new ProgrammeWindow(begins, begins.AddHours(3)), row.ProgrammeWindow);
            Assert.True(row.FitsAges([7, 13]));
            Assert.False(row.FitsAges([12, 14]));
            Assert.Null(row.Price);
        });
        Assert.Equal(4, pages.Visits.Count);
        Assert.DoesNotContain(pages.Visits, uri => uri.Host == Policy.Calendar.Host);
        clock.Advance(TimeSpan.FromHours(2));
        pages.Bodies.Remove(Article.AbsolutePath);
        await refresh.Handle(new(Source), default);
        Assert.Empty(store.Latest.Listings);
        Assert.Equal(1, store.Latest.Details!.Failed);
    }

    private Listing[] Check(string guide, string page)
    {
        var cards = reader.Index(Source, Board(), new(2033, 4, 26));
        var link = Assert.Single(reader.Confirm(Source, cards.Series, Article, guide));
        return reader.Sessions(Source with { Url = link.Url }, link, page).ToArray();
    }

    [Fact]
    public void AGuideCannotChangeAnActivityOrRelaxAnAgeLimit()
    {
        Assert.Equal(4, Check(Programme, Content).Length);
        Assert.Empty(Check(Programme.Replace("Music", "Crafts"), Content));
        Assert.Empty(Check(Programme.Replace("town.example", "other.example"), Content));
        Assert.Empty(Check(Programme.Replace("Hall, 12", "South Hall, 12"), Content));
        Assert.Empty(Check(Programme.Replace("2033-05-04", "2034-05-04"), Content));
        Assert.Empty(Check(Programme.Replace("4 and 11", "4, 7 and 11"), Content));
        Assert.Empty(Check(Programme.Replace("2 p.m.", "5 p.m."), Content));
        Assert.Empty(Check(Programme.Replace("Information", "Sold out"), Content));
        Assert.Empty(Check(Programme, Content.Replace("7 to 13", "6 to 15")));
        Assert.Empty(Check(Programme, Content.Replace("7 to 13", "7 to 13 months")));
        Assert.Empty(Check(Programme, Content.Replace("Practice songs.", "Adults only.")));
        Assert.Throws<InvalidDataException>(() => Check("<meta name=robots content=nofollow>" + Programme, Content));
    }

    [Fact]
    public void RestrictsArticleDiscoveryToOneNavigationMatch()
    {
        Assert.Equal(Article, reader.Article(Policy, Guide));
        Assert.Null(reader.Article(Policy, Guide.Replace("/updates", "https://other.example/updates")));
        Assert.Null(reader.Article(Policy, Guide.Replace("May", "June") + Guide));
        Assert.Null(reader.Article(Policy, Guide.Replace("events", "news")));
        Assert.Null(reader.Article(Policy, Guide.Replace("a href", "a rel=nofollow href")));
        Assert.Null(reader.Article(Policy, Guide.Replace("in-May", "in-May?redirect=home")));
    }
}
