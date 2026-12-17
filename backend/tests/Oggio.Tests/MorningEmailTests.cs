// Acceptance Test
// Traces to: L2-183, L2-184, L2-189
// Description: The morning email goes once per local date at the chosen time, carries what Today shows and stops the moment it is turned off.
using System.Net.Http.Json;
using System.Text.RegularExpressions;
using Microsoft.Extensions.DependencyInjection;
using Oggio.Api.Email;
using Oggio.Application.Discovery;
using Oggio.Domain;
using Oggio.Infrastructure;
using Oggio.Infrastructure.Discovery;

namespace Oggio.Tests;

public class MorningEmailTests
{
    private static readonly GooglePerson Maya = new("morning-maya", "maya.rossi@example.test", "Maya Rossi");
    private static readonly TimeZoneInfo Toronto = TimeZoneInfo.FindSystemTimeZoneById("America/Toronto");

    internal sealed class Outbox : IMailSender
    {
        public List<Mail> Sent { get; } = [];
        public int Failures;
        public Task Send(Mail mail, CancellationToken token)
        {
            if (Failures > 0) { Failures--; throw new TransientMailException(); }
            Sent.Add(mail);
            return Task.CompletedTask;
        }
    }

    internal static DateTimeOffset At(int day, int hour, int minute) =>
        new(new DateTime(2026, 12, day, hour, minute, 0), TimeSpan.FromHours(-5));

    internal sealed class Morning : IAsyncDisposable
    {
        public Outbox Outbox { get; } = new();
        private int checks;
        public AccountSite Site { get; }
        public HttpClient Browser { get; private set; } = null!;

        public Morning(Dictionary<string, string>? extra = null, Action<IServiceCollection>? services = null)
        {
            Site = new()
            {
                Settings = new()
                {
                    ["Email:Delivery"] = "true",
                    ["Email:UnsubscribeKey"] = Convert.ToBase64String(Enumerable.Repeat((byte)9, 32).ToArray()),
                },
                Configure = all =>
                {
                    all.AddSingleton<IMailSender>(Outbox);
                    services?.Invoke(all);
                },
            };
            foreach (var (key, value) in extra ?? []) Site.Settings[key] = value;
        }

        /// <summary>Signs up the afternoon before, finishes setup and turns the email on.</summary>
        public async Task<Morning> Start(string time = "07:00", bool setup = true)
        {
            Site.Clock.Set(At(17, 15, 0));
            Browser = Site.Browser();
            await Site.SignIn(Browser, Maya, "sign-up");
            if (setup)
            {
                (await Browser.PostAsync("/api/household", null)).EnsureSuccessStatusCode();
                foreach (var (key, answer) in new (string, object)[]
                {
                    ("about", new { name = "Maya", home = "kids" }),
                    ("children", new { children = new[] { new { name = "Leo", age = 7, interests = new[] { "Swimming" } } } }),
                    ("faith", new { faith = (string?)null }),
                    ("location", new { place = "Toronto" }),
                    ("driving", new { cars = 1, minutes = 30 }),
                    ("commitments", new { }),
                })
                    (await Browser.PutAsJsonAsync("/api/steps/" + key, answer)).EnsureSuccessStatusCode();
            }
            await Change(new { emailPick = true });
            if (time != "07:00") await Change(new { emailTime = time });
            return this;
        }

        public async Task Change(object change) =>
            (await Browser.PatchAsJsonAsync("/api/account/preferences", change)).EnsureSuccessStatusCode();

        /// <summary>The same activity on each of these December days, checked on the morning of the 20th.</summary>
        public async Task Week(int checkedOn, string title, params int[] days)
        {
            await using var scope = Site.Services.CreateAsyncScope();
            var registry = scope.ServiceProvider.GetRequiredService<Registry>();
            var source = registry.Sources.First(s => s.Approved && s.Format == "toronto-drop-in");
            using var index = new PublicEventIndex(Site.Clock, registry);
            var checkedAt = At(checkedOn, 5, checks++);
            var events = days.Select(day => new Listing(title, At(day, 19, 0), At(day, 20, 0), "Regent Park Aquatic Centre",
                43.66, -79.36, $"https://www.toronto.ca/community-people/{Uri.EscapeDataString(title)}-{day}", 0, 0, 12,
                ["Swimming"], checkedAt, Audience: "All ages", Category: "Sports", Provider: "Toronto recreation")).ToArray();
            await new FeedStore(scope.ServiceProvider.GetRequiredService<FamilyDb>(), index)
                .Put(new(source.Url.AbsoluteUri, checkedAt, null, null, events), default);
        }

