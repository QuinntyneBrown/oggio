// Acceptance Test
// Traces to: L2-056, L2-057
// Description: Verify the roundup adapter reader keeps only explicit, corroborated facts and rejects ambiguous, conflicting or restricted evidence.
using System.Globalization;
using System.Text.Json;
using System.Xml;
using Oggio.Application.Discovery;
using Oggio.Domain;
using Oggio.Infrastructure;
using Oggio.Infrastructure.Discovery;

namespace Oggio.Tests;

public class RoundupAdapterTests
{
    private static readonly Source Feed = CalendarIndexTests.Calendar with
    {
        Format = "local-roundup", Url = new("https://news.example/syndication/"), DetailPath = null,
        Venues = new() { ["Pavilion, 9 New St."] = new(40, -77, "Pavilion") }
    };
    private readonly Catalog catalog = LocalData.Load();
    private const string Card = """
        <h3 class="wp-block-heading">Maker &amp; Grower Day · Centre</h3>
        <p><strong>Tuesday, June 3 | 10 a.m.–4 p.m. | Pavilion, 9 New St. | Free admission</strong></p>
        <p>Local vendors and a kids’ corner.</p>
        <p><a href="https://tracker.example/go?ad=1">More</a></p>
        """;
    private static string Xml(string card = Card) => $"""
        <rss xmlns:atom="http://www.w3.org/2005/Atom" xmlns:c="http://purl.org/rss/1.0/modules/content/">
        <channel><link>https://news.example/</link><atom:link rel="self" href="{Feed.Url}" />
        <item><title>Community outings | June 2031</title><link>https://news.example/roundup/</link>
        <c:encoded><![CDATA[{card}]]></c:encoded></item></channel></rss>
        """;

    [Theory]
    [InlineData(2031, "Tuesday", "Maker & Grower Day")]
    [InlineData(2032, "Thursday", "Garden Exchange")]
    public void UsesExplicitPublicationMonthAndLocalHours(int year, string weekday, string name)
    {
        var xml = Xml().Replace("2031", year.ToString(CultureInfo.InvariantCulture)).Replace("Tuesday", weekday)
            .Replace("Maker &amp; Grower Day", name);
        var entries = new RoundupAdapter(catalog).Parse(Feed, xml);
        var listing = Assert.Single(Verification.Check(null, entries, new(year, 6, 1, 0, 0, 0, TimeSpan.Zero), catalog));
        Assert.Equal(name, listing.Title);
        Assert.Equal(new DateTimeOffset(year, 6, 3, 14, 0, 0, TimeSpan.Zero), listing.Start);
        Assert.Equal(listing.Start.AddHours(6), listing.End);
        Assert.Equal("Pavilion", listing.Venue);
        Assert.Equal("Families", listing.Audience);
        Assert.Equal(0, listing.Price);
        Assert.Contains("Markets", listing.Interests);
        Assert.Empty(listing.Tags);
        Assert.Equal("https://news.example/roundup/", listing.Url);
        Assert.DoesNotContain("vendor", JsonSerializer.Serialize(listing), StringComparison.OrdinalIgnoreCase);
    }

    [Theory]
    [InlineData("June 2031", "June")]
    [InlineData("June 2031", "July 2031")]
    [InlineData("June 2031", "June 2032")]
    [InlineData("June 3", "June 3 and 10")]
    [InlineData("4 p.m.", "4 p.m. or 6 p.m.")]
    [InlineData("Free admission", "Free with ticket")]
    [InlineData("9 New", "8 New")]
    [InlineData("kids’ corner", "food court")]
    [InlineData("More", "Sold out")]
    [InlineData("More", "Online only")]
    [InlineData("More", "$9 tickets")]
    [InlineData("More", "Ages 8+")]
    [InlineData("<p><strong>", "<p hidden><strong>")]
    [InlineData("https://news.example/roundup/", "https://publisher.example/roundup/")]
    [InlineData("roundup/", "roundup/?name=pat")]
    public void DropsUnresolvedOrRestrictedRows(string before, string after) =>
        Assert.Empty(new RoundupAdapter(catalog).Parse(Feed, Xml().Replace(before, after)));

    [Fact]
    public void AdjacentActivitiesStayWithTheirOwnCalendarCard()
    {
        var left = Card.Replace("kids’ corner", "kids’ corner with board games");
        var right = Card.Replace("Maker &amp; Grower Day", "Moon Fair").Replace("kids’ corner", "kids’ corner with a lantern walk");
        var rows = new RoundupAdapter(catalog).Parse(Feed, Xml(left + right));
        var saved = Verification.Check(null, rows, new(2031, 6, 1, 0, 0, 0, TimeSpan.Zero), catalog);
        Assert.Equal(2, saved.Length);
        var games = ActivitySearch.AfterStorage(saved[0]);
        var walk = ActivitySearch.AfterStorage(saved[1]);
        Assert.Contains("Board games", games.Interests);
        Assert.DoesNotContain("Lights", games.Interests);
        Assert.DoesNotContain("Board games", walk.Interests);
        Assert.Contains("Lights", walk.Interests);
    }

    [Fact]
    public void CardsDoNotShareAudienceOrCancellation()
    {
        var second = Card.Replace("Maker &amp; Grower Day", "Open House").Replace("kids’ corner", "snacks");
        var third = Card.Replace("Maker &amp; Grower Day", "Cancelled");
        var one = Assert.Single(new RoundupAdapter(catalog).Parse(Feed, Xml(Card + second + third)));
        Assert.Equal("Maker & Grower Day", one.Title);
    }

    [Fact]
    public void RequiresAnExplicitFeedAndReviewedAddresses()
    {
        var adapter = new RoundupAdapter(catalog);
        Assert.Throws<InvalidDataException>(() => adapter.Parse(Feed, Xml().Replace("syndication", "other")).ToArray());
        Assert.Throws<XmlException>(() => adapter.Parse(Feed, "<!DOCTYPE rss>" + Xml()).ToArray());
        using var input = new MemoryStream(JsonSerializer.SerializeToUtf8Bytes(new Registry([Feed with { Venues = [] }])));
        Assert.Throws<InvalidDataException>(() => Registry.Read(input));
        Assert.DoesNotContain(Registry.Load().Sources, x => x.Format == adapter.Format);
        Assert.Contains(Registry.Load(true).Sources, x => x.Format == adapter.Format);
    }
}
