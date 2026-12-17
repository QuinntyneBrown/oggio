// Acceptance Test
// Traces to: L2-176, L2-211, L2-212, L2-213, L2-214, L2-315
// Description: A family asks for its data once, a job builds an encrypted file of its own account and emails a single link.
using System.Buffers.Binary;
using System.Diagnostics;
using System.Net;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Hosting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Oggio.Api.Accounts;
using Oggio.Api.Email;

namespace Oggio.Tests;

public sealed class ExportTests(Xunit.Abstractions.ITestOutputHelper output)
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

    private static (AccountSite Site, Inbox Inbox) Site(bool enabled = true, LoggingTests.Capture? log = null, IStartupFilter? filter = null)
    {
        var inbox = new Inbox();
        var site = new AccountSite(log: log)
        {
            Settings = new()
            {
                ["Email:Delivery"] = "true", ["Export:Enabled"] = enabled ? "true" : "false",
                ["Email:UnsubscribeKey"] = Convert.ToBase64String(Enumerable.Repeat((byte)9, 32).ToArray()),
            },
            Configure = services =>
            {
                services.AddSingleton<IMailSender>(inbox);
                if (filter != null) services.AddSingleton(filter);
            },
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

    // Manual release check. Use an empty, isolated Mailpit as described in the export test plan.
    [Fact]
    public async Task TimedExportsReachOnlyTheirOwnersThroughLoopbackSmtp()
    {
        if (Environment.GetEnvironmentVariable("OGGIO_EXPORT_INBOX") != "1") return;
        const int total = 20;
        using var inbox = new HttpClient(new HttpClientHandler { AllowAutoRedirect = false, UseProxy = false })
        {
            BaseAddress = new Uri("http://127.0.0.1:18955"),
        };
        async Task<JsonElement> Messages() => await inbox.GetFromJsonAsync<JsonElement>("/api/v1/messages?limit=50");
        Assert.Equal(0, (await Messages()).GetProperty("total").GetInt32());

        await using var site = new AccountSite
        {
            Settings = new()
            {
                ["Email:Delivery"] = "true", ["Export:Enabled"] = "true",
                ["Email:UnsubscribeKey"] = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32)),
                ["Email:Smtp:Host"] = "127.0.0.1", ["Email:Smtp:Port"] = "18956",
                ["Email:Smtp:From"] = "test@example.test", ["Email:Smtp:Username"] = "",
            },
        };
        var owners = new Dictionary<string, HttpClient>();
        for (var i = 0; i < total; i++)
        {
            // Respect the per-minute sign-in limit before starting the stopwatch.
            if (i == 10) site.Clock.Advance(TimeSpan.FromMinutes(2));
            var address = $"export-{i}@example.test";
            owners.Add(address, await Family(site, new GooglePerson($"person-{i}", address)));
        }

        var job = site.Services.GetRequiredService<ExportJob>();
        await job.StartAsync(CancellationToken.None);
        try
        {
            var requests = new Dictionary<string, long>();
            foreach (var (address, owner) in owners)
            {
                requests[address] = Stopwatch.GetTimestamp();
                await Ask(owner, HttpStatusCode.Accepted);
            }
            var elapsed = new Dictionary<string, double>();
            using var limit = new CancellationTokenSource(TimeSpan.FromSeconds(100));
            JsonElement batch;
            do
            {
                await Task.Delay(250, limit.Token);
                batch = await Messages();
                foreach (var mail in batch.GetProperty("messages").EnumerateArray())
                {
                    var address = Assert.Single(mail.GetProperty("To").EnumerateArray()).GetProperty("Address").GetString()!;
                    elapsed.TryAdd(address, Stopwatch.GetElapsedTime(requests[address]).TotalSeconds);
                }
            } while (elapsed.Count < total);
            Assert.Equal(total, batch.GetProperty("total").GetInt32());
            var times = elapsed.Values.Order().ToArray();
            output.WriteLine($"Request to SMTP inbox, {total} owners: p95 {times[18]:F2} s, maximum {times[^1]:F2} s");
            Assert.True(times[18] < 600 && times[^1] < 3600);

            var checkedOwners = 0;
            foreach (var item in batch.GetProperty("messages").EnumerateArray())
            {
                // All clients share one address. Start a fresh window after 20 download attempts.
                if (checkedOwners++ == 10) site.Clock.Advance(TimeSpan.FromMinutes(2));
                var id = item.GetProperty("ID").GetString();
                var mail = await inbox.GetFromJsonAsync<JsonElement>("/api/v1/message/" + id);
                var address = Assert.Single(mail.GetProperty("To").EnumerateArray()).GetProperty("Address").GetString()!;
                Assert.Equal("Oggio", mail.GetProperty("From").GetProperty("Name").GetString());
                Assert.Equal("account@oggio.ca", mail.GetProperty("From").GetProperty("Address").GetString());
                Assert.Equal("Your Oggio data is ready", mail.GetProperty("Subject").GetString());
                var match = Regex.Match(mail.GetProperty("Text").GetString()!, @"https://oggio\.ca/account/export#t=([A-Za-z0-9_-]{43})\b");
                Assert.True(match.Success);
                var html = WebUtility.HtmlDecode(mail.GetProperty("HTML").GetString()!);
                var plain = mail.GetProperty("Text").GetString()!;
                foreach (var copy in new[]
                {
                    "Your file is ready, Maya.",
                    "It has everything you’ve told us, the plans you’ve added and the picks we’ve made, in one file.",
                    $"The link works once, for 7 days, and only when you’re signed in to Oggio as {address}. " +
                        "Didn’t ask for this? Ignore this email. Nothing was shared.",
                })
                {
                    Assert.True(plain.Contains(copy, StringComparison.Ordinal));
                    Assert.True(html.Contains(copy, StringComparison.Ordinal));
                }
                Assert.Matches($"href=\"{Regex.Escape(match.Value)}\"[^>]*>Get my file</a>", html);
                Assert.Equal(1, Regex.Count(html, "#t="));
                // The wordmark, the button and My Account. The only pictures are the wordmark's, the same for everyone.
                Assert.Equal(["https://oggio.ca", match.Value, "https://oggio.ca/account"],
                    Regex.Matches(html, "href=\"([^\"]*)").Select(x => x.Groups[1].Value));
                Assert.Equal(["https://oggio.ca/mail/logo.png", "https://oggio.ca/mail/logo-dark.png"],
                    Regex.Matches(html, "(?i)src=\"([^\"]*)").Select(x => x.Groups[1].Value));
                var raw = await inbox.GetStringAsync($"/api/v1/message/{id}/raw");
                Assert.False(raw.Contains("List-Unsubscribe", StringComparison.OrdinalIgnoreCase));
                Assert.False(html.Contains("unsubscribe", StringComparison.OrdinalIgnoreCase));
                Assert.False(plain.Contains("unsubscribe", StringComparison.OrdinalIgnoreCase));
                Assert.False(mail.GetRawText().Contains("sitterBookings", StringComparison.Ordinal));
                var token = match.Groups[1].Value;
                // Fetching the details on page load must leave the file available.
                using var info = await owners[address].PostAsJsonAsync(Path + "/details", new { token });
                Assert.Equal(HttpStatusCode.OK, info.StatusCode);
                using var download = await Download(owners[address], token);
                Assert.Equal(HttpStatusCode.OK, download.StatusCode);
                await using var json = new System.IO.Compression.GZipStream(await download.Content.ReadAsStreamAsync(),
                    System.IO.Compression.CompressionMode.Decompress);
                using var file = await JsonDocument.ParseAsync(json);
                Assert.Equal(address, file.RootElement.GetProperty("account").GetProperty("email").GetString());
                using var replay = await Download(owners[address], token);
                Assert.Equal(HttpStatusCode.NotFound, replay.StatusCode);
            }
        }
        finally
        {
            await job.StopAsync(CancellationToken.None);
            foreach (var owner in owners.Values) owner.Dispose();
        }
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
    public async Task PersonalisationIsExportedOnlyForItsOwnerAndDeletedWithItsHouseholdOrAccount()
    {
        await using var family = await new MorningEmailTests.Morning(new() { ["Export:Enabled"] = "true" }).Start();
        await family.Listings("Family swim");
        var site = family.Site;
        site.Clock.Set(MorningEmailTests.At(18, 8, 0));
        var maya = family.Browser;
        using var omar = await Family(site, Omar, "Omar");
        const string url = "/api/personalisation";
        var today = await maya.GetFromJsonAsync<JsonElement>("/api/today");
        var eventId = today.GetProperty("picks")[0].GetProperty("id").GetString();
        (await maya.PutAsJsonAsync(url, new { mode = "only", only = new[] { "swimming" }, priceMax = 5 })).EnsureSuccessStatusCode();
        (await maya.PostAsJsonAsync(url + "/not-interested", new { eventId, reason = "organiser" })).EnsureSuccessStatusCode();
        Assert.DoesNotContain("Family swim", await omar.GetStringAsync(url));
        await Ask(maya, HttpStatusCode.Accepted);
        await Ask(omar, HttpStatusCode.Accepted);
        await Work(site);

        var email = (await maya.GetFromJsonAsync<JsonElement>("/api/account")).GetProperty("email").GetString()!;
        var (_, text) = await Stored(site, email);
        using var file = JsonDocument.Parse(text);
        var section = file.RootElement.GetProperty("personalisation");
        Assert.Equal("only", section.GetProperty("mode").GetString());
        Assert.Equal("swimming", section.GetProperty("only")[0].GetString());
        Assert.Equal(5, section.GetProperty("priceMaxDollars").GetInt32());
        Assert.Equal("Toronto recreation", section.GetProperty("mutedOrganisers")[0].GetString());
        var hidden = Assert.Single(section.GetProperty("notInterested").EnumerateArray());
        Assert.Equal("Family swim", hidden.GetProperty("title").GetString());
        Assert.Equal("Not Toronto recreation", hidden.GetProperty("reason").GetString());
        Assert.Equal(site.Clock.GetUtcNow(), hidden.GetProperty("on").GetDateTimeOffset());
        Assert.DoesNotContain("Family swim", (await Stored(site, Omar.Email)).Text);

        (await maya.DeleteAsync("/api/household")).EnsureSuccessStatusCode();
        Assert.Equal(HttpStatusCode.Unauthorized, (await maya.GetAsync(url)).StatusCode);
        (await omar.PutAsJsonAsync(url, new { mode = "only", only = new[] { "films" } })).EnsureSuccessStatusCode();
        await using var db = site.Database();
        Assert.Equal(1, await db.Families.CountAsync());
        (await omar.DeleteAsync("/api/account")).EnsureSuccessStatusCode();
        Assert.Equal(0, await db.Families.CountAsync());
        Assert.Equal(HttpStatusCode.Unauthorized, (await omar.GetAsync(url)).StatusCode);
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
            "picks", "contacts", "preferences", "personalisation", "devices"], file.EnumerateObject().Select(x => x.Name));
        Assert.Equal(2, file.GetProperty("version").GetInt32());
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

        foreach (var key in new[] { "plans", "saved", "sitterBookings", "picks", "contacts" })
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
    public async Task ExportAuditTiesTheRequestToTheDeliveryWithoutLoggingPrivateData()
    {
        using var log = new LoggingTests.Capture();
        var (site, inbox) = Site(log: log);
        await using var __ = site;
        using var maya = await Family(site, Maya);
        log.Records.Clear();
        var token = await Emailed(site, inbox, maya);
        using var response = await Download(maya, token);
        response.EnsureSuccessStatusCode();

        var records = log.Records.Where(r => r.Text.StartsWith("Export ", StringComparison.Ordinal)).ToList();
        Assert.Equal(3, records.Count);
        var actor = Assert.IsType<string>(records[0].Fields["Account"]);
        Assert.Matches("^[0-9A-F]{16}$", actor);
        Assert.All(records, r =>
        {
            Assert.Equal(actor, r.Fields["Account"]);
            Assert.Equal(["Account", "Result", "Size"], r.Fields.Keys.Order());
            Assert.Null(r.Exception);
        });
        Assert.Equal("queued", records[0].Fields["Result"]);
        Assert.Equal(0, records[0].Fields["Size"]);
        Assert.Equal("sent", records[1].Fields["Result"]);
        Assert.True(Assert.IsType<int>(records[1].Fields["Size"]) > 0);
        Assert.Equal(records[1].Fields["Size"], records[2].Fields["Size"]);
        Assert.Equal("sent", records[2].Fields["Result"]);
        var captured = JsonSerializer.Serialize(log.Records);
        foreach (var secret in new[] { "Maya", "maya@example.test", "export-maya", "sitterBookings", token })
            Assert.DoesNotContain(secret, captured);
    }

    // Outside response compression, the last four bytes of gzip are the original file size.
    private sealed class CutLastByte : MemoryStream, IStartupFilter
    {
        public int Size { get; set; }
        public bool Interrupted { get; private set; }

        public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next) => app =>
        {
            app.Use(async (context, run) =>
            {
                if (context.Request.Path != Path + "/download" || Interrupted)
                {
                    await run();
                    return;
                }
                var original = context.Response.Body;
                context.Response.Body = this;
                try { await run(); }
                finally { context.Response.Body = original; }
            });
            next(app);
        };

        public override ValueTask WriteAsync(ReadOnlyMemory<byte> bytes, CancellationToken token = default)
        {
            if (bytes.Length >= 4 && BinaryPrimitives.ReadInt32LittleEndian(bytes.Span[^4..]) == Size)
            {
                Write(bytes.Span[..^1]);
                Interrupted = true;
                throw new IOException("Connection closed during gzip trailer");
            }
            return base.WriteAsync(bytes, token);
        }
    }

    [Fact]
    public async Task CuttingTheCompressedTransferBeforeItsLastByteAllowsOneRetry()
    {
        using var cut = new CutLastByte();
        var (site, inbox) = Site(filter: cut);
        await using var __ = site;
        using var maya = await Family(site, Maya);
        var token = await Emailed(site, inbox, maya);
        await using var db = site.Database();
        cut.Size = (await db.Exports.AsNoTracking().SingleAsync()).Size;
        Assert.True(cut.Size > 0);
        await Assert.ThrowsAnyAsync<IOException>(() => Download(maya, token));
        Assert.True(cut.Interrupted);
        Assert.True(cut.Length > 10);
        var waiting = await db.Exports.AsNoTracking().SingleAsync();
        Assert.Equal("ready", waiting.Status);
        Assert.Null(waiting.NextAttemptAt);
        Assert.NotNull(waiting.File);
        Assert.NotNull(waiting.TokenHash);
        using var retry = await Download(maya, token);
        Assert.Equal(HttpStatusCode.OK, retry.StatusCode);
        using var replay = await Download(maya, token);
        Assert.Equal(HttpStatusCode.NotFound, replay.StatusCode);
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
