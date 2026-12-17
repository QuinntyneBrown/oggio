// Acceptance Test
// Traces to: L2-183, L2-184, L2-186, L2-187, L2-189, L2-190, L2-192, L2-289, L2-290
// Description: An email handed to an SMTP relay arrives with both parts and its own one-click unsubscribe link, and that link stops a queued email of that kind alone.
using System.Net;
using System.Net.Http.Json;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Oggio.Api.Email;
using static Oggio.Tests.MorningEmailTests;

namespace Oggio.Tests;

public class MailDeliveryTests
{
    /// <summary>A relay on this machine that keeps what it is handed. Nothing leaves the test.</summary>
    private sealed class Inbox : IDisposable
    {
        private readonly TcpListener listener = new(IPAddress.Loopback, 0);
        private readonly CancellationTokenSource stop = new();
        public List<(string From, string To, string Message)> Delivered { get; } = [];
        /// <summary>Replies given to the next senders in place of accepting them, such as "451 Busy".</summary>
        public Queue<string> Refusals { get; } = new();
        public int Port => ((IPEndPoint)listener.LocalEndpoint).Port;

        public Queue<string> Greetings { get; } = new();
        public bool LoseAcknowledgement { get; init; }

        public Inbox()
        {
            listener.Start();
            _ = Accept();
        }

        private async Task Accept()
        {
            try
            {
                while (true) _ = Serve(await listener.AcceptTcpClientAsync(stop.Token));
            }
            catch (Exception) when (stop.IsCancellationRequested) { }
        }

        private async Task Serve(TcpClient client)
        {
            using var _ = client;
            var latin = Encoding.Latin1;
            using var reader = new StreamReader(client.GetStream(), latin);
            await using var writer = new StreamWriter(client.GetStream(), latin) { NewLine = "\r\n", AutoFlush = true };
            await writer.WriteLineAsync(Greetings.TryDequeue(out var reply) ? reply : "220 inbox.example.test");
            string from = "", to = "";
            try
            {
                while (await reader.ReadLineAsync(stop.Token) is { } line)
                {
                    var verb = line.Split(' ', ':')[0].ToUpperInvariant();
                    if (verb == "MAIL" && Refusals.TryDequeue(out var refusal)) await writer.WriteLineAsync(refusal);
                    else if (verb == "MAIL") { from = Address(line); await writer.WriteLineAsync("250 OK"); }
                    else if (verb == "RCPT") { to = Address(line); await writer.WriteLineAsync("250 OK"); }
                    else if (verb == "DATA")
                    {
                        await writer.WriteLineAsync("354 Go ahead");
                        var message = new StringBuilder();
                        while (await reader.ReadLineAsync(stop.Token) is { } row && row != ".")
                            message.Append(row.StartsWith("..", StringComparison.Ordinal) ? row[1..] : row).Append("\r\n");
                        lock (Delivered) Delivered.Add((from, to, message.ToString()));
                        if (LoseAcknowledgement) return; // The message arrived, but the final reply never did.
                        await writer.WriteLineAsync("250 Kept");
                    }
                    else if (verb == "QUIT") { await writer.WriteLineAsync("221 Bye"); return; }
                    else await writer.WriteLineAsync("250 inbox.example.test");
                }
            }
            catch (Exception) when (stop.IsCancellationRequested) { }
            catch (IOException) { }
        }

        private static string Address(string line) => Regex.Match(line, "<([^>]*)>").Groups[1].Value;

        public void Dispose()
        {
            stop.Cancel();
            listener.Stop();
        }
    }

