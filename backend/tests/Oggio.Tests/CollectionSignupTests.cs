// Acceptance Test
// Traces to: L2-335, L2-339, L2-340, L2-341
// Description: Anyone signs an address up for a collection's emails and confirms it from that inbox. Answers never say who signed up, and links hold no address.
using System.Diagnostics;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using OpenTelemetry.Trace;
using Oggio.Api.Email;
using Oggio.Api.Share;
using Oggio.Application.Collections;
using Oggio.Infrastructure;
using Oggio.Infrastructure.Collections;

namespace Oggio.Tests;

public sealed class CollectionSignupTests : IAsyncLifetime
{
    private const string Address = "alex@example.test";
    private static readonly Guid Swims = Guid.NewGuid(), Walks = Guid.NewGuid();
    private readonly ShareSite.Outbox outbox = new();
    private readonly LoggingTests.Capture log = new();
    private AdminApiTests.Site site = null!;
    private HttpClient visitor = null!;
    private FamilyDb db = null!;
    private AsyncServiceScope scope;

    public Task InitializeAsync() => Open(true);

    private async Task Open(bool emails)
    {
        site = new(extend: builder =>
        {
            // No job runs by itself, so a test says when one does.
            builder.UseEnvironment("Testing").UseSetting("Collections:Enabled", "true").UseSetting("Collections:Emails", emails ? "true" : "false")
                .UseSetting("Email:Delivery", "true").UseSetting("Email:PostalAddress", "1 Test Street, Ottawa")
                .UseSetting("Email:UnsubscribeKey", Convert.ToBase64String(Enumerable.Repeat((byte)9, 32).ToArray()));
            builder.ConfigureLogging(logging => logging.SetMinimumLevel(LogLevel.Trace).AddProvider(new LoggingTests.CaptureProvider(log)));
            builder.ConfigureTestServices(services =>
            {
                services.AddSingleton<IMailSender>(outbox);
                // The same HTTP attributes as the deployed app, with no exporter.
                services.AddOpenTelemetry().WithTracing(tracing => tracing.AddAspNetCoreInstrumentation());
            });
        });
        visitor = site.CreateClient(new() { BaseAddress = new("https://localhost"), AllowAutoRedirect = false });
        scope = site.Services.CreateAsyncScope();
        db = scope.ServiceProvider.GetRequiredService<FamilyDb>();
        db.AdminDocuments.Add(new() { Id = CollectionStore.Id, Data = JsonSerializer.Serialize(Book()) });
        await db.SaveChangesAsync();
    }

    public async Task DisposeAsync()
    {
        visitor.Dispose();
        await scope.DisposeAsync();
        await site.DisposeAsync();
    }

    private static CollectionBook Book(bool on = true, bool box = true, bool live = true)
    {
        CollectionDraft Draft(string name, string slug) => new(name, "Splash", "Jump in.", slug, new(Guid.NewGuid().ToString("N"), "A pool", "center"),
            new("picked", []), [new("carousel") { Title = "Everything" }, .. box ? new CollectionSection[] { new("signup") { Heading = "Get updates", Text = "We’ll write." } } : []])
            { Emails = new(on, "weekly") };
        StoredCollection Kept(Guid id, CollectionDraft draft) => new(id, draft)
        {
            Live = draft, PublishedAt = new(2026, 12, 1, 12, 0, 0, TimeSpan.Zero), Version = 3,
            History = [new("published it", "Sam", new(2026, 12, 1, 12, 0, 0, TimeSpan.Zero))]
        };
        var swims = Draft("Swims <3", "swims");
        return new()
        {
            Collections =
            {
                Kept(Swims, swims) with { Live = live ? swims : null },
                Kept(Walks, Draft("Walks", "walks"))
            },
            Slugs = { ["swims"] = Swims, ["old-swims"] = Swims, ["walks"] = Walks }
        };
    }

    private async Task Save(CollectionBook book)
    {
        db.ChangeTracker.Clear();
        var row = await db.AdminDocuments.SingleAsync(doc => doc.Id == CollectionStore.Id);
        row.Data = JsonSerializer.Serialize(book);
        row.Version = Guid.NewGuid();
        await db.SaveChangesAsync();
    }

    private Task<HttpResponseMessage> SignUp(string email = Address, string slug = "swims") =>
        visitor.PostAsJsonAsync($"/api/collections/{slug}/signups", new { email });

    private async Task<List<Mail>> Deliver()
    {
        var before = outbox.Sent.Count;
        await site.Services.GetRequiredService<CollectionUpdateJob>().Run(default);
        return outbox.Sent[before..];
    }

