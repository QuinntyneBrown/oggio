// Acceptance Test
// Traces to: L2-176, L2-212, L2-213, L2-214
// Description: A family asks for its data once, a job builds an encrypted file of its own account and emails a single link.
using System.Net;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Oggio.Api.Accounts;
using Oggio.Api.Email;

namespace Oggio.Tests;

public sealed class ExportTests
{
    private const string Path = "/api/account/export";
    private static readonly GooglePerson Maya = new("export-maya", "maya@example.test");
    private static readonly GooglePerson Omar = new("export-omar", "omar@example.test", "Omar Haddad");

    private sealed class Inbox : IMailSender
    {
        public List<Mail> Sent { get; } = [];
        public bool Broken { get; set; }
        public Task Send(Mail mail, CancellationToken token)
        {
            if (Broken) throw new TransientMailException();
            Sent.Add(mail);
            return Task.CompletedTask;
        }
    }

    private static (AccountSite Site, Inbox Inbox) Site(bool enabled = true)
    {
        var inbox = new Inbox();
        var site = new AccountSite
        {
            Settings = new()
            {
                ["Email:Delivery"] = "true", ["Export:Enabled"] = enabled ? "true" : "false",
                ["Email:UnsubscribeKey"] = Convert.ToBase64String(Enumerable.Repeat((byte)9, 32).ToArray()),
            },
            Configure = services => services.AddSingleton<IMailSender>(inbox),
        };
        return (site, inbox);
    }

    private static async Task<HttpClient> Family(AccountSite site, GooglePerson person, string? name = null)
    {
        var browser = site.Browser(agent: "Mozilla/5.0 (iPhone; CPU iPhone OS 18_0) Version/18.0 Safari/604.1");
        await site.SignIn(browser, person, "sign-up");
        if (name == null) return browser;
        (await browser.PostAsync("/api/household", null)).EnsureSuccessStatusCode();
        foreach (var (key, answer) in new (string, object)[]
        {
            ("about", new { name, home = "kids" }),
            ("children", new { children = new[] { new { name = name + "kid", age = 7, interests = new[] { "Swimming" } } } }),
            ("faith", new { faith = (string?)null }),
            ("location", new { place = "Toronto" }),
            ("driving", new { cars = 1, minutes = 30 }),
            ("commitments", new { }),
        })
        {
            using var saved = await browser.PutAsJsonAsync("/api/steps/" + key, answer);
            Assert.True(saved.IsSuccessStatusCode, key + ": " + await saved.Content.ReadAsStringAsync());
        }
        (await browser.PostAsJsonAsync("/api/commitments",
            new { name = name + " swim", day = "Monday", start = "17:00", end = "18:00", who = "Everyone", where = "" })).EnsureSuccessStatusCode();
        return browser;
    }

    private static async Task<JsonElement> Ask(HttpClient browser, HttpStatusCode expected)
    {
        using var response = await browser.PostAsync(Path, null);
        Assert.Equal(expected, response.StatusCode);
        return await response.Content.ReadFromJsonAsync<JsonElement>();
    }

    private static async Task Work(AccountSite site)
    {
        await site.Services.GetRequiredService<ExportJob>().Run(CancellationToken.None);
    }

    /// <summary>The stored file, opened the way only this server can.</summary>
    private static async Task<(string Name, string Text)> Stored(AccountSite site, string email)
    {
        await using var db = site.Database();
        var row = await (from export in db.Exports join account in db.Accounts on export.AccountId equals account.Id
                         where account.Email == email select export).SingleAsync();
        var bytes = site.Services.GetRequiredService<ExportSeal>().Open(row.File!);
        // L2-220: the keys in the database are not enough to open it.
        Assert.ThrowsAny<CryptographicException>(() => site.Services.GetRequiredService<IDataProtectionProvider>()
            .CreateProtector("Oggio.Export").Unprotect(row.File!));
        return (row.FileName!, Encoding.UTF8.GetString(bytes));
    }

    [Fact]
    public async Task AskingQueuesOneExportAndTheAccountSaysItIsPending()
    {
        var (site, _) = Site();
        await using var __ = site;
        using var maya = await Family(site, Maya);

        var before = await maya.GetFromJsonAsync<JsonElement>("/api/account");
        Assert.Equal("none", before.GetProperty("export").GetProperty("status").GetString());
        var asked = await Ask(maya, HttpStatusCode.Accepted);
        var again = await Ask(maya, HttpStatusCode.OK);

        Assert.Equal("pending", asked.GetProperty("status").GetString());
        Assert.Equal(site.Clock.GetUtcNow(), asked.GetProperty("requestedAt").GetDateTimeOffset());
        Assert.True(again.GetProperty("alreadyPending").GetBoolean());
        var account = await maya.GetFromJsonAsync<JsonElement>("/api/account");
        Assert.Equal("pending", account.GetProperty("export").GetProperty("status").GetString());
        await using var db = site.Database();
        Assert.Equal(1, await db.Exports.CountAsync());
    }

