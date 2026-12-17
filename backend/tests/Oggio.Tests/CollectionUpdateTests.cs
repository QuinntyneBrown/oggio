// Acceptance Test
// Traces to: L2-336, L2-337, L2-338, L2-339, L2-340
// Description: Confirmed subscribers hear of a collection's new events when its time comes, once each, and only while there is something new.
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Oggio.Api.Email;
using Oggio.Api.Share;
using Oggio.Application;
using Oggio.Application.Collections;
using Oggio.Domain;
using Oggio.Infrastructure;
using Oggio.Infrastructure.Collections;

namespace Oggio.Tests;

public sealed class CollectionUpdateTests : IAsyncLifetime
{
    private sealed class Stored(Listing[] data) : FakeListings(data), IListings
    {
        private readonly EventInventory inventory = new(data, []) { Upcoming = new([.. data.Select(item => new KnownEvent(item, item.Start))]) };
        Task<EventInventory> IListings.ReadInventory(CancellationToken token) => Task.FromResult(inventory);
    }

    private static readonly Guid Swims = Guid.NewGuid();
    // Thursday 17 December 2026, 5:00 PM in Toronto.
    private static readonly DateTimeOffset Thursday = new(2026, 12, 17, 22, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset NextThursday = Thursday.AddDays(7);
    private static readonly Listing[] Events = [.. Enumerable.Range(1, 9).Select(n => new Listing("Swim " + n, Thursday.AddDays(40 + n),
        Thursday.AddDays(40 + n).AddHours(1), "Main pool", 43.65, -79.38, "https://example.org/swim-" + n, 0, 0, 120, ["Swimming"], Thursday.AddDays(-2)))];
    private static string Id(int n) => Verification.EventId(Events[n - 1]);

    private readonly ShareSite.Outbox outbox = new();
    private AdminApiTests.Site site = null!;
    private AsyncServiceScope scope;
    private FamilyDb db = null!;

    public async Task InitializeAsync()
    {
        site = new(extend: builder =>
        {
            // No job runs by itself, so a test says when one does.
            builder.UseEnvironment("Testing").UseSetting("Collections:Enabled", "true").UseSetting("Collections:Emails", "true")
                .UseSetting("Email:Delivery", "true").UseSetting("Email:PostalAddress", "1 Test Street, Ottawa")
                .UseSetting("Email:UnsubscribeKey", Convert.ToBase64String(Enumerable.Repeat((byte)9, 32).ToArray()));
            builder.ConfigureTestServices(services => services.AddSingleton<IListings>(new Stored(Events)).AddSingleton<IMailSender>(outbox));
        });
        site.Clock.Set(Thursday.AddDays(-2));
        scope = site.Services.CreateAsyncScope();
        db = scope.ServiceProvider.GetRequiredService<FamilyDb>();
        var row = await db.AdminDocuments.SingleAsync(doc => doc.Id == "catalogue");
        var catalogue = JsonSerializer.Deserialize<Catalogue>(row.Data)!;
        foreach (var item in Events)
        {
            var id = Guid.NewGuid();
            db.AdminPhotos.Add(new() { Id = id, Bytes = [1], ContentType = "image/jpeg" });
            catalogue.Edits[Verification.EventId(item)] = AdminEvent.From(item) with { CoverId = id.ToString("N"), Images = [new(id.ToString("N"), "", "A pool", "", "", "", "")] };
        }
        row.Data = JsonSerializer.Serialize(catalogue);
        db.AdminDocuments.Add(new() { Id = CollectionStore.Id, Data = JsonSerializer.Serialize(Book(new(true, "weekly"), 1, 2)) });
        await db.SaveChangesAsync();
        await Run();
    }

    public async Task DisposeAsync()
    {
        await scope.DisposeAsync();
        await site.DisposeAsync();
    }

    private static CollectionBook Book(CollectionEmails emails, params int[] events)
    {
        var draft = new CollectionDraft("Swims <3", "Warm pools. Every week.", "", "swims", new(Guid.NewGuid().ToString("N"), "A pool", "center"),
            new("picked", [.. events.Select(Id)]), [new("carousel") { Title = "Everything" }, new("signup") { Heading = "Get updates", Text = "We’ll write." }]) { Emails = emails };
        return new()
        {
            Collections = { new(Swims, draft) { Live = draft, PublishedAt = Thursday.AddDays(-9), Version = 3, History = [new("published it", "Sam", Thursday.AddDays(-9))] } },
            Slugs = { ["swims"] = Swims }
        };
    }

    private Task Publish(params int[] events) => Save(Book(new(true, "weekly"), events));

    private async Task Save(CollectionBook book)
    {
        db.ChangeTracker.Clear();
        var row = await db.AdminDocuments.SingleAsync(doc => doc.Id == CollectionStore.Id);
        (row.Data, row.Version) = (JsonSerializer.Serialize(book), Guid.NewGuid());
        await db.SaveChangesAsync();
    }

    private async Task Subscribe(params string[] names)
    {
        var now = site.Clock.GetUtcNow().UtcTicks;
        db.CollectionSubscriptions.AddRange(names.Select(name => new CollectionSubscriptionRow
        {
            Id = Guid.NewGuid(), CollectionId = Swims, Email = name + "@example.test", AddressHash = Hash(name + "@example.test"),
            SourcePage = "https://oggio.ca/c/swims", SignedUpTicks = now, ConfirmSentTicks = now, ConfirmedTicks = now
        }));
        await db.SaveChangesAsync();
        db.ChangeTracker.Clear();
    }

    private string Hash(string email)
    {
        var stops = scope.ServiceProvider.GetRequiredService<ShareStops>();
        return stops.Read(stops.Link(email, Guid.Empty))!.AddressHash;
    }

    private async Task<List<Mail>> Run()
    {
        var before = outbox.Sent.Count;
        await site.Services.GetRequiredService<CollectionUpdateJob>().Run(default);
        return outbox.Sent[before..];
    }

    private Task<List<Mail>> RunAt(DateTimeOffset time)
    {
        site.Clock.Set(time);
        return Run();
    }

    // L2-337 criteria 1, 2 and 3, L2-336 and L2-338 criteria 1 and 2.
    [Fact]
    public async Task ASubscriberHearsOfEachNewEventOnceWhenItsTimeComes()
    {
        await Subscribe("alex");
        site.Clock.Advance(TimeSpan.FromHours(1));
        await Publish(3, 1, 2, 4);
        Assert.Empty(await RunAt(Thursday.AddMinutes(-1)));

        var mail = Assert.Single(await RunAt(Thursday));
        Assert.Equal(("alex@example.test", "2 new in Swims <3", "Warm pools."), (mail.To, mail.Subject, mail.Preheader));
        foreach (var part in new[] { mail.Html, mail.Text })
        {
            Assert.True(part.IndexOf("Swim 3", StringComparison.Ordinal) < part.IndexOf("Swim 4", StringComparison.Ordinal));
            Assert.DoesNotContain("Swim 1", part);
            Assert.DoesNotContain("Swim 2", part);
        }
        Assert.Contains("See all 4 in Swims &lt;3", mail.Html);
        var stop = mail.Headers["List-Unsubscribe"].Trim('<', '>');
        Assert.StartsWith("https://oggio.ca/unsubscribe?t=", stop);
        Assert.Equal("List-Unsubscribe=One-Click", mail.Headers["List-Unsubscribe-Post"]);
        Assert.Contains("Unsubscribe from Swims <3: " + stop, mail.Text);
        var named = System.Text.Encoding.UTF8.GetString(System.Buffers.Text.Base64Url.DecodeFromChars(Uri.UnescapeDataString(stop.Split("t=")[1]).Split('.')[0]));
        var row = await db.CollectionSubscriptions.AsNoTracking().SingleAsync();
        Assert.Equal($"collection.{row.Id:N}.{Thursday.AddDays(90).ToUnixTimeSeconds()}", named);
        Assert.Equal(Thursday.UtcTicks, row.LastSentTicks);

        // Nothing new means no email, that evening or a week later.
        Assert.Empty(await RunAt(Thursday.AddMinutes(1)));
        Assert.Empty(await RunAt(NextThursday));
        await Publish(5, 1, 2, 3, 4);
        Assert.Equal("1 new in Swims <3", Assert.Single(await RunAt(NextThursday.AddDays(7))).Subject);
    }

    // L2-337 criterion 1.
    [Theory]
    [InlineData("added", "2026-12-16T22:00:00Z")]
    [InlineData("weekly", "2026-12-17T22:00:00Z")]
    [InlineData("monthly", "2027-01-04T13:00:00Z")]
    public async Task EachChoiceHasItsTime(string every, string time)
    {
        var at = DateTimeOffset.Parse(time, System.Globalization.CultureInfo.InvariantCulture);
        await Subscribe("alex");
        site.Clock.Set(Thursday.AddDays(-2).AddHours(1));
        await Save(Book(new(true, every), 1, 2, 3));
        Assert.Empty(await Run());
        Assert.Empty(await RunAt(at.AddMinutes(-1)));
        Assert.Single(await RunAt(at));
    }

    // A server that was down for a while still sends, but not hours later.
    [Theory]
    [InlineData(29, 1)]
    [InlineData(31, 0)]
    public async Task ALateStartSendsWithinHalfAnHour(int minutes, int emails)
    {
        await Subscribe("alex");
        await Publish(1, 2, 3);
        site.Clock.Advance(TimeSpan.FromHours(1));
        await Run();
        Assert.Equal(emails, (await RunAt(Thursday.AddMinutes(minutes))).Count);
    }

    // L2-337 criterion 2: each subscriber's own last email, or the time they confirmed, decides.
    [Fact]
    public async Task EachSubscriberHearsOnlyOfWhatJoinedSinceTheyCame()
    {
        await Subscribe("alex");
        site.Clock.Advance(TimeSpan.FromHours(1));
        await Publish(1, 2, 3);
        await Run();
        site.Clock.Advance(TimeSpan.FromHours(1));
        await Subscribe("sam");
        site.Clock.Advance(TimeSpan.FromHours(1));
        Assert.Equal("alex@example.test", Assert.Single(await RunAt(Thursday)).To);

        // One that leaves and comes back is not new again.
        await Publish(1, 2);
        await RunAt(Thursday.AddDays(1));
        await Publish(1, 2, 3, 4);
        var mails = await RunAt(NextThursday);
        Assert.Equal(["alex@example.test", "sam@example.test"], mails.Select(mail => mail.To).Order());
        Assert.All(mails, mail => Assert.Equal("1 new in Swims <3", mail.Subject));
    }

    // An event that has ended, or that nobody can see any more, is not news.
    [Fact]
    public async Task NothingGoesWhenTheNewEventIsGoneAgain()
    {
        await Subscribe("alex");
        site.Clock.Advance(TimeSpan.FromHours(1));
        await Publish(1, 2, 3);
        await Run();
        await Publish(1, 2);
        Assert.Empty(await RunAt(Thursday));
        Assert.Empty(await db.CollectionSends.ToArrayAsync());

        await Publish(1, 2, 4);
        await RunAt(Events[8].End);
        Assert.Empty(await db.CollectionMembers.ToArrayAsync());
    }

    // L2-337 criteria 3 and 4.
    [Fact]
    public async Task TwoServersPlanAndSendOnce()
    {
        await Subscribe("alex", "sam");
        site.Clock.Advance(TimeSpan.FromHours(1));
        await Publish(1, 2, 3);
        site.Clock.Set(Thursday);
        var other = new CollectionUpdateJob(site.Services.GetRequiredService<IServiceScopeFactory>(), site.Clock,
            site.Services.GetRequiredService<Microsoft.Extensions.Configuration.IConfiguration>(),
            Microsoft.Extensions.Logging.Abstractions.NullLogger<CollectionUpdateJob>.Instance);
        await Task.WhenAll(Run(), other.Run(default));
        site.Clock.Advance(TimeSpan.FromMinutes(1));
        await Task.WhenAll(Run(), other.Run(default));
        Assert.Equal(["alex@example.test", "sam@example.test"], outbox.Sent.Select(mail => mail.To).Order());
        Assert.Equal(2, (await db.CollectionMailings.SingleAsync()).Emails);
    }

    // L2-337 criterion 4.
    [Fact]
    public async Task ATemporaryRefusalIsTriedForHalfAnHourAndAnUnclearOneNever()
    {
        await Subscribe("alex");
        site.Clock.Advance(TimeSpan.FromHours(1));
        await Publish(1, 2, 3);
        var tries = 0;
        outbox.Answer = _ => { tries++; return new TransientMailException(); };
        for (var minute = 0; minute <= 60; minute++) await RunAt(Thursday.AddMinutes(minute));
        Assert.Equal((6, ShareState.Failed), (tries, (await db.CollectionSends.AsNoTracking().SingleAsync()).State));
        Assert.Null((await db.CollectionSubscriptions.AsNoTracking().SingleAsync()).LastSentTicks);

        // What was never delivered is still news a week later.
        outbox.Answer = _ => { tries++; return new InvalidOperationException(); };
        for (var minute = 0; minute <= 60; minute++) await RunAt(NextThursday.AddMinutes(minute));
        Assert.Equal(7, tries);
    }

    // L2-337 criterion 5: 1,200 emails within 2 hours, and nobody who is confirming waits behind them.
    [Fact]
    public async Task ALongListGoesOutInTimeAndLeavesRoomForOthers()
    {
        await Subscribe([.. Enumerable.Range(0, 1200).Select(n => "reader" + n)]);
        site.Clock.Advance(TimeSpan.FromHours(1));
        await Publish(1, 2, 3);
        Assert.Equal(15, (await RunAt(Thursday)).Count);
        var visitor = site.CreateClient(new() { BaseAddress = new("https://localhost") });
        Assert.Equal(HttpStatusCode.Accepted, (await visitor.PostAsJsonAsync("/api/collections/swims/signups", new { email = "new@example.test" })).StatusCode);
        Assert.Equal("new@example.test", Assert.Single(await Run()).To);

        for (var minute = 1; minute < 120 && outbox.Sent.Count < 1201; minute++) await RunAt(Thursday.AddMinutes(minute));
        Assert.Equal(1201, outbox.Sent.Select(mail => mail.To).Distinct().Count());
        Assert.Equal(1201, outbox.Sent.Count);
        Assert.True(site.Clock.GetUtcNow() - Thursday <= TimeSpan.FromMinutes(81));
    }

    // L2-337 criterion 6 and L2-338 criterion 5: an email that waits is stopped by whatever happens first.
    [Theory]
    [InlineData("unpublished")]
    [InlineData("off")]
    [InlineData("stopped")]
    [InlineData("left")]
    public async Task AWaitingEmailStopsWithItsReason(string reason)
    {
        await Subscribe("alex");
        site.Clock.Advance(TimeSpan.FromHours(1));
        await Publish(1, 2, 3);
        outbox.Answer = _ => new TransientMailException();
        await RunAt(Thursday);
        outbox.Answer = _ => null;
        var book = Book(new(reason != "off", "weekly"), 1, 2, 3);
        if (reason == "unpublished") book.Collections[0] = book.Collections[0] with { Live = null, PublishedAt = null };
        if (reason is "unpublished" or "off") await Save(book);
        if (reason == "stopped")
        {
            var stops = scope.ServiceProvider.GetRequiredService<ShareStops>();
            await stops.Save(stops.Read(stops.Link("alex@example.test", Guid.Empty))!, default);
        }
        if (reason == "left") await db.CollectionSubscriptions.ExecuteDeleteAsync();
        Assert.Empty(await RunAt(Thursday.AddMinutes(1)));
        // A stopped or departed subscriber takes their waiting email with them.
        Assert.Equal(reason is "left" or "stopped" ? [] : [ShareState.Skipped], await db.CollectionSends.AsNoTracking().Select(x => x.State).ToArrayAsync());
        // Nor is another planned.
        if (reason != "left" && reason != "stopped") Assert.Empty(await RunAt(NextThursday));
    }

    private HttpClient Visitor() => site.CreateClient(new() { BaseAddress = new("https://localhost") });
    private string StopLink(Guid subscription) =>
        Uri.EscapeDataString(scope.ServiceProvider.GetRequiredService<CollectionTokens>().Unsubscribe(subscription));

    // L2-338 criteria 2, 3, 4 and 7.
    [Fact]
    public async Task TheStopLinkChangesNothingUntilItIsPostedAndThenTheAddressIsGone()
    {
        await Subscribe("alex", "sam");
        site.Clock.Advance(TimeSpan.FromHours(1));
        await Publish(1, 2, 3);
        outbox.Answer = _ => new TransientMailException();
        await RunAt(Thursday);
        outbox.Answer = _ => null;
        var alex = (await db.CollectionSubscriptions.AsNoTracking().SingleAsync(x => x.Email == "alex@example.test")).Id;
        var link = StopLink(alex);
        var visitor = Visitor();

        var page = await visitor.GetAsync("/api/unsubscribe?t=" + link);
        Assert.Equal("no-store", page.Headers.CacheControl!.ToString());
        Assert.Equal("no-referrer", Assert.Single(page.Headers.GetValues("Referrer-Policy")));
        var shown = await page.Content.ReadAsStringAsync();
        Assert.DoesNotContain("alex", shown);
        var details = JsonDocument.Parse(shown).RootElement;
        Assert.Equal(("collection", "Swims <3", "swims"), (details.GetProperty("kind").GetString(), details.GetProperty("name").GetString(), details.GetProperty("slug").GetString()));
        Assert.Equal(2, await db.CollectionSubscriptions.CountAsync());

        // A mail app posts the link alone, maybe twice.
        for (var press = 0; press < 2; press++)
            Assert.Equal(HttpStatusCode.OK, (await visitor.PostAsync("/unsubscribe?t=" + link, new FormUrlEncodedContent([new("List-Unsubscribe", "One-Click")]))).StatusCode);
        Assert.Equal("sam@example.test", (await db.CollectionSubscriptions.AsNoTracking().SingleAsync()).Email);
        Assert.Equal("sam@example.test", Assert.Single(await RunAt(Thursday.AddMinutes(1))).To);
        // Nothing is left to name, so the page says the link has ended.
        Assert.Equal(HttpStatusCode.NotFound, (await visitor.GetAsync("/api/unsubscribe?t=" + link)).StatusCode);
    }

    // L2-338 criteria 4 and 7.
    [Fact]
    public async Task AnUnpublishedCollectionCanStillBeStoppedAndAnOldOrChangedLinkCannot()
    {
        await Subscribe("alex");
        var id = (await db.CollectionSubscriptions.AsNoTracking().SingleAsync()).Id;
        var link = StopLink(id);
        var visitor = Visitor();
        Assert.Equal(HttpStatusCode.NotFound, (await visitor.GetAsync("/api/unsubscribe?t=x" + link)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await visitor.PostAsync("/unsubscribe?t=x" + link, null)).StatusCode);

        var book = Book(new(true, "weekly"), 1, 2);
        book.Collections[0] = book.Collections[0] with { Live = null, PublishedAt = null };
        await Save(book);
        var details = await visitor.GetFromJsonAsync<JsonElement>("/api/unsubscribe?t=" + link);
        Assert.Equal(("Swims <3", JsonValueKind.Null), (details.GetProperty("name").GetString(), details.GetProperty("slug").ValueKind));

        site.Clock.Advance(TimeSpan.FromDays(91));
        Assert.Equal(HttpStatusCode.NotFound, (await visitor.PostAsync("/unsubscribe?t=" + link, null)).StatusCode);
        Assert.Equal(1, await db.CollectionSubscriptions.CountAsync());
    }

    // L2-338 criterion 5 and L2-340 criterion 3.
    [Fact]
    public async Task StoppingEveryOggioEmailEndsEachSubscriptionOfThatAddressAlone()
    {
        await Subscribe("alex", "sam");
        var stops = scope.ServiceProvider.GetRequiredService<ShareStops>();
        var link = Uri.EscapeDataString(stops.Link("alex@example.test", Guid.Empty));
        var visitor = Visitor();
        Assert.Equal(HttpStatusCode.OK, (await visitor.PostAsync("/unsubscribe?t=" + link, null)).StatusCode);
        Assert.Equal("sam@example.test", (await db.CollectionSubscriptions.AsNoTracking().SingleAsync()).Email);
    }

    // L2-339 criteria 2 and 5, and L2-340 criterion 3.
    [Fact]
    public async Task TheTeamsWordsGoOnceAndTheTabSaysWhenTheyWent()
    {
        var admin = site.Browser();
        async Task<(string Headline, string Intro, bool Unpublished, int Version)> Editor()
        {
            var detail = await admin.GetFromJsonAsync<JsonElement>($"/api/admin/collections/{Swims}");
            var emails = detail.GetProperty("emails");
            return (emails.GetProperty("headline").GetString()!, emails.GetProperty("intro").GetString()!, detail.GetProperty("unpublished").GetBoolean(), detail.GetProperty("version").GetInt32());
        }
        async Task<(string? Sent, int New)> Tab()
        {
            var summary = await admin.GetFromJsonAsync<JsonElement>($"/api/admin/collections/{Swims}/email");
            return (summary.GetProperty("lastSent").GetString(), summary.GetProperty("new").GetInt32());
        }
        await Subscribe("alex");
        site.Clock.Advance(TimeSpan.FromHours(1));
        var words = new CollectionEmails(true, "weekly") { Headline = "Jump in", Intro = "New pools. Bring a towel.", SetAt = site.Clock.GetUtcNow() };
        await Save(Book(words, 1, 2, 3));
        await site.SignIn(admin, "owner@example.org");
        Assert.Equal((null, 3), await Tab());

        var mail = Assert.Single(await RunAt(Thursday));
        Assert.Contains(">Jump in</h1>", mail.Html);
        Assert.Equal("New pools.", mail.Preheader);
        await site.SignIn(admin, "owner@example.org");
        Assert.Equal((DateTimeOffset.Parse((await Tab()).Sent!, System.Globalization.CultureInfo.InvariantCulture), 0), (Thursday, (await Tab()).New));
        Assert.Equal(("", "", false, 3), await Editor());
        // A test has nothing to show either.
        Assert.Equal(HttpStatusCode.Conflict, (await admin.PostAsync($"/api/admin/collections/{Swims}/email/test", null)).StatusCode);

        await Save(Book(words, 1, 2, 3, 4));
        var next = Assert.Single(await RunAt(NextThursday));
        Assert.DoesNotContain("Jump in", next.Html);
        Assert.Contains(">1 new in Swims &lt;3</h1>", next.Html);

        await site.SignIn(admin, "owner@example.org");
        (await admin.DeleteAsync($"/api/admin/collections/{Swims}?version=3")).EnsureSuccessStatusCode();
        Assert.Equal((0, 0, 0, 0), (await db.CollectionSubscriptions.CountAsync(), await db.CollectionSends.CountAsync(),
            await db.CollectionMembers.CountAsync(), await db.CollectionMailings.CountAsync()));
    }

    // Words nobody got are kept for the next email.
    [Fact]
    public async Task WordsWaitForAnEmailThatGoesToSomebody()
    {
        await Save(Book(new(true, "weekly") { Headline = "Jump in", SetAt = site.Clock.GetUtcNow() }, 1, 2));
        await RunAt(Thursday);
        await Subscribe("alex");
        site.Clock.Advance(TimeSpan.FromHours(1));
        await Save(Book(new(true, "weekly") { Headline = "Jump in", SetAt = Thursday.AddDays(-2) }, 1, 2, 3));
        Assert.Contains(">Jump in</h1>", Assert.Single(await RunAt(NextThursday)).Html);
    }
}
