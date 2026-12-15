// Acceptance Test
// Traces to: L2-056, L2-057
// Description: Verify the news adapter reader keeps only explicit, corroborated facts and rejects ambiguous, conflicting or restricted evidence.
using System.Globalization;
using System.Text.Json;
using System.Xml;
using Oggio.Application.Discovery;
using Oggio.Domain;
using Oggio.Infrastructure;
using Oggio.Infrastructure.Discovery;

namespace Oggio.Tests;

public class NewsAdapterTests
{
    private static readonly Source Feed = CalendarIndexTests.Calendar with
    {
        Format = "local-news", Url = new("https://calendar.example/bulletins?format=rss"), DetailPath = null,
        Venues = new() { ["Main Centre"] = new(47, -72, "Main Arts Centre"), ["Old Mill"] = new(47.2, -72.3) }
    };
    private readonly Catalog catalog = LocalData.Load();
    private const string Article = """
        <item><title>Riverside Open House</title><link>https://calendar.example/bulletins/open-house</link>
        <pubDate>Tue, 04 Mar 2025 10:00:00 +0000</pubDate>
        <m:content xmlns:m="http://www.rssboard.org/media-rss" url="https://images.example/poster" />
        <description><![CDATA[<p>Free admission. All ages are welcome!</p>
        <p>Join our choir! Visit the craft table.</p>
        <p>June 3, 2031 | 1:00–4:30 p.m.</p><p>Main Centre — Room B</p>
        <p><a href="https://tickets.example/private?ref=campaign">Please register in advance</a></p>]]></description></item>
        """;
    private static string FeedXml(string posts = Article) => $"""
        <rss version="2.0"><channel><link>https://calendar.example/bulletins/</link>
        {posts}</channel></rss>
        """;

    [Theory]
    [InlineData(2031, "June", 17, "Main Centre — Room B", "Main Arts Centre")]
    [InlineData(2032, "January", 18, "Old Mill", "Old Mill")]
    public void ReadsOnlyThePublishedSlotInTheLocalTimeZone(int year, string month, int hour, string location, string venue)
    {
        var text = FeedXml().Replace("2031", year.ToString(CultureInfo.InvariantCulture))
            .Replace("June", month).Replace("Main Centre — Room B", location);
        var entries = new NewsAdapter(catalog).Parse(Feed, text).ToArray();
        var listing = Assert.Single(Verification.Check(null, entries, new(year, 1, 1, 0, 0, 0, TimeSpan.Zero), catalog));
        Assert.Equal("Riverside Open House", listing.Title);
        Assert.Equal(new DateTimeOffset(year, month == "June" ? 6 : 1, 3, hour, 0, 0, TimeSpan.Zero), listing.Start);
        Assert.Equal(listing.Start.AddMinutes(210), listing.End);
        Assert.Equal(venue, listing.Venue);
        Assert.Equal(Feed.Venues[location.Split(" — ")[0]].Latitude, listing.Latitude);
        Assert.Equal(0, listing.Price);
        Assert.Contains("registration", listing.Audience);
        Assert.Contains("Live music", listing.Interests);
        Assert.Contains("Crafts", ActivitySearch.AfterStorage(listing).Interests);
        Assert.Empty(listing.Tags);
        Assert.Null(listing.VerifiedAt);
        Assert.Equal("https://calendar.example/bulletins/open-house", listing.Url);
        var stored = JsonSerializer.Serialize(listing);
        Assert.DoesNotContain("tickets.example", stored);
        Assert.DoesNotContain("images.example", stored);
        Assert.DoesNotContain("Visit the craft table", stored);
        Assert.Empty(Verification.Check(null, entries, listing.End, catalog));
    }