    // L2-384 criterion 3: the Collections page says how many follow a collection once someone has confirmed.
    [Fact]
    public async Task TheCollectionsListCountsOnlyConfirmedFollowers()
    {
        async Task<int> Following() => (await visitor.GetFromJsonAsync<JsonElement>("/api/collections")).GetProperty("collections").EnumerateArray()
            .Single(x => x.GetProperty("slug").GetString() == "swims").GetProperty("following").GetInt32();

        Assert.Equal(HttpStatusCode.Accepted, (await SignUp()).StatusCode);
        Assert.Equal(0, await Following());
        db.ChangeTracker.Clear();
        var row = await db.CollectionSubscriptions.SingleAsync();
        row.ConfirmedTicks = site.Clock.GetUtcNow().UtcTicks;
        await db.SaveChangesAsync();
        Assert.Equal(1, await Following());
    }

    private Task<CollectionSubscriptionRow[]> Stored() => db.CollectionSubscriptions.AsNoTracking().OrderBy(x => x.Email).ToArrayAsync();

    private static string LinkIn(Mail mail) =>
        mail.Text.Split('\n').Single(line => line.StartsWith("Confirm my email: ", StringComparison.Ordinal))["Confirm my email: ".Length..];

    private static string Api(string link) => link.Replace("https://oggio.ca/c/", "/api/collections/", StringComparison.Ordinal);

    private static async Task<string[]> Says(HttpResponseMessage response)
    {
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("no-store", response.Headers.CacheControl?.ToString());
        Assert.Equal("noindex", string.Join(", ", response.Headers.GetValues("X-Robots-Tag")));
        return [.. (await response.Content.ReadFromJsonAsync<JsonElement>()).EnumerateObject().Select(x => $"{x.Name}={x.Value}")];
    }

    // L2-335 criteria 4, 7, 8, 9, 10 and 11, and L2-340 criteria 1 and 2.
    [Fact]
    public async Task AnAddressSignsUpAndConfirmsFromItsInbox()
    {
        var answer = await SignUp(" Alex@Example.test ");
        Assert.Equal((HttpStatusCode.Accepted, ""), (answer.StatusCode, await answer.Content.ReadAsStringAsync()));
        var row = Assert.Single(await Stored());
        var now = site.Clock.GetUtcNow().UtcTicks;
        Assert.Equal((Swims, Address, "https://oggio.ca/c/swims", now, now, null, null),
            (row.CollectionId, row.Email, row.SourcePage, row.SignedUpTicks, row.ConfirmSentTicks, row.ConfirmedTicks, row.LastSentTicks));

        var mail = Assert.Single(await Deliver());
        Assert.Equal((Address, "Confirm your Swims <3 updates"), (mail.To, mail.Subject));
        foreach (var words in new[] { "One tap and you’re in", "Confirm and we’ll email you every Thursday.", "Confirm my email",
            "Didn’t sign up? Ignore this email and you won’t hear from us. The link works for 7 days.", "1 Test Street, Ottawa" })
        {
            Assert.Contains(words, mail.Html);
            Assert.Contains(words, mail.Text);
        }
        // L2-341 criterion 3: the team's words are text.
        Assert.Contains("Swims &lt;3", mail.Html);
        Assert.DoesNotContain("Swims <3", mail.Html);
        Assert.Empty(await Deliver());

        var link = LinkIn(mail);
        Assert.StartsWith("https://oggio.ca/c/swims/confirm?t=", link);
        var signed = Uri.UnescapeDataString(link.Split("t=")[1]).Split('.')[0];
        Assert.DoesNotContain("alex", System.Text.Encoding.UTF8.GetString(System.Buffers.Text.Base64Url.DecodeFromChars(signed)), StringComparison.OrdinalIgnoreCase);

        // Opening it, as a mail scanner does, confirms nobody.
        Assert.Equal(["state=waiting", "name=Swims <3", "slug=swims", "cadence=weekly"], await Says(await visitor.GetAsync(Api(link))));
        Assert.Null(Assert.Single(await Stored()).ConfirmedTicks);

        site.Clock.Advance(TimeSpan.FromHours(1));
        Assert.Contains("state=confirmed", await Says(await visitor.PostAsync(Api(link), null)));
        var confirmed = Assert.Single(await Stored()).ConfirmedTicks;
        Assert.Equal(site.Clock.GetUtcNow().UtcTicks, confirmed);
        site.Clock.Advance(TimeSpan.FromHours(1));
        Assert.Contains("state=confirmed", await Says(await visitor.PostAsync(Api(link), null)));
        Assert.Contains("state=confirmed", await Says(await visitor.GetAsync(Api(link))));
        Assert.Equal(confirmed, Assert.Single(await Stored()).ConfirmedTicks);
    }