    /// <summary>One delivered message as a mail app reads it: unfolded headers and decoded parts.</summary>
    private sealed record Letter(Dictionary<string, string> Headers, string Text, string Html)
    {
        public static Letter Read(string message)
        {
            var (headers, body) = Split(message);
            var boundary = Regex.Match(headers["Content-Type"], "boundary=\"?([^\";]+)\"?").Groups[1].Value;
            Assert.StartsWith("multipart/alternative", headers["Content-Type"]);
            var parts = body.Split("--" + boundary).Skip(1).TakeWhile(part => !part.StartsWith("--", StringComparison.Ordinal))
                .Select(part => Split(part.TrimStart('\r', '\n'))).ToArray();
            // Plain text first: a mail app shows the last part it can.
            Assert.Equal(["text/plain", "text/html"], parts.Select(part => part.Headers["Content-Type"].Split(';')[0]));
            return new(headers, Decode(parts[0]), Decode(parts[1]));
        }

        private static (Dictionary<string, string> Headers, string Body) Split(string text)
        {
            var end = text.IndexOf("\r\n\r\n", StringComparison.Ordinal);
            var headers = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (var line in Regex.Replace(text[..end], "\r\n[ \t]+", " ").Split("\r\n"))
                headers[line[..line.IndexOf(':')]] = line[(line.IndexOf(':') + 1)..].Trim();
            return (headers, text[(end + 4)..]);
        }

        private static string Decode((Dictionary<string, string> Headers, string Body) part)
        {
            Assert.Contains("utf-8", part.Headers["Content-Type"], StringComparison.OrdinalIgnoreCase);
            if (part.Headers["Content-Transfer-Encoding"] == "base64")
                return Encoding.UTF8.GetString(Convert.FromBase64String(part.Body.ReplaceLineEndings("")));
            Assert.Equal("quoted-printable", part.Headers["Content-Transfer-Encoding"]);
            var bytes = new List<byte>();
            var body = part.Body.Replace("=\r\n", "");
            for (var i = 0; i < body.Length; i++)
                if (body[i] == '=') { bytes.Add(Convert.ToByte(body.Substring(i + 1, 2), 16)); i += 2; }
                else bytes.Add((byte)body[i]);
            return Encoding.UTF8.GetString(bytes.ToArray());
        }
    }

    /// <summary>A family whose emails go through the real sender to the inbox.</summary>
    private static async Task<Morning> Family(Inbox inbox, string time = "07:00", bool weekly = true)
    {
        var family = new Morning(new()
        {
            ["Email:Smtp:Host"] = "127.0.0.1",
            ["Email:Smtp:Port"] = inbox.Port.ToString(),
            ["Email:Smtp:From"] = "picks@oggio.example.test",
        }, services => services.AddSingleton<IMailSender, SmtpMailSender>());
        await family.Start(time);
        if (weekly) await family.Change(new { weeklyLookAhead = true });
        return family;
    }

