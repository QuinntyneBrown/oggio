// Acceptance Test
// Traces to: L2-187, L2-192
// Description: Email choices are saved to the signed-in account alone, and a signed link turns one kind of email off without a session.
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Oggio.Api.Accounts;
using Oggio.Api.Email;

namespace Oggio.Tests;

public class EmailPreferencesTests
{
    private const string Path = "/api/account/preferences";
    private static readonly GooglePerson Maya = new("prefs-maya", "maya.rossi@example.test");
    private static readonly GooglePerson Omar = new("prefs-omar", "omar.haddad@example.test");

    private sealed class NoMail : IMailSender
    {
        public Task Send(Mail mail, CancellationToken token) => Task.CompletedTask;
    }

    private static AccountSite Site(bool delivery = true) => new()
    {
        Configure = services => services.AddSingleton<IMailSender>(new NoMail()),
        Settings = new()
        {
            ["Email:Delivery"] = delivery ? "true" : "false",
            ["Email:UnsubscribeKey"] = Convert.ToBase64String(Enumerable.Repeat((byte)7, 32).ToArray()),
        },
    };

    private static async Task<HttpClient> SignedUp(AccountSite site, GooglePerson person)
    {
        var browser = site.Browser();
        await site.SignIn(browser, person, "sign-up");
        return browser;
    }

    private static Task<HttpResponseMessage> Change(HttpClient browser, string json) =>
        browser.PatchAsync(Path, new StringContent(json, System.Text.Encoding.UTF8, "application/json"));

    private static async Task<(bool Available, bool Email, string Time, bool Week)> Read(HttpClient browser)
    {
        var p = await browser.GetFromJsonAsync<JsonElement>(Path);
        var delivery = await browser.GetFromJsonAsync<JsonElement>("/api/account/delivery");
        Assert.Equal(["emailPick", "emailTime", "weeklyLookAhead"], p.EnumerateObject().Select(x => x.Name));
        return (delivery.GetProperty("email").GetBoolean(), p.GetProperty("emailPick").GetBoolean(),
            p.GetProperty("emailTime").GetString()!, p.GetProperty("weeklyLookAhead").GetBoolean());
    }

    private static async Task<string> Token(AccountSite site, GooglePerson person, string kind)
    {
        await using var db = site.Database();
        var account = db.Accounts.Single(x => x.Subject == person.Subject).Id;
        return site.Services.GetRequiredService<UnsubscribeTokens>().Issue(account, kind);
    }