    // L2-335 criteria 4 and 5.
    [Fact]
    public async Task EveryAddressGetsTheSameAnswerAndNoSecondEmailWithinADay()
    {
        async Task<string> Answer()
        {
            var answer = await SignUp();
            return (int)answer.StatusCode + await answer.Content.ReadAsStringAsync() +
                string.Join('|', answer.Headers.Select(x => x.Key + ":" + string.Join(',', x.Value)));
        }
        var first = await Answer();
        Assert.Single(await Deliver());
        site.Clock.Advance(TimeSpan.FromHours(23));
        Assert.Equal(first, await Answer());
        Assert.Empty(await Deliver());

        site.Clock.Advance(TimeSpan.FromHours(2));
        Assert.Equal(first, await Answer());
        var again = Assert.Single(await Deliver());
        Assert.Contains("state=confirmed", await Says(await visitor.PostAsync(Api(LinkIn(again)), null)));

        site.Clock.Advance(TimeSpan.FromDays(2));
        Assert.Equal(first, await Answer());
        Assert.Empty(await Deliver());
        Assert.NotNull(Assert.Single(await Stored()).ConfirmedTicks);
    }

    // L2-335 criterion 5: the answer is the same and nothing is kept.
    [Fact]
    public async Task AnAddressThatStoppedAllOggioEmailsGetsNone()
    {
        var stops = scope.ServiceProvider.GetRequiredService<ShareStops>();
        await stops.Save(stops.Read(stops.Link(Address, Guid.Empty))!, default);
        Assert.Equal(HttpStatusCode.Accepted, (await SignUp()).StatusCode);
        Assert.Empty(await Deliver());
        Assert.Empty(await Stored());

        // It can also stop while its confirmation waits.
        await SignUp("sam@example.test");
        await stops.Save(stops.Read(stops.Link("sam@example.test", Guid.Empty))!, default);
        Assert.Empty(await Deliver());
        // L2-338 criterion 5: the subscription goes, and its waiting email with it.
        Assert.Empty(await Stored());
        Assert.Empty(await db.CollectionSends.AsNoTracking().ToArrayAsync());
    }

    // L2-335 criterion 2 and L2-341 criterion 2.
    [Theory]
    [InlineData("""{"email":"alex"}""")]
    [InlineData("""{"email":"alex@example"}""")]
    [InlineData("""{"email":"alex@@example.test"}""")]
    [InlineData("""{"email":""}""")]
    [InlineData("""{"email":null}""")]
    [InlineData("""{"email":"alex@example.test","name":"Alex"}""")]
    public async Task AnAddressThatCannotBeRightIsRefused(string body)
    {
        using var content = new StringContent(body, System.Text.Encoding.UTF8, "application/json");
        Assert.Equal(HttpStatusCode.BadRequest, (await visitor.PostAsync("/api/collections/swims/signups", content)).StatusCode);
        Assert.Empty(await Stored());
    }

    [Fact]
    public async Task AnAddressOverTheLimitIsRefused()
    {
        Assert.Equal(HttpStatusCode.BadRequest, (await SignUp(new string('a', 242) + "@example.test")).StatusCode);
        Assert.Empty(await Stored());
    }