    [Fact]
    public async Task WithExportOffTheAccountIsAsItWasAndNothingCanBeAsked()
    {
        var (site, _) = Site(enabled: false);
        await using var __ = site;
        using var maya = await Family(site, Maya);

        var account = await maya.GetFromJsonAsync<JsonElement>("/api/account");

        Assert.False(account.TryGetProperty("export", out _));
        Assert.Equal(HttpStatusCode.NotFound, (await maya.PostAsync(Path, null)).StatusCode);
    }

    [Fact]
    public async Task OnlyASignedInRequestWithNoBodyIsTaken()
    {
        var (site, _) = Site();
        await using var __ = site;
        using var stranger = site.Browser();
        using var maya = await Family(site, Maya);

        Assert.Equal(HttpStatusCode.Unauthorized, (await stranger.PostAsync(Path, null)).StatusCode);
        Assert.Equal(HttpStatusCode.RequestEntityTooLarge,
            (await maya.PostAsJsonAsync(Path, new { account = "other" })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await maya.PostAsync(Path + "?account=1", null)).StatusCode);
    }

    [Fact]
    public async Task TheJobEmailsOneLinkToTheGoogleAddressAndKeepsOnlyItsHash()
    {
        var (site, inbox) = Site();
        await using var __ = site;
        using var maya = await Family(site, Maya, "Maya");
        await Ask(maya, HttpStatusCode.Accepted);

        await Work(site);
        await Work(site);

        var mail = Assert.Single(inbox.Sent);
        Assert.Equal("maya@example.test", mail.To);
        Assert.Equal("account@oggio.ca", mail.From);
        Assert.Equal("Your Oggio data is ready", mail.Subject);
        Assert.Empty(mail.Headers);
        Assert.Contains("Your file is ready, Maya.", mail.Text);
        Assert.Contains("when you’re signed in to Oggio as maya@example.test", mail.Text);
        var token = Regex.Match(mail.Text, @"https://oggio\.ca/account/export#t=([A-Za-z0-9_-]{43})\b").Groups[1].Value;
        Assert.NotEmpty(token);
        Assert.DoesNotContain("Swimming", mail.Html);
        await using var db = site.Database();
        var row = await db.Exports.SingleAsync();
        Assert.Equal("ready", row.Status);
        Assert.Equal(Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token))), row.TokenHash);
        var stored = Encoding.UTF8.GetString(await site.StoredBytes());
        Assert.DoesNotContain(token, stored);
        Assert.DoesNotContain("\"sitterBookings\"", stored);
        // A file that has been sent reads as none: the email is the record.
        var account = await maya.GetFromJsonAsync<JsonElement>("/api/account");
        Assert.Equal("none", account.GetProperty("export").GetProperty("status").GetString());
        Assert.Equal("ready", (await Ask(maya, HttpStatusCode.OK)).GetProperty("status").GetString());
    }

    [Fact]
    public async Task TheFileHoldsEveryKeyOfOneAccountAndNothingSecretOrAnothers()
    {
        var (site, _) = Site();
        await using var __ = site;
        using var maya = await Family(site, Maya, "Maya");
        using var omar = await Family(site, Omar, "Omar");
        await Ask(maya, HttpStatusCode.Accepted);
        await Ask(omar, HttpStatusCode.Accepted);
        await Work(site);

        var (name, text) = await Stored(site, Maya.Email);
        var file = JsonDocument.Parse(text).RootElement;

        Assert.Equal("oggio-data-2026-12-18.json", name);
        Assert.StartsWith("{\n  \"about\":", text.ReplaceLineEndings("\n"));
        Assert.Equal(["about", "version", "exportedAt", "account", "household", "plans", "saved", "sitterBookings",
            "picks", "preferences", "devices"], file.EnumerateObject().Select(x => x.Name));
        Assert.Equal(1, file.GetProperty("version").GetInt32());
        Assert.Equal(["name", "email", "createdAt", "photo"],
            file.GetProperty("account").EnumerateObject().Select(x => x.Name));
        Assert.Contains("Mayakid", text);
        Assert.Contains("Swimming", text);
        Assert.Equal("Maya swim", file.GetProperty("plans")[0].GetProperty("title").GetString());
        Assert.Equal(0, file.GetProperty("picks").GetArrayLength());
        Assert.Equal("Safari on iPhone", file.GetProperty("devices")[0].GetProperty("name").GetString());
        Assert.Equal("07:00", file.GetProperty("preferences").GetProperty("emailTime").GetString());
        foreach (var other in new[] { "Omar", Omar.Email, Maya.Subject, Omar.Subject })
            Assert.DoesNotContain(other, text);
        await using var db = site.Database();
        foreach (var secret in db.AccountSessions.Select(x => x.Id).ToList())
            Assert.DoesNotContain(secret, text);
        Assert.DoesNotContain("iPhone OS", text);
    }

    [Fact]
    public async Task AFamilyWithNoHouseholdGetsEveryKeyWithEmptyLists()
    {
        var (site, _) = Site();
        await using var __ = site;
        using var maya = await Family(site, Maya);
        await Ask(maya, HttpStatusCode.Accepted);
        await Work(site);

        var file = JsonDocument.Parse((await Stored(site, Maya.Email)).Text).RootElement;

        foreach (var key in new[] { "plans", "saved", "sitterBookings", "picks" })
            Assert.Equal(0, file.GetProperty(key).GetArrayLength());
    }

    [Fact]
    public async Task AFailingSendIsTriedThreeTimesThenMarkedFailedWithNoFile()
    {
        var (site, inbox) = Site();
        await using var __ = site;
        using var maya = await Family(site, Maya);
        inbox.Broken = true;
        await Ask(maya, HttpStatusCode.Accepted);
        var start = site.Clock.GetUtcNow();

        var tries = new List<TimeSpan>();
        for (var minute = 0; minute <= 45; minute++)
        {
            site.Clock.Set(start.AddMinutes(minute));
            await using var db = site.Database();
            var before = (await db.Exports.AsNoTracking().SingleAsync()).Attempts;
            await Work(site);
            if ((await db.Exports.AsNoTracking().SingleAsync()).Attempts > before) tries.Add(TimeSpan.FromMinutes(minute));
        }

        Assert.Equal([TimeSpan.Zero, TimeSpan.FromMinutes(5), TimeSpan.FromMinutes(20)], tries);
        await using var after = site.Database();
        var row = await after.Exports.SingleAsync();
        Assert.Equal("failed", row.Status);
        Assert.Null(row.File);
        Assert.Null(row.TokenHash);
        var account = await maya.GetFromJsonAsync<JsonElement>("/api/account");
        Assert.Equal("failed", account.GetProperty("export").GetProperty("status").GetString());
        // It may be asked for again at once.
        inbox.Broken = false;
        await Ask(maya, HttpStatusCode.Accepted);
    }

    [Fact]
    public async Task AFileOverTheLimitIsNeverSent()
    {
        var (site, inbox) = Site();
        site.Settings["Export:MaxBytes"] = "100";
        await using var __ = site;
        using var maya = await Family(site, Maya);
        await Ask(maya, HttpStatusCode.Accepted);

        await Work(site);

        Assert.Empty(inbox.Sent);
        await using var db = site.Database();
        Assert.Null((await db.Exports.SingleAsync()).File);
    }

    [Fact]
    public async Task AFourthRequestInADayIsRefusedAndAFileGoesAfterSevenDays()
    {
        var (site, inbox) = Site();
        await using var __ = site;
        using var maya = await Family(site, Maya);
        var start = site.Clock.GetUtcNow();
        for (var i = 0; i < 3; i++)
        {
            await Ask(maya, HttpStatusCode.Accepted);
            await Work(site);
            await using var sent = site.Database();
            await sent.Exports.ExecuteUpdateAsync(set => set.SetProperty(x => x.Status, "used"));
        }

        using var refused = await maya.PostAsync(Path, null);
        Assert.Equal(HttpStatusCode.TooManyRequests, refused.StatusCode);
        Assert.Equal(TimeSpan.FromHours(24), refused.Headers.RetryAfter!.Delta);

        site.Clock.Set(start.AddHours(25));
        await Ask(maya, HttpStatusCode.Accepted);
        await Work(site);
        Assert.Equal(4, inbox.Sent.Count);
        site.Clock.Set(start.AddHours(25).AddDays(7));
        await Work(site);
        await using var db = site.Database();
        var expired = await db.Exports.SingleAsync(x => x.Status == "expired");
        Assert.Null(expired.File);
        Assert.Null(expired.TokenHash);
        site.Clock.Set(start.AddDays(45));
        await Work(site);
        Assert.Equal(0, await db.Exports.CountAsync());
    }

    private static async Task<string> Emailed(AccountSite site, Inbox inbox, HttpClient browser)
    {
        await Ask(browser, HttpStatusCode.Accepted);
        await Work(site);
        return Regex.Match(inbox.Sent[^1].Text, "#t=([A-Za-z0-9_-]{43})").Groups[1].Value;
    }

    private static Task<HttpResponseMessage> Download(HttpClient browser, string token)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, Path + "/download") { Content = JsonContent.Create(new { token }) };
        request.Headers.AcceptEncoding.ParseAdd("gzip");
        return browser.SendAsync(request);
    }

    [Fact]
    public async Task TheOwnerDownloadsTheFileOnceAndItIsThenDeleted()
    {
        var (site, inbox) = Site();
        await using var __ = site;
        using var maya = await Family(site, Maya);
        var token = await Emailed(site, inbox, maya);

        // Looking at the page costs nothing, however often a scanner or the family does it.
        for (var i = 0; i < 2; i++)
        {
            using var details = await maya.PostAsJsonAsync(Path + "/details", new { token });
            Assert.True((await details.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("size").GetInt32() > 0);
        }
        using var file = await Download(maya, token);

        Assert.Equal(HttpStatusCode.OK, file.StatusCode);
        Assert.Equal("application/json", file.Content.Headers.ContentType!.MediaType);
        Assert.Equal("attachment", file.Content.Headers.ContentDisposition!.DispositionType);
        Assert.Equal("oggio-data-2026-12-18.json", file.Content.Headers.ContentDisposition.FileName!.Trim('"'));
        Assert.True(file.Headers.CacheControl!.NoStore);
        Assert.Contains(file.Content.Headers.ContentEncoding, x => x is "gzip" or "br");
        Assert.Equal("nosniff", Assert.Single(file.Headers.GetValues("X-Content-Type-Options")));
        Assert.Equal("no-referrer", Assert.Single(file.Headers.GetValues("Referrer-Policy")));
        await using var unzipped = new System.IO.Compression.GZipStream(await file.Content.ReadAsStreamAsync(),
            System.IO.Compression.CompressionMode.Decompress);
        Assert.StartsWith("{", await new StreamReader(unzipped).ReadToEndAsync());
        using var again = await Download(maya, token);
        Assert.Equal(HttpStatusCode.NotFound, again.StatusCode);
        await using var db = site.Database();
        var row = await db.Exports.SingleAsync();
        Assert.Equal("used", row.Status);
        Assert.Null(row.File);
        Assert.Null(row.TokenHash);
    }

    [Fact]
    public async Task AnotherAccountsAnUnknownAndAnExpiredLinkAreRefusedAlike()
    {
        var (site, inbox) = Site();
        await using var __ = site;
        using var maya = await Family(site, Maya);
        using var omar = await Family(site, Omar);
        using var stranger = site.Browser();
        var token = await Emailed(site, inbox, maya);

        var refused = new List<(HttpStatusCode, string)>();
        async Task Refused(HttpClient browser, string link)
        {
            using var answer = await Download(browser, link);
            var body = await answer.Content.ReadFromJsonAsync<JsonElement>();
            refused.Add((answer.StatusCode, body.GetProperty("title").GetString()!));
        }
        await Refused(omar, token);
        await Refused(maya, new string('a', 43));
        await Refused(maya, "");
        Assert.Equal(HttpStatusCode.Unauthorized, (await Download(stranger, token)).StatusCode);
        // Neither attempt used it up.
        using (var details = await maya.PostAsJsonAsync(Path + "/details", new { token }))
            Assert.Equal(HttpStatusCode.OK, details.StatusCode);
        site.Clock.Set(site.Clock.GetUtcNow().AddDays(7));
        await site.SignIn(maya, Maya);
        await Refused(maya, token);

        Assert.All(refused, answer => Assert.Equal((HttpStatusCode.NotFound, "Not Found"), answer));
    }

    [Fact]
    public async Task TwoPressesAtOnceGiveOneFile()
    {
        var (site, inbox) = Site();
        await using var __ = site;
        using var maya = await Family(site, Maya);
        var token = await Emailed(site, inbox, maya);

        var answers = await Task.WhenAll(Download(maya, token), Download(maya, token));

        Assert.Single(answers, answer => answer.StatusCode == HttpStatusCode.OK);
        Assert.Single(answers, answer => answer.StatusCode == HttpStatusCode.NotFound);
    }
}