    [Fact]
    public async Task ANewAccountHasEveryEmailOffAndEachChangeIsSavedOnItsOwn()
    {
        await using var site = Site();
        using var maya = await SignedUp(site, Maya);
        using var omar = await SignedUp(site, Omar);
        Assert.Equal((true, false, "07:00", false), await Read(maya));

        Assert.Equal(HttpStatusCode.NoContent, (await Change(maya, """{"emailPick":true}""")).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await Change(maya, """{"emailTime":"08:00"}""")).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await Change(maya, """{"weeklyLookAhead":true}""")).StatusCode);

        Assert.Equal((true, true, "08:00", true), await Read(maya));
        Assert.Equal((true, false, "07:00", false), await Read(omar));
    }

    [Theory]
    [InlineData("""{"emailTime":"08:15"}""")]
    [InlineData("""{"emailPick":"yes"}""")]
    [InlineData("""{"emailPick":true,"email":"someone@example.test"}""")]
    [InlineData("""{}""")]
    [InlineData("""[]""")]
    public async Task ARefusedChangeSavesNothing(string body)
    {
        await using var site = Site();
        using var maya = await SignedUp(site, Maya);

        Assert.Equal(HttpStatusCode.BadRequest, (await Change(maya, body)).StatusCode);

        Assert.Equal((true, false, "07:00", false), await Read(maya));
    }

    [Fact]
    public async Task ASignedOutBrowserCannotReadOrChangeChoices()
    {
        await using var site = Site();
        using var visitor = site.Browser();

        Assert.Equal(HttpStatusCode.Unauthorized, (await visitor.GetAsync(Path)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await Change(visitor, """{"emailPick":true}""")).StatusCode);
    }

    [Fact]
    public async Task NothingIsOfferedUntilEmailIsDelivered()
    {
        await using var site = Site(delivery: false);
        using var maya = await SignedUp(site, Maya);

        Assert.Equal((false, false, "07:00", false), await Read(maya));
    }

    [Theory]
    [InlineData("morning")]
    [InlineData("sunday")]
    public async Task OneClickTurnsOffOnlyThatKindAndMayBeSentTwice(string kind)
    {
        await using var site = Site();
        using var maya = await SignedUp(site, Maya);
        await Change(maya, """{"emailPick":true}""");
        await Change(maya, """{"weeklyLookAhead":true}""");
        var token = await Token(site, Maya, kind);
        using var mail = site.Browser();

        for (var i = 0; i < 2; i++)
        {
            using var response = await mail.PostAsync("/unsubscribe?t=" + token,
                new FormUrlEncodedContent([new("List-Unsubscribe", "One-Click")]));
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            Assert.Null(response.Headers.Location);
        }

        var saved = await Read(maya);
        Assert.Equal((kind != "morning", kind != "sunday"), (saved.Email, saved.Week));
    }

    [Fact]
    public async Task OpeningTheLinkChangesNothingAndNamesTheAddress()
    {
        await using var site = Site();
        using var maya = await SignedUp(site, Maya);
        await Change(maya, """{"emailPick":true}""");
        var token = await Token(site, Maya, "morning");
        using var scanner = site.Browser();

        using var page = await scanner.GetAsync("/unsubscribe?t=" + token);
        using var details = await scanner.GetAsync("/api/unsubscribe?t=" + token);

        Assert.Equal(HttpStatusCode.OK, page.StatusCode);
        Assert.True(page.Headers.CacheControl!.NoStore);
        Assert.Equal("no-referrer", page.Headers.GetValues("Referrer-Policy").Single());
        var body = await details.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("morning", body.GetProperty("kind").GetString());
        Assert.Equal(Maya.Email, body.GetProperty("email").GetString());
        Assert.True((await Read(maya)).Email);
    }

    [Fact]
    public async Task AnExpiredOrAlteredLinkSaysNothingAboutTheAccount()
    {
        await using var site = Site();
        using var maya = await SignedUp(site, Maya);
        await Change(maya, """{"emailPick":true}""");
        var token = await Token(site, Maya, "morning");
        using var visitor = site.Browser();
        var altered = token[..^1] + (token[^1] == 'A' ? 'B' : 'A');

        foreach (var bad in new[] { altered, "", "nonsense", token + "x" })
        {
            Assert.Equal(HttpStatusCode.NotFound, (await visitor.GetAsync("/api/unsubscribe?t=" + bad)).StatusCode);
            Assert.Equal(HttpStatusCode.NotFound, (await visitor.PostAsync("/unsubscribe?t=" + bad, null)).StatusCode);
        }
        Assert.True((await Read(maya)).Email);

        site.Clock.Advance(TimeSpan.FromDays(90) - TimeSpan.FromSeconds(1));
        Assert.Equal(HttpStatusCode.OK, (await visitor.GetAsync("/api/unsubscribe?t=" + token)).StatusCode);
        site.Clock.Advance(TimeSpan.FromSeconds(1));
        Assert.Equal(HttpStatusCode.NotFound, (await visitor.GetAsync("/api/unsubscribe?t=" + token)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await visitor.PostAsync("/unsubscribe?t=" + token, null)).StatusCode);
    }

    [Fact]
    public async Task AnOldLinkStillWorksAfterTheSwitchWasTurnedOnAgain()
    {
        await using var site = Site();
        using var maya = await SignedUp(site, Maya);
        await Change(maya, """{"emailPick":true}""");
        var token = await Token(site, Maya, "morning");
        await Change(maya, """{"emailPick":false}""");
        await Change(maya, """{"emailPick":true}""");
        using var mail = site.Browser();

        Assert.Equal(HttpStatusCode.OK, (await mail.PostAsync("/unsubscribe?t=" + token, null)).StatusCode);

        Assert.False((await Read(maya)).Email);
    }
}