        /// <summary>Public activities on the next two days, as the source check of one morning found them.</summary>
        public Task Listings(params string[] titles) => Checked(18, titles);

        public async Task Checked(int morningOf, params string[] titles)
        {
            await using var scope = Site.Services.CreateAsyncScope();
            var registry = scope.ServiceProvider.GetRequiredService<Registry>();
            var source = registry.Sources.First(s => s.Approved && s.Format == "toronto-drop-in");
            using var index = new PublicEventIndex(Site.Clock, registry);
            // Each check is later than the last, as the real job's are.
            var checkedAt = At(morningOf, 5, checks++);
            var events = titles.SelectMany((title, i) => new[] { 18, 19 }.Select(day => new Listing(title,
                At(day, 14 + i * 2, 0), At(day, 15 + i * 2, 0), "Regent Park Aquatic Centre", 43.66, -79.36,
                $"https://www.toronto.ca/community-people/{Uri.EscapeDataString(title)}-{day}", 0, 0, 12, ["Swimming"], checkedAt,
                Audience: "All ages", Category: "Sports", Provider: "Toronto recreation"))).ToArray();
            await new FeedStore(scope.ServiceProvider.GetRequiredService<FamilyDb>(), index)
                .Put(new(source.Url.AbsoluteUri, checkedAt, null, null, events), default);
        }

        /// <summary>One hour-long public activity, as a source check at the given moment found it.</summary>
        public async Task Listed(string title, DateTimeOffset start, DateTimeOffset checkedAt, double latitude = 43.66,
            double longitude = -79.36)
        {
            await using var scope = Site.Services.CreateAsyncScope();
            var registry = scope.ServiceProvider.GetRequiredService<Registry>();
            var source = registry.Sources.First(s => s.Approved && s.Format == "toronto-drop-in");
            using var index = new PublicEventIndex(Site.Clock, registry);
            var listing = new Listing(title, start, start.AddHours(1), "Regent Park Aquatic Centre", latitude, longitude,
                $"https://www.toronto.ca/community-people/{Uri.EscapeDataString(title)}-{start:yyyyMMdd}", 0, 0, 12, ["Swimming"],
                checkedAt, Audience: "All ages", Category: "Sports", Provider: "Toronto recreation");
            await new FeedStore(scope.ServiceProvider.GetRequiredService<FamilyDb>(), index)
                .Put(new(source.Url.AbsoluteUri, checkedAt, null, null, [listing]), default);
        }

        public async Task RunAt(DateTimeOffset when)
        {
            Site.Clock.Set(when);
            await Site.Services.GetRequiredService<MorningEmailJob>().Run(default);
        }

        public async ValueTask DisposeAsync() => await Site.DisposeAsync();
    }

    [Fact]
    public async Task OneEmailLeavesAtTheChosenLocalTimeAndNeverBeforeIt()
    {
        await using var morning = await new Morning().Start("08:00");
        await morning.Listings("Family swim");

        await morning.RunAt(At(18, 7, 59));
        Assert.Empty(morning.Outbox.Sent);
        await morning.RunAt(At(18, 8, 0));
        await morning.RunAt(At(18, 8, 1));
        await morning.RunAt(At(18, 8, 31));
        Assert.Equal(Maya.Email, Assert.Single(morning.Outbox.Sent).To);
        await morning.Checked(19, "Family swim");
        await morning.RunAt(At(19, 8, 0));
        Assert.Equal(2, morning.Outbox.Sent.Count);
    }

    [Fact]
    public async Task NothingIsSentForAMorningThatHadAlreadyBegun()
    {
        await using var morning = await new Morning().Start();
        await morning.Listings("Family swim");
        await morning.Change(new { emailPick = false });
        morning.Site.Clock.Set(At(18, 7, 5));
        await morning.Change(new { emailPick = true });

        await morning.RunAt(At(18, 7, 6));

        Assert.Empty(morning.Outbox.Sent);
        await morning.Checked(19, "Family swim");
        await morning.RunAt(At(19, 7, 0));
        Assert.Single(morning.Outbox.Sent);
    }

