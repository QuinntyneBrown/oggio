using System.Globalization;
using System.Text.Json;
using Oggio.Application.Discovery;
using Oggio.Domain;
using Oggio.Infrastructure;
using Oggio.Infrastructure.Discovery;

namespace Oggio.Tests;

public class RegistrationCalendarTests
{
    private readonly RegistrationCalendar reader = new(LocalData.Load());
    private const string Tenant = "b9d00aff-13d0-4c4c-8d1d-6cca185f3058";
    private static readonly DateOnly Day = new(2034, 2, 18);
    private static readonly Source Board = CalendarIndexTests.Calendar with
    {
        Format = "local-imis", Url = new("https://calendar.example/list/Events_List.aspx"),
        Venues = new() { ["2 Lane"] = new(43.6, -79.6, "Gallery") },
        Series = new(["family", "youth"], [])
    };

    private static string Query(string key) => $"?EventKey={key}&WebsiteKey={Tenant}";
    private static Uri Page(string key) => new(Board.Url, "/events/Event_display.aspx" + Query(key));
    private static string Card(string key, DateOnly day, string title = "Family Musical") => $"""
        <div class=SearchResultSummary>
          <div class=ListItemTitle><a href="../Event.aspx{Query(key)}">{title}</a></div>
          <div class=Description><span id="ctl_AbstractLabel"><b>When:</b>
          {day.ToString("MMMM d, yyyy", CultureInfo.InvariantCulture)}</span></div>
        </div>
        """;

    private static string List(params string[] cards) =>
        $"""<html><link rel=canonical href="{Board.Url}">{string.Join("", cards)}</html>""";

    private static string Detail(string id, DateOnly day, bool summer = false, string first = "10:00 AM") => $"""
        <html><link rel=canonical href="https://calendar.example/list/Event_display.aspx?EventKey={id}">
        <form action="./Event_display.aspx{Query(id)}">
        <h2 class=panel-title>Family Musical</h2><div class=EventDisplay>
          <div class=EventSummary>Recommended for ages 6 – 12. Adults must attend. $5 + HST. Members: free.</div>
          <div class=EventDetails>
            <span id=ctl_WhenData>{day.ToString("M/d/yyyy", CultureInfo.InvariantCulture)}
            {first} - 2:30 PM<br>Eastern {(summer ? "Daylight" : "Standard")} Time</span>
            <span id=ctl_AddressData>2 Lane</span>
          </div>
        </div></form></html>
        """;

    [Theory]
    [InlineData(2033, 12, 31, false)]
    [InlineData(2036, 2, 29, false)]
    [InlineData(2039, 7, 7, true)]
    public async Task CarriesTheEventKeyThroughDiscoveryAndExpiry(int year, int month, int number, bool summer)
    {
        var day = new DateOnly(year, month, number);
        var clock = new Clock(new DateTimeOffset(year, month, number, 13, 0, 0, TimeSpan.Zero).AddDays(-1));
        var pages = new CalendarIndexTests.Pages();
        pages.Bodies[Board.Url.AbsolutePath] = List(Card("matinee", day), Card("extra", day), Card("other", day, "Sold out"));
        pages.Bodies[Page("matinee").PathAndQuery] = Detail("matinee", day, summer);
        pages.Bodies[Page("extra").PathAndQuery] = Detail("extra", day, summer, "12:15 PM");
        var store = new FakeFeed();
        var refresh = new RefreshHandler(store, pages, [reader], LocalData.Load(), clock, new CalendarIndex());
        await refresh.Handle(new(Board), default);
        var result = store.Latest!;
        Assert.Equal(3, pages.Visits.Count);
        Assert.True(result.Details!.IncludeQuery);
        Assert.Equal(2, result.Details.Attempts.Count);
        var events = Verification.Merge([result], clock.GetUtcNow()).OrderBy(e => e.Start).ToArray();
        Assert.Equal(2, events.Length);
        Assert.Equal(summer ? 14 : 15, events[0].Start.UtcDateTime.Hour);
        Assert.Equal(TimeSpan.FromMinutes(135), events[1].Start - events[0].Start);
        Assert.All(events, item =>
        {
            Assert.Equal("Gallery", item.Venue);
            Assert.True(item.UnknownEnd);
            Assert.Null(item.Price);
            Assert.True(item.ChildRequired);
            Assert.True(item.FitsAges([6, 12]));
            Assert.False(item.FitsAges([6, 13]));
            Assert.Contains("Theatre", item.Interests);
        });
        clock.Advance(TimeSpan.FromHours(3));
        pages.Bodies[Board.Url.AbsolutePath] = List(Card("matinee", day, "Family Musical (SOLD OUT)"), Card("extra", day));
        await refresh.Handle(new(Board), default);
        Assert.Equal(Page("extra").AbsoluteUri, Assert.Single(store.Latest!.Listings).Url);
    }

    [Fact]
    public void RejectsAmbiguousCardsRedirectsAndUntrustedQueries()
    {
        var card = Card("sample", Day);
        var cards = List(Card("ordinary", Day, "Talk"), Card("same", Day), Card("same", Day, "Other"),
            Card("withdrawn", Day), Card("withdrawn", Day, "Class cancelled"), Card("later", Day.AddDays(27)),
            Card("past", Day.AddDays(-1)), Card("youth", Day, "Youth Show"),
            card.Replace("../", "https://other.example/"), card.Replace("../", "http://calendar.example/"),
            card.Replace("Event.aspx", "Login.aspx"), card.Replace("a href", "a rel=nofollow href"),
            card.Replace("sample", "a%2Fb"), card.Replace("sample", "x&more=1"),
            card.Replace(Tenant, Tenant + "&return=other"), card.Replace(Tenant, "wrong"),
            card.Replace("EventKey", "EVENTKEY"), Card("far", Day.AddDays(30)));
        var result = reader.Index(Board, cards, Day);
        Assert.Equal([Page("youth"), Page("ordinary"), Page("later")], result.Series.Select(c => c.Url));
        Assert.Throws<InvalidDataException>(() => reader.Index(Board,
            List(card, Card("other", Day).Replace(Tenant, Guid.NewGuid().ToString())), Day));
        Assert.Throws<InvalidDataException>(() => reader.Index(Board, cards.Replace("</html>", ""), Day));
        Assert.Throws<InvalidDataException>(() => reader.Index(Board, "<meta name=robots content=noindex>" + cards, Day));
    }