    /// <summary>A share names its sender beside Oggio's address, whatever letters or quotes the name holds.</summary>
    [Theory]
    [InlineData("Maya")]
    [InlineData("Zoë")]
    [InlineData("O’Neil")]
    public async Task AShareArrivesFromItsSenderAtOggiosAddress(string name)
    {
        using var inbox = new Inbox();
        await using var share = await new ShareSite().Start(name);
        var id = await share.Listed(ShareSite.Storytime("Zoë’s tales"));
        using (var answer = await share.Share(id, people: [ShareSite.Once("Rosa", "rosa@example.test")], note: ".\nSee you — là-bas"))
            Assert.Equal(HttpStatusCode.Accepted, answer.StatusCode);
        await share.Work();
        var built = Assert.Single(share.Mail.Sent);
        var relay = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Email:Smtp:Host"] = "127.0.0.1", ["Email:Smtp:Port"] = inbox.Port.ToString(), ["Email:Smtp:From"] = "picks@oggio.example.test",
        }).Build();
        await new SmtpMailSender(relay).Send(built, default);

        // A Google account's name can hold quotes, which a household's can't.
        await new SmtpMailSender(relay).Send(built with { FromName = "\"Jo\" <x@y.example> via Oggio" }, default);

        Assert.Equal(2, inbox.Delivered.Count);
        var delivered = inbox.Delivered[0];
        Assert.Equal(("hello@oggio.ca", "rosa@example.test"), (delivered.From, delivered.To));
        var letter = Letter.Read(delivered.Message);
        static string Words(string header) => Regex.Replace(Regex.Replace(header, @"\?=\s+=\?", "?==?"), @"=\?utf-8\?([BQ])\?(.*?)\?=",
            x => x.Groups[1].Value is "B" or "b" ? Encoding.UTF8.GetString(Convert.FromBase64String(x.Groups[2].Value))
                : Uri.UnescapeDataString(x.Groups[2].Value.Replace('_', ' ').Replace('=', '%')), RegexOptions.IgnoreCase);
        var from = Words(letter.Headers["From"]);
        Assert.EndsWith(" <hello@oggio.ca>", from);
        Assert.Equal($"{name} via Oggio", from[..^" <hello@oggio.ca>".Length].Trim('"').Replace("\\\"", "\""));
        var quoted = Letter.Read(inbox.Delivered[1].Message).Headers["From"];
        Assert.Equal("\"'Jo' <x@y.example> via Oggio\" <hello@oggio.ca>", quoted);
        Assert.Equal(("hello@oggio.ca", "rosa@example.test"), (inbox.Delivered[1].From, inbox.Delivered[1].To));
        Assert.Equal($"{name} shared: Zoë’s tales", Words(letter.Headers["Subject"]));
        Assert.Equal(built.Headers["List-Unsubscribe"], letter.Headers["List-Unsubscribe"]);
        Assert.Equal("List-Unsubscribe=One-Click", letter.Headers["List-Unsubscribe-Post"]);
        Assert.Equal(built.Text.ReplaceLineEndings("\n").Trim(), letter.Text.ReplaceLineEndings("\n").Trim());
        Assert.Equal(built.Html, letter.Html.Trim());
    }

    private static async Task<(bool Morning, bool Sunday)> Choices(HttpClient browser)
    {
        var saved = await browser.GetFromJsonAsync<JsonElement>("/api/account/preferences");
        return (saved.GetProperty("emailPick").GetBoolean(), saved.GetProperty("weeklyLookAhead").GetBoolean());
    }

    [Theory]
    [InlineData("morning", "Today: Family swim", "You get this because you turned on Oggio’s morning email.")]
    [InlineData("sunday", "Your week ahead: 2 good days", "You get this because you turned on Oggio’s Sunday look-ahead.")]
    public async Task EveryDeliveredEmailCarriesItsOwnOneClickLink(string kind, string subject, string reason)
    {
        using var inbox = new Inbox();
        await using var family = await Family(inbox);
        await family.Week(20, "Family swim", 20, 22, 25);
        await family.RunAt(kind == "morning" ? At(20, 7, 0) : At(20, 18, 0));

        var delivered = Assert.Single(inbox.Delivered, mail => mail.Message.Contains("Subject: " + subject));
        Assert.Equal(("picks@oggio.example.test", "maya.rossi@example.test"), (delivered.From, delivered.To));
        var letter = Letter.Read(delivered.Message);
        Assert.Equal("maya.rossi@example.test", letter.Headers["To"]);
        Assert.Contains("picks@oggio.example.test", letter.Headers["From"]);
        Assert.Equal("List-Unsubscribe=One-Click", letter.Headers["List-Unsubscribe-Post"]);
        var link = letter.Headers["List-Unsubscribe"];
        Assert.Matches("^<https://oggio\\.ca/unsubscribe\\?t=[A-Za-z0-9_.-]+>$", link);
        link = link.Trim('<', '>');
        // The visible link is the header's own address, in both parts.
        Assert.Contains("Unsubscribe: " + link, letter.Text);
        Assert.Matches($"href=\"{Regex.Escape(link)}\"[^>]*>Unsubscribe</a>", WebUtility.HtmlDecode(letter.Html));
        Assert.Contains(reason, letter.Text);
        Assert.Contains(reason, WebUtility.HtmlDecode(letter.Html));
        // The relay is handed nothing to track with and no address beyond the recipient's own. The wordmark is the same picture for everyone.
        Assert.DoesNotMatch("(?i)X-.*Track|Disposition-Notification|Return-Receipt", delivered.Message);
        Assert.Equal(["https://oggio.ca/mail/logo.png", "https://oggio.ca/mail/logo-dark.png"],
            Regex.Matches(letter.Html, "(?i)src=\"([^\"]*)").Select(x => x.Groups[1].Value));
        Assert.DoesNotContain("maya.rossi", link);

        // The mail app's button: no session, no page, and only this kind stops.
        using var mailApp = family.Site.Browser();
        using var answer = await mailApp.PostAsync(new Uri(link).PathAndQuery,
            new FormUrlEncodedContent([new("List-Unsubscribe", "One-Click")]));
        Assert.Equal(HttpStatusCode.OK, answer.StatusCode);
        Assert.Equal((kind != "morning", kind != "sunday"), await Choices(family.Browser));
    }

    /// <summary>
    /// L2-184 criterion 5: run the sweep at second 41 throughout a simulated March, including the
    /// spring clock change. Check one SMTP delivery per local date, excluding provider transit time.
    /// </summary>
    [Fact]
    public async Task ForAMonthEveryEmailLeavesWithinFiveMinutesAfterItsTimeAndNeverBeforeIt()
    {
        var zone = TimeZoneInfo.FindSystemTimeZoneById("America/Toronto");
        using var inbox = new Inbox();
        await using var morning = await Family(inbox, "07:30", weekly: false);
        var late = new List<TimeSpan>();
        for (var date = new DateOnly(2027, 3, 1); date.Month == 3; date = date.AddDays(1))
        {
            var due = MorningEmailJob.SendAt(date, new(7, 30), zone);
            var title = $"Family swim on March {date.Day}";
            await morning.Listed(title, due.AddHours(7), due.AddHours(-2));
            var previous = inbox.Delivered.Count;
            for (var sweep = due.AddMinutes(-10).AddSeconds(41); sweep < due.AddMinutes(40); sweep = sweep.AddMinutes(1))
            {
                var before = inbox.Delivered.Count;
                await morning.RunAt(sweep);
                if (inbox.Delivered.Count > before)
                {
                    late.Add(sweep - due);
                    var letter = Letter.Read(inbox.Delivered[before].Message);
                    Assert.Equal("Today: " + title, letter.Headers["Subject"]);
                    Assert.Contains(title, letter.Text);
                    Assert.Contains(title, letter.Html);
                }
            }
            Assert.Equal(previous + 1, inbox.Delivered.Count);
        }

        Assert.Equal(31, inbox.Delivered.Count);
        Assert.Equal(31, late.Count);
        Assert.All(late, delay => Assert.InRange(delay, TimeSpan.Zero, TimeSpan.FromMinutes(5)));
        Assert.Equal(TimeSpan.FromSeconds(41), late.Max());
    }

    [Theory]
    [InlineData(1, "Your week ahead: 1 good day")]
    [InlineData(2, "Your week ahead: 2 good days")]
    public async Task SundayOnlyDeliversAheadsSevenDaysEvenAfterARepeatedSave(int count, string subject)
    {
        using var inbox = new Inbox();
        await using var family = await Family(inbox);
        await family.Change(new { emailPick = false });
        await family.Week(20, "Family swim", count == 1 ? [20, 22] : [20, 22, 25]);
        await family.RunAt(At(20, 7, 0));
        await family.RunAt(At(20, 17, 59));
        Assert.Empty(inbox.Delivered);
        inbox.Refusals.Enqueue("451 Busy");
        await family.RunAt(At(20, 18, 0));
        Assert.Empty(inbox.Delivered);
        family.Site.Clock.Set(At(20, 18, 1));
        await family.Change(new { weeklyLookAhead = true });
        await family.RunAt(At(20, 18, 2));
        await family.RunAt(At(20, 18, 3));

        var letter = Letter.Read(Assert.Single(inbox.Delivered).Message);
        Assert.Equal(subject, letter.Headers["Subject"]);
        Assert.Equal((false, true), await Choices(family.Browser));
        var ahead = (await family.Browser.GetFromJsonAsync<Oggio.Domain.OutingDay[]>("/api/forecast?days=30"))!
            .Skip(1).Take(7).ToArray();
        Assert.Equal(7, ahead.Length);
        Assert.Equal(count, ahead.Count(day => day.Picks.Length > 0));
        var html = WebUtility.HtmlDecode(letter.Html);
        var rows = Regex.Matches(html, "<th scope=\"row\".*?>(.*?)</th><td.*?>(.*?)</td>", RegexOptions.Singleline);
        Assert.Equal(7, rows.Count);
        static string Words(string markup) => Regex.Replace(Regex.Replace(markup, "<[^>]+>", " "), @"\s+", " ").Trim();
        var lines = letter.Text.ReplaceLineEndings("\n").Split('\n');
        for (var i = 0; i < 7; i++)
        {
            var day = ahead[i];
            var date = $"{day.Date.DayOfWeek} {day.Date.Day} December";
            var pick = day.Picks.FirstOrDefault();
            Assert.Equal(date, Words(rows[i].Groups[1].Value));
            Assert.Equal(pick == null ? "A day at home" : $"{pick.Title} {pick.Venue} {day.Confidence}", Words(rows[i].Groups[2].Value));
            Assert.Equal($"{date}: " + (pick == null ? "A day at home" : $"{pick.Title}, {pick.Venue} ({day.Confidence})"), lines[3 + i]);
        }
        Assert.Matches("href=\"https://oggio\\.ca/ahead\"[^>]*>See the week</a>", html);
        Assert.Contains("See the week: https://oggio.ca/ahead", letter.Text);
        foreach (var body in new[] { html, letter.Text })
        {
            Assert.Contains("You get this because you turned on Oggio’s Sunday look-ahead.", body);
            Assert.DoesNotMatch("Maya|Leo|[0-9]:[0-9]{2} (AM|PM)|@import|url\\(", body);
            foreach (var pick in ahead.SelectMany(day => day.Picks)) Assert.DoesNotContain(pick.Reason, body);
        }
    }

    [Fact]
    public async Task AMessageAcceptedBeforeTheConnectionDropsIsNotSentAgain()
    {
        using var inbox = new Inbox { LoseAcknowledgement = true };
        await using var family = await Family(inbox);
        await family.Listings("Family swim");
        await family.RunAt(At(18, 7, 0));
        await family.RunAt(At(18, 7, 1));
        await family.RunAt(At(18, 7, 30));
        Assert.Single(inbox.Delivered);
    }

    [Fact]
    public async Task ATemporaryRefusalCanRecoverAtThirtyMinutesButNotASecondLater()
    {
        using var inbox = new Inbox();
        await using var family = await Family(inbox);
        await family.Listings("Family swim");
        inbox.Refusals.Enqueue("451 Busy");
        await family.RunAt(At(18, 7, 0));
        Assert.Empty(inbox.Delivered);
        await family.RunAt(At(18, 7, 30));
        Assert.Single(inbox.Delivered);

        await family.Checked(19, "Family swim");
        inbox.Refusals.Enqueue("451 Busy");
        await family.RunAt(At(19, 7, 0));
        await family.RunAt(At(19, 7, 30).AddSeconds(1));
        Assert.Single(inbox.Delivered);
    }

    [Fact]
    public async Task ATemporarilyUnavailableRelayIsSafeToRetry()
    {
        using var inbox = new Inbox();
        inbox.Greetings.Enqueue("421 Service unavailable");
        await using var family = await Family(inbox);
        await family.Listings("Family swim");
        await family.RunAt(At(18, 7, 0));
        Assert.Empty(inbox.Delivered);
        await family.RunAt(At(18, 7, 1));
        Assert.Single(inbox.Delivered);
    }

    [Fact]
    public async Task ABusyRelayIsTriedAgainAndARefusalIsNot()
    {
        using var inbox = new Inbox();
        await using var family = await Family(inbox);
        await family.Listings("Family swim");

        inbox.Refusals.Enqueue("451 Busy, try again");
        await family.RunAt(At(18, 7, 0));
        Assert.Empty(inbox.Delivered);
        await family.RunAt(At(18, 7, 5));
        Assert.Single(inbox.Delivered);

        inbox.Refusals.Enqueue("550 No such mailbox");
        await family.Checked(19, "Family swim");
        await family.RunAt(At(19, 7, 0));
        await family.RunAt(At(19, 7, 5));
        Assert.Single(inbox.Delivered);
    }

    [Fact]
    public async Task UnsubscribingStopsAnEmailThatIsWaitingToBeTriedAgain()
    {
        await using var family = await new Morning().Start();
        await family.Change(new { weeklyLookAhead = true });
        await family.Week(20, "Family swim", 20, 22);
        family.Outbox.Failures = 1;
        await family.RunAt(At(20, 7, 0));
        Assert.Empty(family.Outbox.Sent);
        var token = family.Site.Services.GetRequiredService<Oggio.Api.Accounts.UnsubscribeTokens>();
        await using (var db = family.Site.Database())
        {
            using var mailApp = family.Site.Browser();
            (await mailApp.PostAsync("/unsubscribe?t=" + token.Issue(db.Accounts.Single().Id, "morning"), null))
                .EnsureSuccessStatusCode();
        }

        await family.RunAt(At(20, 7, 5));
        await family.RunAt(At(20, 18, 0));

        // The queued morning email never leaves; the look-ahead, a different kind, still does.
        Assert.StartsWith("Your week ahead", Assert.Single(family.Outbox.Sent).Subject);
        Assert.Equal((false, true), await Choices(family.Browser));
    }

    [Theory]
    [InlineData("")]
    [InlineData("not base64")]
    [InlineData("AQID")]
    public async Task EmailIsNotOfferedUnlessBothKindsCanBeUnsubscribed(string key)
    {
        using var inbox = new Inbox();
        await using var site = new AccountSite
        {
            Settings = new()
            {
                ["Email:Delivery"] = "true", ["Email:Smtp:Host"] = "127.0.0.1",
                ["Email:Smtp:Port"] = inbox.Port.ToString(), ["Email:Smtp:From"] = "picks@oggio.example.test",
                ["Email:UnsubscribeKey"] = key,
            },
        };
        using var browser = site.Browser();
        await site.SignIn(browser, new("delivery-maya", "maya.rossi@example.test"), "sign-up");
        var delivery = await browser.GetFromJsonAsync<JsonElement>("/api/account/delivery");
        Assert.False(delivery.GetProperty("email").GetBoolean());

        using var mailApp = site.Browser();
        Assert.Equal(HttpStatusCode.NotFound, (await mailApp.GetAsync("/api/unsubscribe?t=old")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await mailApp.PostAsync("/unsubscribe?t=old", null)).StatusCode);
    }

    [Theory]
    [InlineData(null, null, false)]
    [InlineData("127.0.0.1", null, false)]
    [InlineData("127.0.0.1", "not an address", false)]
    [InlineData("127.0.0.1", "picks@oggio.example.test", true)]
    public async Task TheSectionIsOfferedOnlyWithARelayAndASender(string? host, string? from, bool offered)
    {
        await using var site = new AccountSite
        {
            Settings = new()
            {
                ["Email:Delivery"] = "true", ["Email:Smtp:Host"] = host ?? "", ["Email:Smtp:From"] = from ?? "",
                ["Email:UnsubscribeKey"] = Convert.ToBase64String(new byte[32]),
            },
        };
        using var browser = site.Browser();
        await site.SignIn(browser, new("delivery-maya", "maya.rossi@example.test"), "sign-up");

        var delivery = await browser.GetFromJsonAsync<JsonElement>("/api/account/delivery");

        Assert.Equal(offered, delivery.GetProperty("email").GetBoolean());
    }
}
