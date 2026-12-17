// Acceptance Test
// Traces to: L2-336, L2-337, L2-339, L2-341
// Description: An admin turns a collection's email updates on or off, chooses how often they go, writes the next one and sends it to themselves.
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Oggio.Api.Email;
using Oggio.Application;
using Oggio.Application.Collections;
using Oggio.Domain;
using Oggio.Infrastructure;

namespace Oggio.Tests;

public sealed class AdminCollectionEmailsTests
{
    private const string Path = "/api/admin/collections";
    private sealed class Stored(Listing[] data) : FakeListings(data), IListings
    {
        private readonly EventInventory inventory = new(data, []) { Upcoming = new([.. data.Select(item => new KnownEvent(item, item.Start))]) };
        Task<EventInventory> IListings.ReadInventory(CancellationToken token) => Task.FromResult(inventory);
    }
    private sealed class Sender(bool ready) : IMailSender
    {
        public bool Ready => ready;
        public List<Mail> Sent { get; } = [];
        public bool Busy { get; set; }
        public Task Send(Mail mail, CancellationToken token)
        {
            if (Busy) throw new TransientMailException();
            Sent.Add(mail);
            return Task.CompletedTask;
        }
    }

    private static Sender Outbox(AdminApiTests.Site site) => (Sender)site.Services.GetRequiredService<IMailSender>();

    // The site's clock starts on Friday 18 December 2026, 4:30 PM in Toronto.
    private static readonly DateTimeOffset Now = new(2026, 12, 18, 21, 30, 0, TimeSpan.Zero);
    private static readonly Listing[] Events = [.. Enumerable.Range(1, 8).Select(n => new Listing("Swim " + n, Now.AddDays(n),
        Now.AddDays(n).AddHours(1), "Main pool", 43.65, -79.38, "https://example.org/swim-" + n, 0, 0, 120, ["Swimming"], Now))];

    private static readonly string[] Needed = ["Collections:Emails", "Email:Delivery", "Email:PostalAddress", "Email:UnsubscribeKey"];

    private static AdminApiTests.Site Site(string? missing = null, bool sender = true) => new(extend: builder =>
    {
        builder.UseSetting("Collections:Enabled", "true");
        foreach (var setting in Needed.Where(setting => setting != missing))
            builder.UseSetting(setting, setting switch
            {
                "Email:PostalAddress" => "1 Test Street, Ottawa",
                "Email:UnsubscribeKey" => Convert.ToBase64String(Enumerable.Repeat((byte)9, 32).ToArray()),
                _ => "true"
            });
        builder.ConfigureTestServices(services => services.AddSingleton<IListings>(new Stored(Events))
            .AddSingleton<IMailSender>(new Sender(sender)));
    });

    private static async Task<(HttpClient Admin, Guid Id)> Open(AdminApiTests.Site site)
    {
        var admin = site.Browser();
        await site.SignIn(admin, "owner@example.org");
        await using (var scope = site.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<FamilyDb>();
            var row = await db.AdminDocuments.SingleAsync(doc => doc.Id == "catalogue");
            var catalogue = JsonSerializer.Deserialize<Catalogue>(row.Data)!;
            foreach (var item in Events)
            {
                var id = Guid.NewGuid();
                var photo = id.ToString("N");
                db.AdminPhotos.Add(new() { Id = id, Bytes = [1], ContentType = "image/jpeg" });
                catalogue.Edits[Verification.EventId(item)] = AdminEvent.From(item) with { CoverId = photo, Images = [new(photo, "", "A pool", "", "", "", "")] };
            }
            row.Data = JsonSerializer.Serialize(catalogue);
            await db.SaveChangesAsync();
        }
        var made = await (await admin.PostAsJsonAsync(Path, new { name = "Swims" })).Content.ReadFromJsonAsync<JsonElement>();
        return (admin, made.GetProperty("id").GetGuid());
    }

    private static Task<HttpResponseMessage> Save(HttpClient admin, Guid id, int version, object? emails, params string[] eventIds) =>
        admin.PutAsJsonAsync($"{Path}/{id}", new
        {
            version, name = "Swims", tagline = "", intro = "", slug = "swims", hero = (object?)null, eventIds,
            sections = AdminCollectionSectionsTests.Made, emails
        });

