// Acceptance Test
// Traces to: L2-056, L2-057
// Description: Verify the class calendar reader keeps only explicit, corroborated facts and rejects ambiguous, conflicting or restricted evidence.
using System.Globalization;
using System.Text.Json;
using Oggio.Application.Discovery;
using Oggio.Domain;
using Oggio.Infrastructure;
using Oggio.Infrastructure.Discovery;

namespace Oggio.Tests;

public class ClassCalendarTests
{
    private static readonly Catalog Catalog = LocalData.Load();
    private readonly ClassCalendar reader = new(Catalog);
    private static readonly Source Board = CalendarIndexTests.Calendar with
    {
        Format = "local-classes", DetailPath = "/whats-on/", Series = new(["kids", "youth"], []),
        Venues = new() { ["Studio"] = new(43.7, -79.5) { Street = "2 Bay Lane, Wood, ON, Canada" } }
    };
    private static readonly Source Detail = Board with { Url = new(Board.Url, "new-class") };
    private static readonly DateOnly First = new(2033, 2, 20);
    private const string Name = "Kids Make Lunch";
    private const string Time = """
        <time class="event-date" datetime="2033-02-20">Sunday, February 20, 2033</time>
        <time class="event-time-localized-start" datetime="2033-02-20">2:15&#8239;PM</time>
        <time class="event-time-localized-end" datetime="2033-02-20">3:45 PM</time>
        """;
    private static string Card => $"""
        <article class="eventlist-event--upcoming">
        <a class=eventlist-title-link href="/whats-on/new-class">{Name}</a>{Time}
        <span class=eventlist-meta-address>Studio (map)</span>
        <p class=eventlist-excerpt>Sunday, February 20, 2033, 2:15-3:45 PM at Studio, 2 Bay Lane, Wood (Room 4).
        $17.50 per child. Ages 7–12. Look forward to making a soup.</p></article>
        """;
    private static string Index(string cards) => $"""
        <html><base href=""><link rel=canonical href="{Board.Url}">
        <div class="eventlist--upcoming">{cards}</div></html>
        """;
    private static string Body => $$"""
        <html><base href=""><link rel=canonical href="{{Detail.Url}}"><meta property="og:site_name" content="Studio Kitchen">
        <script type="application/ld+json">
          {"@type":"Event","name":"{{Name}} — Studio Kitchen",
           "startDate":"2033-02-20T14:15:00-0500","endDate":"2033-02-20T15:45:00-0500",
           "location":{"@type":"Place","name":"Studio","address":"2 Bay Lane\nWood, ON\nCanada"}
          }
        </script><article class=eventitem><h1 class=eventitem-title>{{Name}}</h1>{{Time}}
        <span class="eventitem-meta-address-line eventitem-meta-address-line--title">Studio</span>
        <span class=eventitem-meta-address-line>2 Bay Lane</span><span class=eventitem-meta-address-line>Wood, ON</span>
        <span class=eventitem-meta-address-line>Canada</span>
        <div class=sqs-html-content><p>Class: Cooking workshop</p><p>Date: Sunday, February 20th, 2033</p>
        <p>Time: 2:15 – 3:45 pm</p><p>Cost: $17.50/child</p><p>Ages: 7-12</p>
        <p>Here is what your $17.50 ticket covers.</p></div></article></html>
        """;
    private CalendarLink Link => Assert.Single(reader.Index(Board, Index(Card), First).Series);

    [Theory]
    [InlineData(2033, 2, 20, "-0500")]
    [InlineData(2034, 7, 16, "-0400")]
    public void VerifiesTheLocalStartForNewClassesAndSeasons(int year, int month, int day, string offset)
    {
        var date = new DateOnly(year, month, day);
        var english = CultureInfo.InvariantCulture;
        var name = "Lunch for Kids " + year;
        string Update(string html) => html
            .Replace("20th,", "20,").Replace("Sunday, February 20, 2033", date.ToString("dddd, MMMM d, yyyy", english))
            .Replace("2033-02-20", date.ToString("yyyy-MM-dd", english))
            .Replace("-0500", offset).Replace(Name, name);
        var card = Assert.Single(reader.Index(Board, Index(Update(Card)), date.AddDays(-5)).Series);
        var listings = reader.Sessions(Detail, card, Update(Body));
        var result = Assert.Single(Verification.Check(null, listings, new(year, month, day, 0, 0, 0, TimeSpan.Zero), Catalog));
        Assert.Equal(name, result.Title);
        Assert.Equal(90, (result.End - result.Start).TotalMinutes);
        Assert.Equal(14 + (offset == "-0500" ? 5 : 4), result.Start.UtcDateTime.Hour);
        Assert.True(result.ChildRequired);
        Assert.False(result.FitsAges([6, 10]));
        Assert.True(result.FitsAges([8, 8]));
        Assert.False(result.FitsAges([9, 13]));
        Assert.Equal(new TicketQuote(17.50m, 17.50m, "per child"), result.TicketQuote);
        Assert.Null(result.Price);
        Assert.True(card.Matches(result));
        Assert.Contains("Cooking", result.Interests);
        Assert.DoesNotContain("ticket covers", JsonSerializer.Serialize(result));
    }

