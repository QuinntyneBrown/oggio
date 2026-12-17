// Acceptance Test
// Traces to: L2-288, L2-291
// Description: A share reaches each person once, within its limits, and leaves no name, address or note behind.
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Oggio.Api.Email;
using Oggio.Domain;
using Oggio.Infrastructure;
using Oggio.Infrastructure.Discovery;
using static Oggio.Tests.ShareSite;

namespace Oggio.Tests;

public sealed class SendShareTests
{
    private static readonly GooglePerson Omar = new("send-omar", "omar@example.test", "Omar Haddad");

    private static async Task Answered(HttpStatusCode expected, Task<HttpResponseMessage> request)
    {
        using var response = await request;
        Assert.True(expected == response.StatusCode, $"{response.StatusCode}: {await response.Content.ReadAsStringAsync()}");
    }

    private static async Task Refused(Task<HttpResponseMessage> request, string field, string message)
    {
        using var response = await request;
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(message, problem.GetProperty("errors").GetProperty(field)[0].GetString());
    }

    private static object[] People(int count) => [.. Enumerable.Range(1, count).Select(i => Once("P" + i, $"p{i}@example.test"))];

    [Fact]
    public async Task ThePageReadsTheEventFromOggiosOwnRecord()
    {
        await using var share = await new ShareSite().Start();
        var id = await share.Listed(Storytime() with { ImagePath = "/images/story.jpg" });

        // Each screen has its own form of the ID: a score's, a plan's and Explore's short one.
        foreach (var form in new[] { id, id.ToUpperInvariant(), id[..16] })
        {
            var read = await share.Browser.GetFromJsonAsync<JsonElement>("/api/share/event/" + form);
            Assert.Equal(id, read.GetProperty("id").GetString());
            Assert.Equal("Animal tales storytime", read.GetProperty("title").GetString());
            Assert.Equal("Sat 19 December · 11:00 AM – 11:45 AM", read.GetProperty("when").GetString());
            Assert.Equal("Rockcliffe Park branch, Ottawa Public Library", read.GetProperty("where").GetString());
            Assert.Equal("Cost", read.GetProperty("factLabel").GetString());
            Assert.Equal("Free", read.GetProperty("fact").GetString());
            Assert.Equal("/images/story.jpg", read.GetProperty("image").GetString());
            Assert.True(read.GetProperty("hasLink").GetBoolean());
        }
        using var stranger = share.Site.Browser();
        await Answered(HttpStatusCode.Unauthorized, stranger.GetAsync("/api/share/event/" + id));
        await Answered(HttpStatusCode.NotFound, share.Browser.GetAsync("/api/share/other/" + id));
    }