    private static object Emails(bool on = true, string every = "added", string headline = "", string intro = "") => new { on, every, headline, intro };

    private static async Task<JsonElement> Json(HttpResponseMessage response)
    {
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return await response.Content.ReadFromJsonAsync<JsonElement>();
    }

    private static (bool On, string Every, string Headline, string Intro) Read(JsonElement detail)
    {
        var emails = detail.GetProperty("emails");
        return (emails.GetProperty("on").GetBoolean(), emails.GetProperty("every").GetString()!,
            emails.GetProperty("headline").GetString()!, emails.GetProperty("intro").GetString()!);
    }

    private static async Task<JsonElement[]> Rows(HttpClient admin) =>
        [.. (await admin.GetFromJsonAsync<JsonElement>(Path)).GetProperty("rows").EnumerateArray()];

    // L2-339 criteria 1, 2, 3 and 8.
    [Fact]
    public async Task ANewCollectionHasUpdatesOnAndNobodyYet()
    {
        await using var site = Site();
        var (admin, id) = await Open(site);
        var detail = await admin.GetFromJsonAsync<JsonElement>($"{Path}/{id}");
        Assert.Equal((true, "added", "", ""), Read(detail));
        Assert.True(detail.GetProperty("emailsReady").GetBoolean());
        Assert.Equal(0, Assert.Single(await Rows(admin)).GetProperty("subscribers").GetInt32());

        var summary = await admin.GetFromJsonAsync<JsonElement>($"{Path}/{id}/email");
        Assert.Equal(["subscribers", "thisWeek", "lastSent", "weekly", "monthly", "new", "events"], summary.EnumerateObject().Select(part => part.Name));
        Assert.Equal((0, 0, 0), (summary.GetProperty("subscribers").GetInt32(), summary.GetProperty("thisWeek").GetInt32(), summary.GetProperty("new").GetInt32()));
        Assert.Equal(JsonValueKind.Null, summary.GetProperty("lastSent").ValueKind);
        // Thursday at 17:00 and the first Monday of January at 08:00, in Toronto.
        Assert.Equal(new DateTimeOffset(2026, 12, 24, 22, 0, 0, TimeSpan.Zero), summary.GetProperty("weekly").GetDateTimeOffset());
        Assert.Equal(new DateTimeOffset(2027, 1, 4, 13, 0, 0, TimeSpan.Zero), summary.GetProperty("monthly").GetDateTimeOffset());
    }

    // L2-339 criteria 4 and 5.
    [Fact]
    public async Task TheNextEmailListsWhatWouldGoNowAndIsSavedWithTheRest()
    {
        await using var site = Site();
        var (admin, id) = await Open(site);
        string[] all = [.. Events.Select(Verification.EventId).Reverse()];
        var saved = await Json(await Save(admin, id, 1, Emails(every: "weekly", headline: " Jump in ", intro: " New pools.\r\nAnd slides. "), all));
        Assert.Equal((true, "weekly", "Jump in", "New pools.\nAnd slides."), Read(saved));
        Assert.Equal("changed the events and email updates", saved.GetProperty("history")[0].GetProperty("summary").GetString());

        var summary = await admin.GetFromJsonAsync<JsonElement>($"{Path}/{id}/email");
        Assert.Equal(8, summary.GetProperty("new").GetInt32());
        Assert.Equal(all[..6], summary.GetProperty("events").EnumerateArray().Select(item => item.GetProperty("id").GetString()));

        // The same choices again change nothing, and a save that does not name them keeps them.
        Assert.Equal(2, (await Json(await Save(admin, id, 2, Emails(every: "weekly", headline: "Jump in", intro: "New pools.\nAnd slides."), all)))
            .GetProperty("version").GetInt32());
        Assert.Equal((true, "weekly", "Jump in", "New pools.\nAnd slides."), Read(await Json(await Save(admin, id, 2, null))));
    }