    [Fact]
    public void PreservesActivitiesOnlyFromTheReviewedClassField()
    {
        var text = Body.Replace("Cooking workshop", "Cooking workshop with a craft table")
            .Replace("<p>Cost:", "<p>Other sessions include board games</p><p>Cost:");
        var entries = reader.Sessions(Detail, Link, text);
        var saved = Assert.Single(Verification.Check(null, entries, new(2033, 2, 18, 0, 0, 0, TimeSpan.Zero), Catalog));
        Assert.Contains("Crafts", ActivitySearch.AfterStorage(saved).Interests);
        Assert.Contains("Cooking", saved.Interests);
        Assert.DoesNotContain("Board games", ActivitySearch.AfterStorage(saved).Interests);
        Assert.DoesNotContain("craft table", JsonSerializer.Serialize(saved));
    }

    [Theory]
    [InlineData("2:15-3:45", "2:15-4:45")]
    [InlineData("2 Bay", "2 Other")]
    [InlineData("7–12", "12–7")]
    [InlineData("7–12", "7–22")]
    [InlineData("Ages", "Tables")]
    [InlineData("per child", "per person")]
    [InlineData("Kids", "Adults")]
    [InlineData("Kids", "Sold out for Kids")]
    [InlineData("soup.", "soup. Ages 14+ only.")]
    [InlineData("soup.", "soup. Extra $7.")]
    [InlineData("soup.", "soup. Join the waitlist.")]
    public void RejectsConflictingOrUnsuitableCards(string from, string to)
    {
        var result = reader.Index(Board, Index(Card.Replace(from, to)), First);
        Assert.True(result.ConfirmedEmpty);
        Assert.Empty(result.Series);
    }

    [Theory]
    [InlineData("17.50/child", "20.00/child")]
    [InlineData("17.50 ticket", "18.50 ticket")]
    [InlineData("Ages: 7-12", "Ages: 7-11")]
    [InlineData("February 20th,", "February 19th,")]
    [InlineData("3:45 pm", "4:45 pm")]
    [InlineData("3:45 PM", "4:45 PM")]
    [InlineData("-0500", "-0400")]
    [InlineData("15:45:00", "15:30:00")]
    [InlineData("content=\"Studio Kitchen\"", "content=\"Other Studio\"")]
    [InlineData(" — Studio", " — Other")]
    [InlineData("\"@type\":\"Event\"", "\"@type\":\"Event\",\"isAccessibleForFree\":true")]
    [InlineData("\"@type\":\"Event\"", "\"@type\":\"Event\",\"eventStatus\":\"EventCancelled\"")]
    [InlineData("2 Bay Lane</span>", "1 Bay Lane</span>")]
    [InlineData("Wood, ON\\nCanada", "Wood, BC\\nCanada")]
    [InlineData("covers.", "covers. Sold out.")]
    public void RechecksPriceAudienceTimeAndAddressOnTheDetail(string before, string after)
    {
        var altered = Body.Replace(before, after);
        Assert.NotEqual(Body, altered);
        Assert.Empty(reader.Sessions(Detail, Link, altered));
    }

    [Fact]
    public void OnlyFollowsDatedUpcomingLinksInsideTheApprovedSection()
    {
        Assert.Single(reader.Sessions(Detail, Link, Body));
        Assert.Empty(reader.Index(Board, Index(""), First).Series);
        Assert.Empty(reader.Index(Board, Index(Card + Card.Replace(Name, "Other Kids Class")), First).Series);
        Assert.Empty(reader.Index(Board, Index(Card), First.AddDays(1)).Series);
        Assert.Empty(reader.Index(Board, Index(Card), First.AddDays(-30)).Series);
        foreach (var path in new[] { "/other/new-class", "/whats-on/order?cart=1", "https://other.example/whats-on/test" })
            Assert.Throws<InvalidDataException>(() => reader.Index(Board, Index(Card.Replace("/whats-on/new-class", path)), First));
        Assert.Throws<InvalidDataException>(() => reader.Index(Board, Index(Card).Replace("base href=\"\"", "base href=\"/cart\""), First));
        Assert.Throws<InvalidDataException>(() => reader.Sessions(Detail, Link, Body.Replace("<html>", "<html><meta name=robots content=noindex>")).ToArray());
        Assert.Throws<InvalidDataException>(() => reader.Parse(Detail, Body).ToArray());
        Assert.DoesNotContain(Registry.Load().Sources, x => x.Format == reader.Format);
        Assert.Contains(Registry.Load(true).Sources, x => x.Format == reader.Format);
    }

    [Fact]
    public void RevalidatesWhenTheCardChangesAndRequiresAReviewedAddress()
    {
        var revised = Assert.Single(reader.Index(Board, Index(Card.Replace("17.50", "24.50")), First).Series);
        Assert.NotEqual(JsonSerializer.Serialize(Link.Evidence()), JsonSerializer.Serialize(revised.Evidence()));
        Assert.Empty(reader.Sessions(Detail, revised, Body));
        foreach (var source in new[]
        {
            Board with { Venues = new() { ["Studio"] = new(43.7, -79.5) } },
            Board with { Series = null },
            Board with { DetailPath = "/orders/" }
        })
        {
            using var input = new MemoryStream(JsonSerializer.SerializeToUtf8Bytes(new Registry([source])));
            Assert.Throws<InvalidDataException>(() => Registry.Read(input));
        }
    }
}