    [Fact]
    public void ChecksTitleAgeRegistrationDateVenueAndTimeZoneIndependently()
    {
        var entry = Assert.Single(reader.Index(Board, List(Card("key", Day)), Day).Series);
        var page = Detail("key", Day);
        Listing[] Read(string html) => reader.Sessions(Board with { Url = entry.Url }, entry, html).ToArray();
        var show = Assert.Single(Read(page.Replace("ages 6 – 12", "children ages 5 and up")));
        Assert.Equal((5, 120), (show.MinAge, show.MaxAge));
        Assert.False(show.ChildRequired);
        Assert.Empty(Read(page.Replace("ages 6 – 12", "adults")));
        Assert.Empty(Read(page.Replace("ages 6 – 12", "ages 6–12 and ages 13–16")));
        Assert.Empty(Read(page.Replace("ages 6 – 12", "ages 12-6")));
        Assert.Empty(Read(page.Replace("ages 6 – 12", "ages 16+ adults only")));
        Assert.Empty(Read(page.Replace("Family Musical", "Other title")));
        Assert.Empty(Read(page.Replace("2 Lane", "2 Lane Annex")));
        Assert.Empty(Read(page.Replace("2:30 PM", "9:30 AM")));
        Assert.Empty(Read(page.Replace("Eastern", "Central")));
        Assert.Empty(Read(page.Replace("2 Lane", "2 Lane</span><b>Sold out</b><span>")));
        Assert.Empty(Read(page.Replace("action=\"./", "action=\"../")));
        Assert.Empty(Read(Detail("key", Day.AddDays(1))));
        Assert.Throws<InvalidDataException>(() => Read(Detail("another", Day)));
    }

    [Fact]
    public void IdentifiesSupervisedArtWorkshopsFromThePublishedActivity()
    {
        const string title = "Creative workshop";
        var card = Assert.Single(reader.Index(Board, List(Card("key", Day, title)), Day).Series);
        Listing Read(string description)
        {
            var body = Detail("key", Day).Replace("Family Musical", title)
                .Replace("Adults must attend.", "Adults must attend. " + description);
            return Assert.Single(reader.Sessions(Board with { Url = card.Url }, card, body));
        }
        Assert.Contains("Crafts", Read("An art educator will show you how. One creation per registration.").Tags);
        Assert.Contains("Crafts", Read("Take part in a hands-on art project with your family.").Tags);
        Assert.DoesNotContain("Crafts", Read("An art educator will discuss a collection of landscapes.").Tags);
        Assert.DoesNotContain("Crafts", Read("One snack per registration.").Tags);
    }

    [Fact]
    public void UsesOnlyTheVerifiedStreetAndPostcodeForALocalRegistration()
    {
        const string address = "87 River St W H2K1X3";
        const string contact = "87 River St. W., Montréal QC, H2K 1X3";
        var source = Board with { Venues = new() { [address] = new(45.5, -73.6, "Museum") } };
        var card = Assert.Single(reader.Index(source, List(Card("key", Day)), Day).Series);
        Listing[] Read(string where, string footer = "") => reader.Sessions(source with { Url = card.Url }, card,
            Detail("key", Day).Replace("2 Lane", where)
                .Replace("</html>", $"<footer><p>{footer}</p></footer></html>")).ToArray();

        Assert.Equal("Museum", Assert.Single(Read("87 River St. W<br>H2K 1X3")).Venue);
        const string transposition = "87 River St. W HK21X3";
        Assert.Equal("Museum", Assert.Single(Read(transposition, contact)).Venue);
        Assert.Empty(Read(transposition));
        Assert.Empty(Read(transposition, contact.Replace("87", "187")));
        Assert.Empty(Read(transposition, contact.Replace("H2K", "H3K")));
        Assert.Empty(Read("87 River St. E HK21X3", contact));
        Assert.Empty(Read("87 River St. W H2K2X3", contact));
        Assert.Empty(Read("87 River St. W HK2X13", contact));
        Assert.Empty(Read("87 River St. W", contact));
        Assert.Empty(Read("Offsite at 87 River St. W H2K1X3", contact));
        Assert.Empty(Read(transposition, $"<span hidden>{contact}</span>"));
        source.Venues.Add("87 River St W H2K1X4", new(45.501, -73.6, "Other"));
        Assert.Empty(Read(transposition, contact));
    }

    [Fact]
    public void RequiresAnExplicitLocalCalendarAndVettedAddress()
    {
        static void Load(Source board)
        {
            using var stream = new MemoryStream(JsonSerializer.SerializeToUtf8Bytes(new Registry([board])));
            Registry.Read(stream);
        }
        Load(Board);
        Assert.Throws<InvalidDataException>(() => Load(Board with { Venues = [] }));
        Assert.Throws<InvalidDataException>(() => Load(Board with { Series = null }));
        Assert.Throws<InvalidDataException>(() => Load(Board with { Url = Page("one") }));
        Assert.Throws<InvalidDataException>(() => Load(Board with { DetailPath = "/" }));
        Assert.DoesNotContain(Registry.Load().Sources, s => s.Format == "local-imis");
    }
}