    // L2-339 criterion 6.
    [Fact]
    public async Task TurnedOffTheListReadsEmailsOff()
    {
        await using var site = Site();
        var (admin, id) = await Open(site);
        var saved = await Json(await Save(admin, id, 1, Emails(on: false)));
        Assert.Equal("changed the email updates", saved.GetProperty("history")[0].GetProperty("summary").GetString());
        Assert.Equal(JsonValueKind.Null, Assert.Single(await Rows(admin)).GetProperty("subscribers").ValueKind);
    }

    // L2-339 criterion 7.
    [Theory]
    [InlineData("Collections:Emails")]
    [InlineData("Email:Delivery")]
    [InlineData("Email:PostalAddress")]
    [InlineData("Email:UnsubscribeKey")]
    [InlineData("sender")]
    public async Task UpdatesWaitForEverythingOnTheServer(string missing)
    {
        await using var site = Site(missing, missing != "sender");
        var (admin, id) = await Open(site);
        var detail = await admin.GetFromJsonAsync<JsonElement>($"{Path}/{id}");
        Assert.False(detail.GetProperty("emailsReady").GetBoolean());
        Assert.Equal((true, "added", "", ""), Read(detail));
        Assert.Equal(JsonValueKind.Null, Assert.Single(await Rows(admin)).GetProperty("subscribers").ValueKind);
    }

    // L2-341 criteria 1 and 2.
    [Fact]
    public async Task EachChoiceIsCheckedAgain()
    {
        await using var site = Site();
        var (admin, id) = await Open(site);
        foreach (var (emails, field, detail) in new[]
        {
            (Emails(every: "hourly"), "every", "Choose how often updates go."),
            (Emails(headline: new('a', 81)), "headline", "Use up to 80 characters."),
            (Emails(intro: new('a', 301)), "mailIntro", "Use up to 300 characters.")
        })
        {
            var refused = await Save(admin, id, 1, emails);
            Assert.Equal(HttpStatusCode.BadRequest, refused.StatusCode);
            var problem = await refused.Content.ReadFromJsonAsync<JsonElement>();
            Assert.Equal((field, detail), (problem.GetProperty("field").GetString(), problem.GetProperty("detail").GetString()));
        }
        Assert.Equal(HttpStatusCode.BadRequest, (await Save(admin, id, 1, new { on = true, every = "added", headline = "", intro = "", sentTo = "x" })).StatusCode);
        await Json(await Save(admin, id, 1, Emails(headline: new('a', 80), intro: new('a', 300))));

        Assert.Equal(HttpStatusCode.NotFound, (await admin.GetAsync($"{Path}/{Guid.NewGuid()}/email")).StatusCode);
        using var visitor = site.Browser();
        Assert.Equal(HttpStatusCode.Unauthorized, (await visitor.GetAsync($"{Path}/{id}/email")).StatusCode);
    }

    private static Task<HttpResponseMessage> Test(HttpClient admin, Guid id) => admin.PostAsync($"{Path}/{id}/email/test", null);

    // L2-336 criteria 3, 4, 7 and 9, L2-337 criterion 7 and L2-339 criterion 5.
    [Fact]
    public async Task ATestIsTheNextEmailAndGoesToTheAdminOnly()
    {
        await using var site = Site();
        var (admin, id) = await Open(site);
        string[] all = [.. Events.Select(Verification.EventId)];
        await Json(await Save(admin, id, 1, Emails(every: "weekly", headline: "Jump <in>", intro: "New pools are open. Bring a towel."), all));
        var before = await admin.GetStringAsync($"{Path}/{id}");
        Assert.Equal(HttpStatusCode.Accepted, (await Test(admin, id)).StatusCode);

        var mail = Assert.Single(Outbox(site).Sent);
        Assert.Equal(("owner@example.org", "[Test] 8 new in Swims", "New pools are open."), (mail.To, mail.Subject, mail.Preheader));
        Assert.Empty(mail.Headers);
        Assert.Contains("Jump &lt;in&gt;", mail.Html);
        Assert.Contains("updates (every Thursday).", mail.Html);
        Assert.Contains("SAT 19 DEC · 4:30 PM", mail.Html);
        Assert.Contains("1 Test Street, Ottawa", mail.Html);
        // The collection has no hero, and only six events fit.
        Assert.DoesNotContain("/images/collections/", mail.Html);
        foreach (var part in new[] { mail.Html, mail.Text })
        {
            Assert.Contains("Swim 6", part);
            Assert.DoesNotContain("Swim 7", part);
            Assert.Contains("See all 8 in Swims", part);
        }
        Assert.Contains("Jump <in>", mail.Text);
        Assert.Equal(before, await admin.GetStringAsync($"{Path}/{id}"));
    }