    [Fact]
    public async Task ConsentAtTheDueInstantStartsTomorrow()
    {
        await using var morning = await new Morning().Start();
        await morning.Listings("Family swim");
        await morning.Change(new { emailPick = false });
        morning.Site.Clock.Set(At(18, 7, 0));
        await morning.Change(new { emailPick = true });
        await morning.RunAt(At(18, 7, 1));
        Assert.Empty(morning.Outbox.Sent);

        await morning.Checked(19, "Family swim");
        await morning.RunAt(At(19, 7, 0));
        Assert.Single(morning.Outbox.Sent);
    }

    [Fact]
    public async Task AnEnabledFlagWithoutRecordedConsentDoesNotSend()
    {
        await using var morning = await new Morning().Start();
        await morning.Listings("Family swim");
        await using (var db = morning.Site.Database())
        {
            db.Accounts.Single().EmailPickConsentAt = null;
            await db.SaveChangesAsync();
        }
        await morning.RunAt(At(18, 7, 1));
        Assert.Empty(morning.Outbox.Sent);
    }

    [Fact]
    public async Task ReplayingTheSameChoiceDoesNotMoveConsentPastTheDueTime()
    {
        await using var morning = await new Morning().Start();
        await morning.Listings("Family swim");
        morning.Site.Clock.Set(At(18, 7, 1));
        await morning.Change(new { emailPick = true });
        await morning.RunAt(At(18, 7, 2));
        Assert.Single(morning.Outbox.Sent);
    }

    [Fact]
    public async Task TurningItOffStopsTodaysEmail()
    {
        await using var morning = await new Morning().Start();
        await morning.Listings("Family swim");
        morning.Outbox.Failures = 1;
        await morning.RunAt(At(18, 7, 0));
        await morning.Change(new { emailPick = false });

        await morning.RunAt(At(18, 7, 5));

        Assert.Empty(morning.Outbox.Sent);
    }

    [Fact]
    public async Task ATemporaryFailureIsRetriedForThirtyMinutesAndNoLonger()
    {
        await using var recovered = await new Morning().Start();
        await recovered.Listings("Family swim");
        recovered.Outbox.Failures = 2;
        foreach (var minute in new[] { 0, 5, 29, 30 }) await recovered.RunAt(At(18, 7, minute));
        Assert.Single(recovered.Outbox.Sent);

        await using var skipped = await new Morning().Start();
        await skipped.Listings("Family swim");
        skipped.Outbox.Failures = 1;
        await skipped.RunAt(At(18, 7, 0));
        await skipped.RunAt(At(18, 7, 31));
        Assert.Empty(skipped.Outbox.Sent);
    }

    [Fact]
    public async Task AQuietDaySendsNothing()
    {
        await using var morning = await new Morning().Start();

        await morning.RunAt(At(18, 7, 0));

        Assert.Empty(morning.Outbox.Sent);
    }