    [Theory]
    [InlineData("open-house", "../open-house")]
    [InlineData("open-house", "open-house/extra")]
    [InlineData("open-house", "open-house?ref=partner")]
    [InlineData("open-house", "open-house#seats")]
    [InlineData("calendar.example/bulletins/open", "another.example/bulletins/open")]
    [InlineData("bulletins/open", "bulletins-old/open")]
    [InlineData("<title>", "<title>Sold out ")]
    [InlineData("<title>", "<title>  </title><title>")]
    [InlineData("<description>", "<content>Cancelled</content><description>")]
    [InlineData("June 3, 2031", "June 3")]
    [InlineData("June 3, 2031", "Monday, June 3, 2031")]
    [InlineData("June 3, 2031", "February 29, 2031")]
    [InlineData("June 3, 2031 | 1:00–4:30 p.m.", "November 2, 2031 | 1:30 a.m.–3:00 a.m.")]
    [InlineData("1:00–4:30 p.m.", "1:00–4:30")]
    [InlineData("1:00–4:30 p.m.", "1–4 p.m. or 6 p.m.")]
    [InlineData("1:00–4:30 p.m.", "11–1 p.m.")]
    [InlineData("Main Centre", "Other Place")]
    [InlineData("Room B", "or Old Mill")]
    [InlineData("Room B", "Room B</p><p>Old Mill")]
    [InlineData("Free admission.", "Free admission with a pass.")]
    [InlineData("All ages are welcome!", "All ages 12 and up.")]
    [InlineData("All ages are welcome!", "No children.")]
    [InlineData("<p>June", "<p hidden>June")]
    [InlineData("<p>June", "<p style='display: none'>June")]
    [InlineData("<p>Main", "<p aria-hidden='true'>Main")]
    [InlineData("choir", "choir</p><p>2029-11-20 | 1–3 pm")]
    [InlineData("Please register", "Ages 9+ only")]
    [InlineData("Please register", "Registration has closed")]
    [InlineData("Please register", "Youth $5")]
    [InlineData("Please register", "Now online only")]
    [InlineData("Please register", "Postponed until June 17, 2031")]
    [InlineData("Please register", "Extra show at 9:00")]
    public void SkipsAmbiguousNewsAndConflictingRestrictions(string before, string after) =>
        Assert.Empty(new NewsAdapter(catalog).Parse(Feed, FeedXml().Replace(before, after)));

    [Fact]
    public void RequiresAnIndependentInvitationForEachPage()
    {
        var adapter = new NewsAdapter(catalog);
        var article = Article.Replace("open-house", "second");
        var missingAudience = article.Replace("All ages are welcome!", "");
        Assert.Single(adapter.Parse(Feed, FeedXml(Article + missingAudience)));
        Assert.Empty(adapter.Parse(Feed, FeedXml(Article + Article.Replace("Open House", "Cancelled"))));
        Assert.Empty(adapter.Parse(Feed, FeedXml(missingAudience + Article.Replace("Free admission.", ""))));
        var item = Assert.Single(adapter.Parse(Feed, FeedXml(Article.Replace("Join our choir", "Thanks to our choir"))));
        Assert.Equal("Crafts", item.Category);
    }

    [Fact]
    public void RequiresTheConfiguredNewsChannelAndRemainsLocal()
    {
        var adapter = new NewsAdapter(catalog);
        Assert.Throws<XmlException>(() => adapter.Parse(Feed, "<!DOCTYPE rss>" + FeedXml()).ToArray());
        Assert.Throws<InvalidDataException>(() => adapter.Parse(Feed, FeedXml().Replace("bulletins/", "releases/")).ToArray());
        Assert.DoesNotContain(Registry.Load().Sources, s => s.Format == adapter.Format);
        Assert.Contains(Registry.Load(true).Sources, s => s.Format == adapter.Format);
        foreach (var source in new[] { Feed with { Venues = [] }, Feed with { Url = new("https://calendar.example/?format=rss") },
            Feed with { Url = new("https://calendar.example/bulletins?format=json") }, Feed with { DetailPath = "/more/" } })
        {
            using var input = new MemoryStream(JsonSerializer.SerializeToUtf8Bytes(new Registry([source])));
            Assert.Throws<InvalidDataException>(() => Registry.Read(input));
        }
    }
}