    // L2-337 criteria 5 and 7.
    [Fact]
    public async Task OnlyFiveTestsGoInAnHour()
    {
        await using var site = Site();
        var (admin, id) = await Open(site);
        await Json(await Save(admin, id, 1, Emails(), Verification.EventId(Events[0])));
        for (var i = 0; i < 5; i++) Assert.Equal(HttpStatusCode.Accepted, (await Test(admin, id)).StatusCode);
        var refused = await Test(admin, id);
        Assert.Equal(HttpStatusCode.TooManyRequests, refused.StatusCode);
        Assert.NotNull(refused.Headers.RetryAfter);
        Assert.Equal(5, Outbox(site).Sent.Count);
    }

    [Fact]
    public async Task ATestThatCannotGoSaysWhy()
    {
        await using (var off = Site("Collections:Emails"))
        {
            var (admin, id) = await Open(off);
            await Json(await Save(admin, id, 1, Emails(), Verification.EventId(Events[0])));
            Assert.Equal(HttpStatusCode.Conflict, (await Test(admin, id)).StatusCode);
            Assert.Empty(Outbox(off).Sent);
        }
        await using var site = Site();
        var (owner, empty) = await Open(site);
        var refused = await Test(owner, empty);
        Assert.Equal(HttpStatusCode.Conflict, refused.StatusCode);
        Assert.Equal("There is nothing new to send yet.", (await refused.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("detail").GetString());
        Assert.Equal(HttpStatusCode.NotFound, (await Test(owner, Guid.NewGuid())).StatusCode);

        await Json(await Save(owner, empty, 1, Emails(), Verification.EventId(Events[0])));
        Outbox(site).Busy = true;
        Assert.Equal(HttpStatusCode.ServiceUnavailable, (await Test(owner, empty)).StatusCode);
    }

    // L2-336 criteria 2 and 8: until it is published, a hero has no address that a mail app can open.
    [Fact]
    public async Task TheHeroShowsOnceThePageIsPublished()
    {
        await using var site = Site();
        var (admin, id) = await Open(site);
        var photo = (await admin.GetFromJsonAsync<JsonElement>($"{Path}/heroes"))[0].GetProperty("photoId").GetString()!;
        object Body(int version) => new
        {
            version, name = "Swims", tagline = "Warm pools", intro = "", slug = "swims", hero = new { photoId = photo, alt = "A pool", focus = "top" },
            eventIds = new[] { Verification.EventId(Events[0]) }, sections = AdminCollectionSectionsTests.Made, emails = Emails()
        };
        var saved = await Json(await admin.PutAsJsonAsync($"{Path}/{id}", Body(1)));
        Assert.Equal(HttpStatusCode.Accepted, (await Test(admin, id)).StatusCode);
        await Json(await admin.PostAsJsonAsync($"{Path}/{id}/publish", Body(saved.GetProperty("version").GetInt32())));
        Assert.Equal(HttpStatusCode.Accepted, (await Test(admin, id)).StatusCode);

        var sent = Outbox(site).Sent;
        Assert.DoesNotContain("/images/collections/", sent[0].Html);
        Assert.Contains($"src=\"https://oggio.ca/images/collections/{photo}/top/email.jpg\" alt=\"A pool\"", sent[1].Html);
        Assert.Contains("href=\"https://oggio.ca/c/swims\"", sent[1].Html);
        // Without a headline the subject is one, and the tagline is the intro.
        Assert.Contains(">1 new in Swims</h1>", sent[1].Html);
        Assert.Equal("Warm pools", sent[1].Preheader);
    }
}