    [Fact]
    public async Task AnEventThatIsOverOrGoneCannotBeOpenedOrShared()
    {
        await using var share = await new ShareSite().Start();
        var id = await share.Listed(Storytime());
        var rosa = await share.Person("Rosa", "rosa@example.test");
        async Task Gone(string gone, string words)
        {
            foreach (var request in new[] { share.Browser.GetAsync("/api/share/event/" + gone), share.Share(gone, [rosa]) })
            {
                using var response = await request;
                Assert.Equal(HttpStatusCode.Gone, response.StatusCode);
                Assert.Equal(words, (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("detail").GetString());
            }
        }
        foreach (var unknown in new[] { new string('a', 64), id[..15], id[..17], "x" }) await Gone(unknown, "This event is no longer listed.");
        (await share.Browser.GetAsync("/api/share/event/" + id)).EnsureSuccessStatusCode();
        share.Site.Clock.Set(Storytime().End);
        await Gone(id, "This event is over.");
        Assert.Empty(await share.Rows());
    }

    [Fact]
    public async Task EachPersonGetsTheirOwnEmailAndNothingPersonalStays()
    {
        await using var share = await new ShareSite().Start();
        var id = await share.Listed(Storytime());
        var luca = await share.Relative("partner", "luca@example.test");
        var rosa = await share.Person("Nonna Rosa", "rosa@example.test");
        await share.Person("Priya", "priya@example.test");

        await Answered(HttpStatusCode.Accepted, share.Share(id, [luca, rosa], [Once("Auntie Jo", " jo@example.test ")], "  See you there?  "));
        Assert.Empty(share.Mail.Sent);
        await share.Work();
        await share.Work();

        Assert.Equal(["luca@example.test", "rosa@example.test", "jo@example.test"], share.Mail.Sent.Select(x => x.To));
        Assert.Equal(["Hi Luca,", "Hi Nonna Rosa,", "Hi Auntie Jo,"], share.Mail.Sent.Select(x => x.Text.Split('\n')[0]));
        Assert.All(share.Mail.Sent, x => Assert.Contains("“See you there?”", x.Text));
        foreach (var mail in share.Mail.Sent)
            foreach (var other in share.Mail.Sent.Where(x => x.To != mail.To))
                Assert.DoesNotContain(other.To, mail.Html + mail.Text + string.Join(' ', mail.Headers.Values));
        var rows = await share.Rows();
        Assert.All(rows, x => Assert.Equal(("sent", null, null, null), (x.State, x.Name, x.Email, x.Note)));
        // Someone added for this share alone is not kept as a contact.
        await using var db = share.Site.Database();
        Assert.False(await db.ShareContacts.AnyAsync(x => x.Email == "jo@example.test"));

        share.Site.Clock.Advance(TimeSpan.FromDays(30) - TimeSpan.FromMinutes(1));
        await share.Work();
        Assert.Equal(3, (await share.Rows()).Count);
        share.Site.Clock.Advance(TimeSpan.FromHours(2));
        await share.Work();
        Assert.Empty(await share.Rows());
    }

    [Fact]
    public async Task ARepeatedRequestAnswersTheSameAndSendsNothingTwice()
    {
        await using var share = await new ShareSite().Start();
        var id = await share.Listed(Storytime());
        var rosa = await share.Person("Rosa", "rosa@example.test");
        var key = Guid.NewGuid().ToString();

        // The first answer may be lost while it is still being written.
        foreach (var answer in await Task.WhenAll(Enumerable.Range(0, 4).Select(_ => share.Share(id, [rosa], key: key))))
            Assert.Equal(HttpStatusCode.Accepted, answer.StatusCode);
        await share.Work();
        // Even after the event is over, the retry is told what already happened.
        share.Site.Clock.Set(Storytime().End);
        await Answered(HttpStatusCode.Accepted, share.Share(id, [rosa], key: key));
        await share.Work();

        Assert.Single(share.Mail.Sent);
        Assert.Single(await share.Rows());
    }

    [Fact]
    public async Task TwoWorkersNeverSendTheSameEmail()
    {
        await using var share = await new ShareSite().Start();
        var id = await share.Listed(Storytime());
        await Answered(HttpStatusCode.Accepted, share.Share(id, people: People(10)));
        share.Mail.Before = _ => Task.Delay(5);
        await Task.WhenAll(share.Work(), share.Work(), share.Work());
        await share.Work();
        Assert.Equal(10, share.Mail.Sent.Select(x => x.To).Distinct().Count());
        Assert.Equal(10, share.Mail.Sent.Count);
    }

    // Production's locks differ from SQLite's, where one writer at a time hides a race.
    [Fact]
    public async Task SqlServerAlsoKeepsEveryLimitWhenRequestsRace()
    {
        if (Environment.GetEnvironmentVariable("OGGIO_TEST_SQL") is not { Length: > 0 }) return;
        await using var server = await TestSqlServer.Create();
        await using var share = await new ShareSite(sql: server.ConnectionString).Start();
        var id = await share.Listed(Storytime());
        var key = Guid.NewGuid().ToString();

        var same = await Task.WhenAll(Enumerable.Range(0, 5).Select(_ => share.Share(id, people: People(10), key: key)));
        Assert.All(same, x => Assert.Equal(HttpStatusCode.Accepted, x.StatusCode));
        await using var db = server.Db();
        Assert.Equal(10, await db.Shares.CountAsync());

        var rest = await Task.WhenAll(Enumerable.Range(0, 7).Select(_ => share.Share(id, people: People(10))));
        Assert.Equal((4, 3), (rest.Count(x => x.StatusCode == HttpStatusCode.Accepted), rest.Count(x => x.StatusCode == HttpStatusCode.TooManyRequests)));
        Assert.Equal(50, await db.Shares.CountAsync());

        share.Mail.Before = _ => Task.Delay(5);
        for (var i = 0; i < 4; i++)
        {
            await Task.WhenAll(share.Work(), share.Work(), share.Work());
            share.Site.Clock.Advance(TimeSpan.FromMinutes(1));
        }
        Assert.Equal(50, share.Mail.Sent.Count);
        Assert.Equal(50, await db.Shares.CountAsync(x => x.State == "sent" && x.Email == null && x.Name == null));

        // Two clicks on one link at once.
        using var app = share.Site.Browser();
        var link = new Uri(share.Mail.Sent[0].Headers["List-Unsubscribe"].Trim('<', '>')).PathAndQuery;
        foreach (var answer in await Task.WhenAll(Enumerable.Range(0, 4).Select(_ => app.PostAsync(link, null))))
            Assert.Equal(HttpStatusCode.OK, answer.StatusCode);
        Assert.Equal(1, await db.ShareStops.CountAsync());
    }

    [Fact]
    public async Task ANoteIsShortAndHoldsNoAddressToVisit()
    {
        await using var share = await new ShareSite().Start();
        var id = await share.Listed(Storytime());
        var rosa = await share.Person("Rosa", "rosa@example.test");
        foreach (var note in new[]
        {
            "Look: https://evil.test/x", "go to www.evil.test", "evil.com has it", "EVIL.COM", "evil\u200B.com", "evil。com",
            "ｅｖｉｌ．ｃｏｍ", "write to me@evil.test", "//evil.test",
        }) await Refused(share.Share(id, [rosa], note: note), "note", "Leave links out of your note. The event’s link is already in the email.");
        await Refused(share.Share(id, [rosa], note: new string('a', 501)), "note", "Use 500 characters or fewer.");
        Assert.Empty(await share.Rows());

        foreach (var (note, kept) in new (string?, string?)[]
        {
            (new string('a', 500), new string('a', 500)),
            ("Meet at 10.30 a.m. and/or 11? J.R. is in! 👨‍👩‍👧 It’s $5.50...", "Meet at 10.30 a.m. and/or 11? J.R. is in! 👨‍👩‍👧 It’s $5.50..."),
            ("One\r\ntwo\n\nthree\a", "One\ntwo\n\nthree"), (" \n ", null), (null, null),
        })
        {
            await Answered(HttpStatusCode.Accepted, share.Share(id, [rosa], note: note));
            Assert.Equal(kept, (await share.Rows())[^1].Note);
            share.Site.Clock.Advance(TimeSpan.FromSeconds(1));
        }
    }

    [Fact]
    public async Task OneToTenDifferentPeopleGetAShare()
    {
        await using var share = await new ShareSite().Start();
        var id = await share.Listed(Storytime());
        var rosa = await share.Person("Rosa", "rosa@example.test");

        await Refused(share.Share(id), "people", "Pick someone to share with");
        await Refused(share.Share(id, [rosa], People(10)), "people", "Share with up to 10 people at a time.");
        await Refused(share.Share(id, [rosa, rosa]), "people", "Pick each person once.");
        await Refused(share.Share(id, [rosa], [Once("R", "ROSA@example.test")]), "people", "Rosa already has this email");
        await Refused(share.Share(id, people: [Once("A", "a@example.test"), Once("B", "a@example.test")]), "people", "A already has this email");
        await Refused(share.Share(id, people: [Once("A", "nowhere")]), "people", "Check the email address");
        await Refused(share.Share(id, people: [Once("win.example.test", "a@example.test")]), "people", "Enter just a name.");
        Assert.Empty(await share.Rows());
        await Answered(HttpStatusCode.Accepted, share.Share(id, [rosa], People(9)));
        Assert.Equal(10, (await share.Rows()).Count);
    }

    [Fact]
    public async Task TheRequestNamesAnEventAndCannotDescribeOne()
    {
        await using var share = await new ShareSite().Start();
        var id = await share.Listed(Storytime());
        Guid[] contacts = [await share.Person("Rosa", "rosa@example.test")];
        object[] none = [];
        foreach (var body in new object[]
        {
            new { kind = "event", id, contacts, people = none, title = "Win a prize" },
            new { kind = "event", id, contacts, people = none, url = "https://evil.test" },
            new { kind = "event", id, contacts, people = new[] { new { name = "A", email = "a@example.test", bcc = "b@example.test" } } },
            new { kind = "event", id, contacts = new[] { "rosa" }, people = none },
            new { kind = "event", id, contacts },
            new { kind = "event", id, contacts = (Guid[]?)null, people = none },
            new { kind = "event", id, contacts, people = new object?[] { null } },
            new { kind = "page", id, contacts, people = none },
            Array.Empty<int>(),
        }) await Answered(HttpStatusCode.BadRequest, share.Post(body, Guid.NewGuid().ToString()));
        await Answered(HttpStatusCode.BadRequest, share.Post(new { kind = "event", id, contacts, people = none }, null));
        await Answered(HttpStatusCode.BadRequest, share.Post(new { kind = "event", id, contacts, people = none }, "not-a-key"));
        Assert.Empty(await share.Rows());
    }

    [Fact]
    public async Task OnlyYourOwnContactsCanBePicked()
    {
        await using var share = await new ShareSite().Start();
        var id = await share.Listed(Storytime());
        var rosa = await share.Person("Rosa", "rosa@example.test");
        using var omar = await share.Family(Omar, "Omar");
        await Answered(HttpStatusCode.NotFound, share.Share(id, [rosa], browser: omar));
        await Answered(HttpStatusCode.NotFound, share.Share(id, [rosa, Guid.NewGuid()]));
        using var stranger = share.Site.Browser();
        await Answered(HttpStatusCode.Unauthorized, share.Share(id, [rosa], browser: stranger));
        Assert.Empty(await share.Rows());
    }

    [Fact]
    public async Task FiftyEmailsADayThenAWait()
    {
        await using var share = await new ShareSite().Start();
        var start = share.Now.AddDays(9);
        var id = await share.Listed(Storytime("Later") with { Start = start, End = start.AddHours(1) });
        for (var i = 0; i < 4; i++) await Answered(HttpStatusCode.Accepted, share.Share(id, people: People(10)));
        share.Site.Clock.Advance(TimeSpan.FromHours(1));
        await Answered(HttpStatusCode.Accepted, share.Share(id, people: People(9)));

        using (var refused = await share.Share(id, people: People(2)))
        {
            Assert.Equal(HttpStatusCode.TooManyRequests, refused.StatusCode);
            Assert.Equal(TimeSpan.FromHours(23), refused.Headers.RetryAfter!.Delta);
            Assert.Equal("You’ve shared a lot today. Try again tomorrow.",
                (await refused.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("detail").GetString());
        }
        // Two at once can't both take the last place.
        var last = await Task.WhenAll(share.Share(id, people: People(1)), share.Share(id, people: People(1)));
        Assert.Equal([HttpStatusCode.Accepted, HttpStatusCode.TooManyRequests], last.Select(x => x.StatusCode).Order());
        share.Site.Clock.Advance(TimeSpan.FromHours(23));
        await Answered(HttpStatusCode.Accepted, share.Share(id, people: People(10)));
    }

    [Fact]
    public async Task ATemporaryRefusalIsRetriedForThirtyMinutesAndStopsNobodyElse()
    {
        await using var share = await new ShareSite().Start();
        var id = await share.Listed(Storytime());
        share.Mail.Answer = mail => mail.To == "rosa@example.test" ? new TransientMailException() : null;
        var start = share.Now;
        await Answered(HttpStatusCode.Accepted, share.Share(id, people: [Once("Rosa", "rosa@example.test"), Once("Jo", "jo@example.test")]));
        var tries = new List<double>();
        for (var at = TimeSpan.Zero; at <= TimeSpan.FromMinutes(40); at += TimeSpan.FromSeconds(30))
        {
            share.Site.Clock.Set(start + at);
            var before = (await share.Rows())[0].Attempts;
            await share.Work();
            if ((await share.Rows())[0].Attempts > before) tries.Add(at.TotalMinutes);
        }
        Assert.Equal("jo@example.test", Assert.Single(share.Mail.Sent).To);
        Assert.Equal(0, tries[0]);
        Assert.InRange(tries.Count, 4, 10);
        Assert.InRange(tries[^1], 20, 30);
        var row = (await share.Rows())[0];
        Assert.Equal(("failed", null, null), (row.State, row.Email, row.Name));
    }

    [Fact]
    public async Task ARetryThatWorksSendsOnceAndADoubtfulOneIsNotRepeated()
    {
        await using var share = await new ShareSite().Start();
        var id = await share.Listed(Storytime());
        var refusals = 2;
        share.Mail.Answer = mail => mail.To == "lost@example.test" ? new TimeoutException() :
            mail.To == "busy@example.test" && refusals-- > 0 ? new TransientMailException() : null;
        await Answered(HttpStatusCode.Accepted, share.Share(id, people: [Once("Lost", "lost@example.test"), Once("Busy", "busy@example.test")]));
        for (var i = 0; i < 60; i++)
        {
            await share.Work();
            share.Site.Clock.Advance(TimeSpan.FromSeconds(30));
        }
        Assert.Equal("busy@example.test", Assert.Single(share.Mail.Sent).To);
        Assert.Equal([("failed", 1), ("sent", 3)], (await share.Rows()).Select(x => (x.State, x.Attempts)));
    }

    [Fact]
    public async Task AWorkerThatStopsHalfwayNeverSendsAgainAndForgetsTheAddress()
    {
        await using var share = await new ShareSite().Start();
        var id = await share.Listed(Storytime());
        await Answered(HttpStatusCode.Accepted, share.Share(id, people: [Once("Rosa", "rosa@example.test")]));
        var now = share.Now.UtcTicks;
        await using (var db = share.Site.Database())
            await db.Shares.ExecuteUpdateAsync(set => set.SetProperty(x => x.State, "sending").SetProperty(x => x.NextAttemptTicks, now));
        share.Site.Clock.Advance(TimeSpan.FromMinutes(10));
        await share.Work();
        Assert.Empty(share.Mail.Sent);
        var row = Assert.Single(await share.Rows());
        Assert.Equal(("failed", null), (row.State, row.Email));
    }

    [Fact]
    public async Task WhatChangedSinceIsCheckedBeforeEachEmailLeaves()
    {
        await using var share = await new ShareSite().Start();
        var id = await share.Listed(Storytime());
        await Answered(HttpStatusCode.Accepted, share.Share(id, people: [Once("Rosa", "rosa@example.test")]));
        await share.Listed();
        await share.Work();
        Assert.Empty(share.Mail.Sent);
        var row = Assert.Single(await share.Rows());
        Assert.Equal(("skipped", null), (row.State, row.Email));

        id = await share.Listed(Storytime());
        await Answered(HttpStatusCode.Accepted, share.Share(id, people: [Once("Rosa", "rosa@example.test")]));
        Assert.Equal(HttpStatusCode.NoContent, (await share.Browser.DeleteAsync("/api/account")).StatusCode);
        await share.Work();
        Assert.Empty(share.Mail.Sent);
        Assert.Empty(await share.Rows());
    }

    [Fact]
    public async Task SwitchingSharingOffForgetsWhatWasWaiting()
    {
        await using var share = await new ShareSite().Start();
        var id = await share.Listed(Storytime());
        await Answered(HttpStatusCode.Accepted, share.Share(id, people: [Once("Rosa", "rosa@example.test")]));
        share.Site.Services.GetRequiredService<IConfiguration>()["Share:Enabled"] = "false";
        await share.Work();
        share.Site.Clock.Advance(TimeSpan.FromHours(2));
        await share.Work();
        Assert.Empty(share.Mail.Sent);
        var row = Assert.Single(await share.Rows());
        Assert.Equal(("failed", null), (row.State, row.Email));
    }

    [Fact]
    public async Task ShareEmailsLeaveTheMorningEmailItsSlots()
    {
        await using var share = await new ShareSite().Start();
        var id = await share.Listed(Storytime());
        for (var i = 0; i < 3; i++) await Answered(HttpStatusCode.Accepted, share.Share(id, people: People(10)));
        await share.Work();
        Assert.Equal(20, share.Mail.Sent.Count);
        await using var db = share.Site.Database();
        Assert.Equal(80, await db.MailSlots.CountAsync(x => x.UsedAtTicks == 0));
        share.Site.Clock.Advance(TimeSpan.FromMinutes(1));
        await share.Work();
        Assert.Equal(30, share.Mail.Sent.Count);
    }

    [Fact]
    public async Task NoLogHoldsANameAnAddressOrTheNote()
    {
        using var log = new LoggingTests.Capture();
        await using var share = await new ShareSite(log).Start();
        var id = await share.Listed(Storytime());
        share.Mail.Answer = mail => mail.To.StartsWith("refused", StringComparison.Ordinal)
            ? new InvalidOperationException("refused@example.test said no") : null;
        await Answered(HttpStatusCode.Accepted, share.Share(id,
            people: [Once("Rosalinda", "rosalinda@example.test"), Once("Refused", "refused@example.test")], note: "Bring biscuits"));
        await share.Work();
        Assert.Contains(log.Records, x => x.Text.StartsWith("Share delivery", StringComparison.Ordinal));
        foreach (var secret in new[] { "rosalinda", "refused@", "biscuits", "storytime" })
            Assert.DoesNotContain(log.Records, x => (x.Text + x.Exception).Contains(secret, StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public async Task AFilmIsSharedByItsNumberAndHasNoLink()
    {
        await using var share = await new ShareSite().Start();
        // A reviewed opening, while no film feed is connected.
        var read = await share.Browser.GetFromJsonAsync<JsonElement>("/api/share/film/-33856");
        Assert.Equal("Dune: Part Three", read.GetProperty("title").GetString());
        Assert.Equal("In theatres from Fri 18 December", read.GetProperty("when").GetString());
        Assert.Equal("Theatres near you", read.GetProperty("where").GetString());
        Assert.Equal("Film", read.GetProperty("factLabel").GetString());
        Assert.Equal("PG · 2h 30m", read.GetProperty("fact").GetString());
        Assert.False(read.GetProperty("hasLink").GetBoolean());
        Assert.Equal(JsonValueKind.Null, read.GetProperty("image").ValueKind);
        await Answered(HttpStatusCode.Accepted, share.Share("-33856", people: [Once("Rosa", "rosa@example.test")], kind: "film"));
        await share.Work();
        Assert.Equal("Maya shared: Dune: Part Three", Assert.Single(share.Mail.Sent).Subject);
        await Answered(HttpStatusCode.Gone, share.Browser.GetAsync("/api/share/film/dune"));

        // Three weeks after it opens, its run is taken to be over.
        // British Columbia is 7 or 8 hours behind, depending on the age of the computer's time zones.
        share.Site.Clock.Set(new(2027, 1, 8, 6, 59, 0, TimeSpan.Zero));
        await Answered(HttpStatusCode.OK, share.Browser.GetAsync("/api/share/film/-33856"));
        share.Site.Clock.Advance(TimeSpan.FromMinutes(61));
        using (var over = await share.Browser.GetAsync("/api/share/film/-33856"))
            Assert.Equal("This event is over.", (await over.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("detail").GetString());

        // A connected feed decides what is listed, even when it lists nothing.
        await using (var db = share.Site.Database())
        {
            db.Add(new AdminDocument { Id = FeedStore.FilmKey, Data = JsonSerializer.Serialize(new FilmCatalogue(share.Now, new(), [])) });
            await db.SaveChangesAsync();
        }
        await Answered(HttpStatusCode.Gone, share.Browser.GetAsync("/api/share/film/-33856"));
    }
}