    // L2-339 criteria 2 and 7: only a published page that shows a signup box takes addresses.
    [Theory]
    [InlineData(false, true, true)]
    [InlineData(true, false, true)]
    [InlineData(true, true, false)]
    public async Task APageWithoutASignupBoxTakesNone(bool on, bool box, bool live)
    {
        await Save(Book(on, box, live));
        Assert.Equal(HttpStatusCode.NotFound, (await SignUp()).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await SignUp(slug: "nothing")).StatusCode);
        Assert.Empty(await Stored());
        // An address the collection had before still leads to it.
        await Save(Book());
        Assert.Equal(HttpStatusCode.Accepted, (await SignUp(slug: "old-swims")).StatusCode);
    }

    [Fact]
    public async Task WhileEmailsAreOffNothingIsStoredSentOrConfirmed()
    {
        await SignUp();
        var link = LinkIn(Assert.Single(await Deliver()));
        await DisposeAsync();
        await Open(false);
        Assert.Equal(HttpStatusCode.NotFound, (await SignUp()).StatusCode);
        Assert.Empty(await Deliver());
        Assert.Empty(await Stored());
        Assert.Contains("state=expired", await Says(await visitor.GetAsync(Api(link))));
    }

    // L2-335 criterion 1 and L2-329 criterion 9: the page offers a signup only while it would work.
    [Fact]
    public async Task ThePublicAnswerCarriesTheSignupWhileEmailsCanGoOut()
    {
        async Task<string[]> Sections() => [.. (await visitor.GetFromJsonAsync<JsonElement>("/api/collections/swims"))
            .GetProperty("sections").EnumerateArray().Select(x => x.GetRawText())];
        Assert.Equal(["""{"kind":"signup","heading":"Get updates","text":"We’ll write.","every":"weekly"}"""], (await Sections()).Select(System.Text.RegularExpressions.Regex.Unescape));
        await Save(Book(on: false));
        Assert.Empty(await Sections());
        await DisposeAsync();
        await Open(false);
        Assert.Empty(await Sections());
    }

    // L2-335 criterion 12.
    [Fact]
    public async Task ALinkThatEndedOrWasChangedSaysOnlyThatItExpired()
    {
        await SignUp();
        var link = Api(LinkIn(Assert.Single(await Deliver())));
        string[] expired = ["state=expired", "name=Swims <3", "slug=swims", "cadence=weekly"];
        foreach (var bad in new[] { "/api/collections/swims/confirm", "/api/collections/swims/confirm?t=", "/api/collections/swims/confirm?t=x.y", link[..^1] + (link[^1] == 'A' ? 'B' : 'A') })
        {
            Assert.Equal(expired, await Says(await visitor.GetAsync(bad)));
            Assert.Equal(expired, await Says(await visitor.PostAsync(bad, null)));
        }
        // Another collection's page can't use it, and an address that leads nowhere names nothing.
        Assert.Equal(["state=expired", "name=Walks", "slug=walks", "cadence=weekly"], await Says(await visitor.PostAsync(link.Replace("swims", "walks"), null)));
        Assert.Equal(["state=expired", "name=", "slug=", "cadence="], await Says(await visitor.PostAsync(link.Replace("swims", "nothing"), null)));
        // Nor does it stop anyone's emails.
        Assert.Equal(HttpStatusCode.NotFound, (await visitor.PostAsync("/unsubscribe" + link[link.IndexOf('?')..], null)).StatusCode);
        Assert.Null(Assert.Single(await Stored()).ConfirmedTicks);

        site.Clock.Advance(TimeSpan.FromDays(7) - TimeSpan.FromMinutes(1));
        Assert.Contains("state=waiting", await Says(await visitor.GetAsync(link)));
        site.Clock.Advance(TimeSpan.FromMinutes(1));
        Assert.Equal(expired, await Says(await visitor.PostAsync(link, null)));
    }

    // L2-335 criterion 13.
    [Fact]
    public async Task AnUnconfirmedAddressIsDeletedAfterSevenDays()
    {
        await SignUp();
        await SignUp("sam@example.test");
        var sam = (await Deliver()).Single(mail => mail.To == "sam@example.test");
        await visitor.PostAsync(Api(LinkIn(sam)), null);
        site.Clock.Advance(TimeSpan.FromDays(7) - TimeSpan.FromMinutes(1));
        await Deliver();
        Assert.Equal(2, (await Stored()).Length);
        site.Clock.Advance(TimeSpan.FromHours(1));
        await Deliver();
        Assert.Equal("sam@example.test", Assert.Single(await Stored()).Email);
        Assert.Single(await db.CollectionSends.AsNoTracking().ToArrayAsync());
    }

    // L2-339 criteria 1 and 2 and L2-340 criterion 3.
    [Fact]
    public async Task AnAdminSeesHowManyConfirmedAndDeletingTheCollectionDeletesThem()
    {
        foreach (var email in new[] { Address, "sam@example.test", "kim@example.test" }) await SignUp(email);
        await SignUp(Address, "walks");
        foreach (var mail in (await Deliver()).Where(mail => mail.To != "kim@example.test")) await visitor.PostAsync(Api(LinkIn(mail)), null);

        var admin = site.Browser();
        await site.SignIn(admin, "owner@example.org");
        async Task<int[]> Counts()
        {
            var list = await admin.GetStringAsync("/api/admin/collections");
            Assert.DoesNotContain("example.test", list);
            return [.. JsonDocument.Parse(list).RootElement.GetProperty("rows").EnumerateArray()
                .OrderBy(x => x.GetProperty("slug").GetString()).Select(x => x.GetProperty("subscribers").GetInt32())];
        }
        async Task<(int, int)> Week()
        {
            var summary = await admin.GetFromJsonAsync<JsonElement>($"/api/admin/collections/{Swims}/email");
            return (summary.GetProperty("subscribers").GetInt32(), summary.GetProperty("thisWeek").GetInt32());
        }
        Assert.Equal((int[])[2, 1], await Counts());
        Assert.Equal((2, 2), await Week());
        // Friday's signups are last week's on Monday.
        site.Clock.Set(new(2026, 12, 21, 4, 59, 0, TimeSpan.Zero));
        await site.SignIn(admin, "owner@example.org");
        Assert.Equal((2, 2), await Week());
        site.Clock.Advance(TimeSpan.FromMinutes(1));
        Assert.Equal((2, 0), await Week());

        var version = (await admin.GetFromJsonAsync<JsonElement>($"/api/admin/collections/{Swims}")).GetProperty("version").GetInt32();
        (await admin.DeleteAsync($"/api/admin/collections/{Swims}?version={version}")).EnsureSuccessStatusCode();
        Assert.Equal(Walks, Assert.Single(await Stored()).CollectionId);
    }

    // L2-337 criterion 4: a temporary refusal is tried again and a final one is not.
    [Fact]
    public async Task ARefusedConfirmationIsTriedAgain()
    {
        outbox.Answer = _ => new TransientMailException();
        await SignUp();
        Assert.Empty(await Deliver());
        outbox.Answer = _ => null;
        Assert.Empty(await Deliver());
        site.Clock.Advance(TimeSpan.FromMinutes(1));
        Assert.Single(await Deliver());

        outbox.Answer = _ => new InvalidOperationException();
        await SignUp("sam@example.test");
        Assert.Empty(await Deliver());
        outbox.Answer = _ => null;
        site.Clock.Advance(TimeSpan.FromMinutes(10));
        Assert.Empty(await Deliver());
    }

    [Fact]
    public async Task TwoWorkersSendOneConfirmation()
    {
        await SignUp();
        var job = site.Services.GetRequiredService<CollectionUpdateJob>();
        await Task.WhenAll(job.Run(default), job.Run(default));
        Assert.Single(outbox.Sent);
    }

    // L2-341 criterion 6.
    [Fact]
    public async Task OneAddressCannotSignUpOrTryLinksWithoutEnd()
    {
        for (var n = 0; n < 10; n++) Assert.Equal(HttpStatusCode.Accepted, (await SignUp($"alex{n}@example.test")).StatusCode);
        Assert.Equal(HttpStatusCode.TooManyRequests, (await SignUp()).StatusCode);
        for (var n = 0; n < 20; n++) Assert.Equal(HttpStatusCode.OK, (await visitor.GetAsync("/api/collections/swims/confirm?t=x")).StatusCode);
        Assert.Equal(HttpStatusCode.TooManyRequests, (await visitor.PostAsync("/api/collections/swims/confirm?t=x", null)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await visitor.GetAsync("/api/collections/swims")).StatusCode);
    }

    // L2-340 criterion 5.
    [Fact]
    public async Task NeitherTheAddressNorTheLinkIsLogged()
    {
        await SignUp();
        var link = LinkIn(Assert.Single(await Deliver()));
        await visitor.PostAsync(Api(link), null);
        outbox.Answer = mail => new InvalidOperationException("Refused " + mail.To);
        await SignUp("sam@example.test");
        await Deliver();
        string[] said = [.. log.Records.Select(x => x.Text + x.Exception + string.Join('|', x.Fields.Values))];
        Assert.Contains(said, words => words.Contains("Collection email: sent", StringComparison.Ordinal));
        foreach (var words in said)
        {
            Assert.DoesNotContain("example.test", words);
            Assert.DoesNotContain(link.Split("t=")[1], words);
        }
    }

    // L2-340 criterion 5 and L2-193 criterion 4: the page and its requests carry the link.
    [Theory]
    [InlineData("/c/swims/confirm")]
    [InlineData("/api/collections/swims/confirm")]
    public async Task ATraceNamesTheConfirmPageWithoutItsLink(string path)
    {
        var trace = ActivityTraceId.CreateRandom();
        var stopped = new TaskCompletionSource<Activity>(TaskCreationOptions.RunContinuationsAsynchronously);
        using var spans = new LoggingTests.Capture(span => { if (span.TraceId == trace) stopped.TrySetResult(span); });
        visitor.DefaultRequestHeaders.Add("traceparent", $"00-{trace}-{ActivitySpanId.CreateRandom()}-01");
        using var answer = await visitor.GetAsync(path + "?t=private-link");
        Assert.Equal("no-store", answer.Headers.CacheControl?.ToString());
        var request = await stopped.Task.WaitAsync(TimeSpan.FromSeconds(10));
        Assert.Equal(path, request.GetTagItem("url.path"));
        Assert.Null(request.GetTagItem("url.query"));
    }
}
