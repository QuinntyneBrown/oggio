// Acceptance Test
// Traces to: L2-289, L2-290, L2-296, L2-301
// Description: The share email says who sent it and what it is, in HTML and text, carries only the links it should, and can be stopped by anyone who gets one.
using System.Net;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Oggio.Api.Email;
using Oggio.Api.Share;
using Oggio.Domain;
using static Oggio.Tests.ShareSite;

namespace Oggio.Tests;

public sealed class ShareEmailTests
{
    private static readonly GooglePerson Omar = new("send-omar", "omar@example.test", "Omar Haddad");

    private static async Task<Mail> Sent(ShareSite share, Listing item, string? note = null, string name = "Rosa")
    {
        var id = await share.Listed(item);
        using var answer = await share.Share(id, people: [Once(name, "rosa@example.test")], note: note);
        Assert.True(answer.StatusCode == HttpStatusCode.Accepted, await answer.Content.ReadAsStringAsync());
        await share.Work();
        return share.Mail.Sent[^1];
    }

    private const string Wordmark = "https://oggio.ca/mail/logo.png";

    private static string[] Links(string html) =>
        [.. Regex.Matches(html, "(?:href|src)=\"([^\"]*)\"").Select(x => WebUtility.HtmlDecode(x.Groups[1].Value))];