    [Fact]
    public async Task TheEmailCarriesWhatTodayShowsWithNoNameInTheSubject()
    {
        await using var morning = await new Morning().Start();
        await morning.Listings("Family swim", "Open skate <&>");

        await morning.RunAt(At(18, 7, 0));
        var today = (await morning.Browser.GetFromJsonAsync<OutingDay>("/api/today"))!;
        var mail = Assert.Single(morning.Outbox.Sent);

        Assert.Equal(2, today.Picks.Length);
        Assert.Equal("Today: " + today.Picks[0].Title, mail.Subject);
        Assert.Equal($"{today.Picks[0].When} · {today.Picks[0].Venue}", mail.Preheader);
        foreach (var part in new[] { mail.Subject, mail.Preheader })
        {
            Assert.DoesNotContain("Maya", part);
            Assert.DoesNotContain("Leo", part);
            Assert.DoesNotContain(today.Picks[0].Reason, part);
        }
        Assert.Contains("Two good things today, Maya.", mail.Text);
        foreach (var pick in today.Picks)
            foreach (var words in new[] { pick.Title, $"{pick.When} · {pick.Travel} · {pick.Price}", pick.Venue, pick.Reason, pick.Url })
            {
                Assert.Contains(words, mail.Text);
                Assert.Contains(words, System.Net.WebUtility.HtmlDecode(mail.Html));
            }
        foreach (var words in new[] { "Friday 18 December", "See the details", "Plans can change. Open Oggio for the latest.", "Open Oggio",
            "https://oggio.ca/today", "You get this because you turned on Oggio’s morning email.", "Unsubscribe", "Change in My Account",
            "https://oggio.ca/account" })
        {
            Assert.Contains(words, mail.Text);
            Assert.Contains(words, System.Net.WebUtility.HtmlDecode(mail.Html));
        }
        Assert.DoesNotContain("<&>", mail.Html);
        // The wordmark is all there is to fetch, from the same address for everyone. Nothing is rewritten: the only links are the
        // listings, Oggio's own pages and the unsubscribe link.
        Assert.DoesNotMatch("<link|url\\(|@import|srcset|background=", mail.Html);
        string[] All(string attribute) =>
            [.. Regex.Matches(mail.Html, attribute + "=\"([^\"]+)\"").Select(m => System.Net.WebUtility.HtmlDecode(m.Groups[1].Value))];
        Assert.Equal(["https://oggio.ca/mail/logo.png", "https://oggio.ca/mail/logo-dark.png"], All("src"));
        var links = All("href");
        var unsubscribe = mail.Headers["List-Unsubscribe"].Trim('<', '>');
        Assert.All(links, link => Assert.Contains(link,
            today.Picks.Select(p => p.Url).Concat(["https://oggio.ca", "https://oggio.ca/today", "https://oggio.ca/account", unsubscribe])));
        Assert.Contains(unsubscribe, links);
        Assert.Contains(unsubscribe, mail.Text);
        Assert.StartsWith("https://oggio.ca/unsubscribe?t=", unsubscribe);
        Assert.Equal("List-Unsubscribe=One-Click", mail.Headers["List-Unsubscribe-Post"]);
        // An inbox fills what is left of its line from the body. It finds only blanks (L2-189 criterion 3).
        var hidden = Regex.Match(System.Net.WebUtility.HtmlDecode(mail.Html), "<div style=\"display:none[^>]*>(.*?)</div>").Groups[1].Value;
        Assert.StartsWith(mail.Preheader, hidden);
        Assert.Matches("^[\\u2007\\uFEFF\\u034F ]{200,}$", hidden[mail.Preheader.Length..]);

        // The link in the email works without a session.
        using var mailApp = morning.Site.Browser();
        (await mailApp.PostAsync(new Uri(unsubscribe).PathAndQuery, null)).EnsureSuccessStatusCode();
        await morning.Checked(19, "Family swim");
        await morning.RunAt(At(19, 7, 0));
        Assert.Single(morning.Outbox.Sent);
    }

    [Fact]
    public async Task ALaterSignInWithANewAddressMovesTheEmail()
    {
        await using var morning = await new Morning().Start();
        await morning.Listings("Family swim");
        using var again = morning.Site.Browser();
        await morning.Site.SignIn(again, Maya with { Email = "maya.new@example.test" });

        await morning.RunAt(At(18, 7, 0));

        Assert.Equal("maya.new@example.test", Assert.Single(morning.Outbox.Sent).To);
    }

    [Theory]
    // A time the spring change skips goes at the first minute after the gap.
    [InlineData("2027-03-14", "02:30", "2027-03-14T03:00:00-04:00")]
    // A time the autumn change repeats is the first of the two.
    [InlineData("2026-11-01", "01:30", "2026-11-01T01:30:00-04:00")]
    [InlineData("2027-03-14", "07:00", "2027-03-14T07:00:00-04:00")]
    [InlineData("2026-12-18", "07:00", "2026-12-18T07:00:00-05:00")]
    public void TheChosenTimeIsTheHouseholdsLocalTime(string date, string time, string expected) =>
        Assert.Equal(DateTimeOffset.Parse(expected, System.Globalization.CultureInfo.InvariantCulture),
            MorningEmailJob.SendAt(DateOnly.Parse(date, System.Globalization.CultureInfo.InvariantCulture),
                TimeOnly.Parse(time, System.Globalization.CultureInfo.InvariantCulture), Toronto));
}