    [Fact]
    public async Task ItSaysWhoSentItAndEverythingAboutTheEventInBothParts()
    {
        await using var share = await new ShareSite().Start();
        var mail = await Sent(share, Storytime() with { ImagePath = "/images/story.jpg" }, "Ada would love this.\nMeet us there?");

        Assert.Equal(("hello@oggio.ca", "Maya via Oggio"), (mail.From, mail.FromName));
        Assert.Equal("Maya shared: Animal tales storytime", mail.Subject);
        var html = WebUtility.HtmlDecode(Regex.Replace(mail.Html, "<style>.*?</style>|<[^>]+>", "\n"));
        foreach (var words in new[]
        {
            "Hi Rosa,", "Maya thought you’d like this", "Animal tales storytime", "When", "Sat 19 December · 11:00 AM – 11:45 AM",
            "Where", "Rockcliffe Park branch, Ottawa Public Library", "Cost", "Free", "See the event",
            "https://oggio.ca/e/",
            "Oggio picks one good thing to do each day, chosen for your family and your plans.", "Find yours at oggio.ca",
            "You got this because Maya added rosa@example.test to share events with.", "Stop emails from Maya",
            "Stop all Oggio emails", Address,
        })
        {
            Assert.Contains(words, html);
            Assert.Contains(words, mail.Text);
        }
        Assert.Contains("“Ada would love this.\nMeet us there?”", mail.Text);
        Assert.Contains("Ada would love this.<br>Meet us there?", mail.Html);
        Assert.DoesNotContain("Rossi", mail.Html + mail.Text);
        Assert.DoesNotContain(Maya.Email, mail.Html + mail.Text);

        var links = Links(mail.Html);
        Assert.Equal(["https://oggio.ca", Wordmark, "https://oggio.ca/images/story.jpg", links[3], "https://oggio.ca"], links[..5]);
        Assert.StartsWith(ShareEvents.LinkTo(Storytime()) + "?from=", links[3]);
        // The address written under the button is the page's own. The signed part after it is only for the link.
        Assert.Contains($">{ShareEvents.LinkTo(Storytime())}</p>", mail.Html);
        using var visitor = share.Site.Browser();
        var address = new Uri(links[3]);
        var sender = "/api/event-pages/" + address.Segments.Last() + "/sender?token=" + address.Query[6..];
        var verified = await visitor.GetAsync(sender);
        Assert.Equal("{\"name\":\"Maya\"}", await verified.Content.ReadAsStringAsync());
        Assert.True(verified.Headers.CacheControl?.NoStore);
        Assert.True(verified.Headers.CacheControl?.Private);
        Assert.Equal(HttpStatusCode.NoContent, (await visitor.GetAsync(sender.Replace(address.Segments.Last(), "another"))).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await visitor.GetAsync(sender + "tampered")).StatusCode);
        Assert.Equal(7, links.Length);
        Assert.All(links[5..], x => Assert.StartsWith("https://oggio.ca/unsubscribe?t=", x));
        Assert.DoesNotMatch("(?i)<script|@import|url\\(|<form|<iframe|prefers-color-scheme", mail.Html);
        Assert.Contains("max-width:600px", mail.Html);
    }

    [Theory]
    [InlineData("http://library.example.test/event")]
    [InlineData("https://127.0.0.1/event")]
    [InlineData("https://user:word@library.example.com/event")]
    [InlineData("javascript:alert(1)")]
    public void AnAddressNobodyShouldBeSentToIsNoListing(string url) =>
        Assert.StartsWith("https://oggio.ca/e/", ShareEvents.LinkTo(Storytime() with { Url = url }));

    [Fact]
    public async Task AFilmHasNoPageSoTheOnlyPlaceToVisitIsOggio()
    {
        await using var share = await new ShareSite().Start();
        using (var answer = await share.Share("-33856", people: [Once("Rosa", "rosa@example.test")], kind: "film"))
            Assert.Equal(HttpStatusCode.Accepted, answer.StatusCode);
        await share.Work();
        var mail = Assert.Single(share.Mail.Sent);
        Assert.DoesNotContain("See the event", mail.Html + mail.Text);
        Assert.DoesNotContain("https://oggio.ca/e/", mail.Html + mail.Text);
        Assert.Contains("PG · 2h 30m", mail.Text);
        Assert.All(Links(mail.Html), x => Assert.StartsWith("https://oggio.ca", x));
        Assert.All(Regex.Matches(mail.Text, "https?://[^/\\s]+").Select(x => x.Value), x => Assert.Equal("https://oggio.ca", x));
    }

    [Theory]
    [InlineData("https://pictures.example.test/story.jpg")]
    [InlineData("//pictures.example.test/story.jpg")]
    [InlineData("/images/../api/account.jpg")]
    [InlineData("/images/story.svg")]
    [InlineData("/images/story.jpg?x=1")]
    [InlineData(null)]
    public async Task OnlyAPictureOggioHostsIsShown(string? path)
    {
        await using var share = await new ShareSite().Start();
        var mail = await Sent(share, Storytime() with { ImagePath = path });
        Assert.Equal(Wordmark, Assert.Single(Regex.Matches(mail.Html, "(?i)src=\"([^\"]*)")).Groups[1].Value);
        Assert.DoesNotContain("“", mail.Text);
    }

    [Fact]
    public async Task HostileWordsStayWords()
    {
        await using var share = await new ShareSite().Start();
        var mail = await Sent(share, Storytime("<img src=x onerror=alert(1)> \"Tales\" & more") with { Venue = "</dd><a href='x'>here</a>" },
            "<a href=x>hello</a>\n</blockquote><h1>Boo</h1>", "O’Brien & \"Co\"");
        Assert.DoesNotMatch("<img src=x|<a href=x|<h1>Boo|<a href='", mail.Html);
        Assert.Contains("&lt;h1&gt;Boo", mail.Html);
        Assert.DoesNotMatch("[\r\n]", mail.Subject + mail.FromName + mail.Preheader + string.Concat(mail.Headers.Values));
        Assert.Contains("<h1>Boo</h1>", mail.Text);
    }

    [Fact]
    public async Task ATitleOnTwoLinesCannotAddAHeader()
    {
        await using var share = await new ShareSite().Start();
        var mail = await Sent(share, Storytime("Tales\r\nBcc: everyone@example.test") with { Venue = "Library\nUpstairs" });
        Assert.Equal("Maya shared: Tales Bcc: everyone@example.test", mail.Subject);
        Assert.Equal("Sat 19 December · 11:00 AM – 11:45 AM · Library Upstairs", mail.Preheader);
    }

    /// <summary>A name is shown to people who never asked for it, so it can't advertise an address.</summary>
    [Fact]
    public async Task ASendersNameCannotCarryAnAddress()
    {
        await using var share = await new ShareSite().Start("buy.example.test");
        var mail = await Sent(share, Storytime());
        Assert.Equal("A friend", (await share.Browser.GetFromJsonAsync<JsonElement>("/api/share/people")).GetProperty("sender").GetString());
        Assert.Equal("A friend via Oggio", mail.FromName);
        Assert.Equal("A friend shared: Animal tales storytime", mail.Subject);
        Assert.DoesNotContain("buy.example", mail.Html + mail.Text);
        Assert.Contains(ShareEvents.LinkTo(Storytime()), Links(mail.Html));
    }

    [Fact]
    public async Task OneClickStopsThatSenderAndNoOther()
    {
        await using var share = await new ShareSite().Start();
        using var omar = await share.Family(Omar, "Omar");
        var mail = await Sent(share, Storytime());
        Assert.Equal("List-Unsubscribe=One-Click", mail.Headers["List-Unsubscribe-Post"]);
        var link = new Uri(mail.Headers["List-Unsubscribe"].Trim('<', '>'));
        Assert.Contains(link.AbsoluteUri, Links(mail.Html));

        using var app = share.Site.Browser();
        using (var asked = await app.GetAsync("/api/unsubscribe" + link.Query))
        {
            // Opening it names the sender and never the address.
            Assert.Equal("""{"kind":"share","name":"Maya"}""", await asked.Content.ReadAsStringAsync());
            Assert.True(asked.Headers.CacheControl!.NoStore);
        }
        await using var db = share.Site.Database();
        Assert.False(await db.ShareStops.AnyAsync());
        for (var i = 0; i < 2; i++)
            using (var stopped = await app.PostAsync(link.PathAndQuery, new FormUrlEncodedContent([new("List-Unsubscribe", "One-Click")])))
                Assert.Equal(HttpStatusCode.OK, stopped.StatusCode);

        var row = await db.ShareStops.SingleAsync();
        Assert.Matches("^[0-9A-F]{64}$", row.AddressHash);
        Assert.NotEqual(Convert.ToHexString(SHA256.HashData("rosa@example.test"u8)), row.AddressHash);
        var id = Verification.EventId(Storytime());
        using (var refused = await share.Share(id, people: [Once("Ana", "ana@example.test"), Once("Rosa", " ROSA@example.test")]))
        {
            Assert.Equal(HttpStatusCode.Conflict, refused.StatusCode);
            var problem = await refused.Content.ReadFromJsonAsync<JsonElement>();
            Assert.Equal("Rosa doesn’t want these emails", problem.GetProperty("detail").GetString());
            Assert.Equal("ROSA@example.test", problem.GetProperty("stopped")[0].GetString());
        }
        using (var other = await share.Share(id, people: [Once("Rosa", "rosa@example.test")], browser: omar))
            Assert.Equal(HttpStatusCode.Accepted, other.StatusCode);
        // The sender sees it beside the person once the address is saved.
        await share.Person("Rosa", "rosa@example.test");
        var people = await share.Browser.GetFromJsonAsync<JsonElement>("/api/share/people");
        Assert.True(people.GetProperty("people")[0].GetProperty("stopped").GetBoolean());
        Assert.False(people.GetProperty("family")[0].GetProperty("stopped").GetBoolean());
    }

    [Fact]
    public async Task StoppingEveryoneAlsoStopsWhatIsQueued()
    {
        await using var share = await new ShareSite().Start();
        using var omar = await share.Family(Omar, "Omar");
        var mail = await Sent(share, Storytime());
        var link = new Uri(Links(mail.Html)[^1]);
        var id = Verification.EventId(Storytime());
        share.Site.Clock.Advance(TimeSpan.FromSeconds(1));
        using (var queued = await share.Share(id, people: [Once("Rosa", "rosa@example.test")], browser: omar))
            Assert.Equal(HttpStatusCode.Accepted, queued.StatusCode);

        using var app = share.Site.Browser();
        Assert.Equal("""{"kind":"share-all"}""", await app.GetStringAsync("/api" + link.PathAndQuery));
        (await app.PostAsync(link.PathAndQuery, null)).EnsureSuccessStatusCode();
        await share.Work();

        Assert.Single(share.Mail.Sent);
        Assert.Equal("skipped", (await share.Rows())[1].State);
        // It outlives the sender, and every other family is refused too.
        Assert.Equal(HttpStatusCode.NoContent, (await share.Browser.DeleteAsync("/api/account")).StatusCode);
        using var refused = await share.Share(id, people: [Once("Rosa", "rosa@example.test")], browser: omar);
        Assert.Equal(HttpStatusCode.Conflict, refused.StatusCode);
    }

    [Fact]
    public async Task AStopLinkLastsNinetyDaysAndCannotBeAltered()
    {
        await using var share = await new ShareSite().Start();
        var mail = await Sent(share, Storytime());
        var links = Links(mail.Html)[^2..].Select(x => new Uri(x).Query[3..]).ToArray();
        using var app = share.Site.Browser();
        async Task<HttpStatusCode> Ask(string token) => (await app.GetAsync("/api/unsubscribe?t=" + token)).StatusCode;
        Assert.DoesNotMatch("(?i)rosa", System.Text.Encoding.UTF8.GetString(System.Buffers.Text.Base64Url.DecodeFromChars(links[0].Split('.')[0])));
        Assert.Equal(HttpStatusCode.OK, await Ask(links[0]));
        foreach (var bad in new[] { links[0][..^1], links[0] + "A", links[0].Split('.')[0] + "." + links[1].Split('.')[1], "" })
            Assert.Equal(HttpStatusCode.NotFound, await Ask(bad));
        share.Site.Clock.Advance(TimeSpan.FromDays(90) - TimeSpan.FromMinutes(1));
        Assert.Equal(HttpStatusCode.OK, await Ask(links[0]));
        share.Site.Clock.Advance(TimeSpan.FromMinutes(2));
        Assert.Equal(HttpStatusCode.NotFound, await Ask(links[0]));
        Assert.Equal(HttpStatusCode.NotFound, (await app.PostAsync("/unsubscribe?t=" + links[0], null)).StatusCode);
    }

    [Fact]
    public async Task ALinkFromADeletedSenderHasNothingLeftToStop()
    {
        await using var share = await new ShareSite().Start();
        var mail = await Sent(share, Storytime());
        var one = new Uri(Links(mail.Html)[^2]);
        Assert.Equal(HttpStatusCode.NoContent, (await share.Browser.DeleteAsync("/api/account")).StatusCode);
        using var app = share.Site.Browser();
        Assert.Equal(HttpStatusCode.NotFound, (await app.GetAsync("/api" + one.PathAndQuery)).StatusCode);
        (await app.PostAsync(one.PathAndQuery, null)).EnsureSuccessStatusCode();
        await using var db = share.Site.Database();
        Assert.False(await db.ShareStops.AnyAsync());
    }
}
