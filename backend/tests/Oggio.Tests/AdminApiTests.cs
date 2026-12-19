// Acceptance Test
// Traces to: L2-104, L2-113, L2-115, L2-116, L2-117, L2-118, L2-119, L2-168, L2-405
// Description: Verify Google sign-in, invitations, access revocation, event photos and the family landing page selection.
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Authentication.Google;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.Mvc.Testing.Handlers;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Oggio.Api;
using Oggio.Domain;
using Oggio.Infrastructure;
using SkiaSharp;

namespace Oggio.Tests;

public class AdminApiTests
{
    internal const string Owner = "owner@example.org";
    private const string Editor = "editor@example.org";
    private const string Admin = "https://admin.oggio.ca";
    private const string Public = "https://oggio.ca/api/home-pick";
    private const string Accounts = "/api/admin/admins";
    private const string Events = "/api/admin/events";
    private const string Session = "/api/admin/session";
    private const string Home = "/api/admin/home";

    [Fact]
    public async Task EventsCarryTheOrganisersLinkFromTheirListing()
    {
        // The Swipe card links to the organiser's site (L2-407 criterion 11). The sample event has no listing.
        await using var site = new Site();
        using var browser = site.Browser();
        await site.SignIn(browser, Owner);
        var list = await browser.GetFromJsonAsync<JsonElement>(Events);
        var events = list.GetProperty("events").EnumerateArray().ToArray();
        static string? Url(JsonElement item) =>
            item.TryGetProperty("url", out var url) && url.ValueKind == JsonValueKind.String ? url.GetString() : null;
        Assert.Null(Url(events.Single(item => item.GetProperty("id").GetString() == "charlie-brown-christmas")));
        var listed = events.Where(item => item.GetProperty("id").GetString() != "charlie-brown-christmas").ToArray();
        Assert.NotEmpty(listed);
        Assert.All(listed, item => Assert.StartsWith("http", Url(item)));
    }

    [Fact]
    public async Task EventsIncludePublicSearchFactsForDraftsAndTheFullActivityVocabulary()
    {
        await using var site = new Site();
        using var browser = site.Browser();
        await site.SignIn(browser, Owner);
        var list = await browser.GetFromJsonAsync<JsonElement>(Events);
        var activities = list.GetProperty("activities").EnumerateArray().Select(a => a.GetString()).ToArray();
        Assert.Contains("Swimming", activities);
        Assert.Contains("Skating", activities); // No current event.
        Assert.Single(activities, a => a == "Swimming");
        Assert.Equal("2026-12-18", list.GetProperty("today").GetString());
        var facts = list.GetProperty("facts");
        foreach (var item in list.GetProperty("events").EnumerateArray())
        {
            var row = facts.GetProperty(item.GetProperty("id").GetString()!);
            Assert.False(row.TryGetProperty("driveMinutes", out _));
            Assert.False(row.TryGetProperty("eligible", out _));
            if (item.GetProperty("id").GetString() == AdminEvent.Original.Id) continue;
            Assert.Equal("Swimming", Assert.Single(row.GetProperty("activity").EnumerateArray()).GetString());
            Assert.Equal(0, row.GetProperty("price").GetDecimal());
            Assert.Equal(120, row.GetProperty("maxAge").GetInt32());
            Assert.Equal("19:30", row.GetProperty("startTime").GetString());
            Assert.Equal(item.GetProperty("published").GetBoolean(), row.GetProperty("verified").GetBoolean());
        }
        var scoped = await browser.GetFromJsonAsync<JsonElement>(Events + "?run=absent");
        Assert.Empty(scoped.GetProperty("facts").EnumerateObject());
        Assert.Equal(list.GetProperty("activities").GetRawText(), scoped.GetProperty("activities").GetRawText());
    }

    [Fact]
    public async Task EventsNameEachAreaWithTheCitiesItsEventsAreIn()
    {
        // L2-405: "GTA" becomes the Greater Toronto cities that events in the database are in, not a fixed list.
        await using var site = new Site();
        using var browser = site.Browser();
        await site.SignIn(browser, Owner);
        var list = await browser.GetFromJsonAsync<JsonElement>(Events);
        var cities = list.GetProperty("facts").EnumerateObject().Select(row => row.Value.GetProperty("city").GetString()).ToHashSet();
        var areas = list.GetProperty("areas").EnumerateArray().ToArray();
        Assert.NotEmpty(areas);
        var toronto = Assert.Single(areas, area => area.GetProperty("name").GetString() == "Greater Toronto");
        Assert.Contains("GTA", toronto.GetProperty("also").EnumerateArray().Select(name => name.GetString()));
        Assert.Contains("Toronto", toronto.GetProperty("cities").EnumerateArray().Select(city => city.GetString()));
        foreach (var area in areas)
        {
            var named = area.GetProperty("cities").EnumerateArray().Select(city => city.GetString()).ToArray();
            Assert.NotEmpty(named);
            Assert.All(named, city => Assert.Contains(city, cities));
        }
    }

    [Fact]
    public async Task MissingCredentialsKeepTheConsoleLockedAndTheBundledListingAvailable()
    {
        await using var host = new Site(configured: false);
        using var browser = host.CreateClient(new() { BaseAddress = new Uri(Admin), AllowAutoRedirect = false });
        var session = await browser.GetFromJsonAsync<JsonElement>(Session);
        Assert.False(session.GetProperty("configured").GetBoolean());
        Assert.Equal(JsonValueKind.Null, session.GetProperty("me").ValueKind);
        Assert.Equal("/sign-in?state=error", (await browser.GetAsync("/api/admin/google")).Headers.Location?.OriginalString);
        Assert.Equal(HttpStatusCode.Unauthorized, (await browser.GetAsync(Events)).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await browser.GetAsync(Public)).StatusCode);
    }

    [Fact]
    public async Task GoogleRoundTripChecksTheConfiguredOwnerAndTheVerifiedAccount()
    {
        await using var site = new Site();
        using var browser = site.Browser();
        var response = await browser.GetAsync("http://ADMIN.oggio.ca:8080/api/admin/google");
        var query = QueryHelpers.ParseQuery(response.Headers.Location!.Query);
        Assert.Equal(Admin + "/api/admin/google/callback", query["redirect_uri"]);
        Assert.Equal("select_account", query["prompt"]);
        Assert.Equal("S256", query["code_challenge_method"]);
        var forged = await browser.GetAsync("/api/admin/google/callback?state=invalid&code=sample");
        Assert.Equal("/sign-in?state=error", forged.Headers.Location?.OriginalString);
        await site.SignIn(browser, Owner, allow: false, verified: false);
        await site.SignIn(browser, Editor, allow: false);
        var session = await browser.GetFromJsonAsync<JsonElement>(Session);
        Assert.Equal(Editor, session.GetProperty("deniedEmail").GetString());
        Assert.Equal(JsonValueKind.Null, session.GetProperty("me").ValueKind);
        Assert.Equal(HttpStatusCode.Unauthorized, (await browser.GetAsync(Accounts)).StatusCode);
        await site.SignIn(browser, Owner);
        var admins = await browser.GetFromJsonAsync<AdminMember[]>(Accounts);
        Assert.Equal("Owner", Assert.Single(admins!).Role);
        Assert.Equal(HttpStatusCode.NoContent, (await browser.PostAsJsonAsync("/api/admin/sign-out", new { })).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await browser.GetAsync(Events)).StatusCode);
        await site.SignIn(browser, Owner, allow: false, subject: "different-google-subject");
        await site.SignIn(browser, Owner);
        await site.SignIn(browser, Editor, allow: false);
        Assert.Equal(HttpStatusCode.Unauthorized, (await browser.GetAsync(Events)).StatusCode);
    }

    [Fact]
    public async Task OnlyOwnersCanChangeAccessAndRemovalInvalidatesSessions()
    {
        await using var site = new Site();
        using var owner = site.Browser();
        await site.SignIn(owner, Owner);
        var me = Assert.Single((await owner.GetFromJsonAsync<AdminMember[]>(Accounts))!);
        var invite = new { email = Editor, role = "Editor" };
        owner.DefaultRequestHeaders.Remove("X-Oggio-Admin");
        Assert.Equal(HttpStatusCode.Forbidden, (await owner.PostAsJsonAsync(Accounts, invite)).StatusCode);
        owner.DefaultRequestHeaders.Add("X-Oggio-Admin", "1");
        Assert.Equal(HttpStatusCode.BadRequest, (await owner.DeleteAsync(Accounts + "/" + me.Id)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await owner.PostAsJsonAsync(Accounts, new { email = Editor, role = "root" })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await owner.PostAsJsonAsync(Accounts, new { email = "invalid", role = "Owner" })).StatusCode);
        var accounts = await (await owner.PostAsJsonAsync(Accounts, invite)).Content.ReadFromJsonAsync<AdminMember[]>();
        var pending = Assert.Single(accounts!, person => person.Pending);
        Assert.Equal(HttpStatusCode.Conflict, (await owner.PostAsJsonAsync(Accounts, new { email = Editor.ToUpperInvariant(), role = "Owner" })).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await owner.PostAsJsonAsync(Accounts + "/" + pending.Id + "/resend", new { })).StatusCode);
        using var editor = site.Browser();
        await site.SignIn(editor, Editor);
        Assert.DoesNotContain((await editor.GetFromJsonAsync<AdminMember[]>(Accounts))!, person => person.Pending);
        Assert.Equal(HttpStatusCode.Forbidden, (await editor.PostAsJsonAsync(Accounts, invite)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await editor.DeleteAsync(Accounts + "/" + me.Id)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await owner.DeleteAsync(Accounts + "/" + pending.Id)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await editor.GetAsync(Events)).StatusCode);
        await site.SignIn(editor, Editor, allow: false);
        Assert.Equal(HttpStatusCode.OK, (await owner.PostAsJsonAsync(Accounts, invite)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await editor.GetAsync(Events)).StatusCode);
        var again = Assert.Single((await owner.GetFromJsonAsync<AdminMember[]>(Accounts))!, person => person.Pending);
        Assert.Equal(HttpStatusCode.OK, (await owner.DeleteAsync(Accounts + "/" + again.Id)).StatusCode);
        await site.SignIn(editor, Editor, allow: false);
    }

    [Fact]
    public async Task OnlyAnExplicitlyPublishedCoverAndListingReachVisitors()
    {
        await using var site = new Site();
        using var owner = site.Browser();
        await site.SignIn(owner, Owner);
        var events = (await owner.GetFromJsonAsync<EventList>(Events))!;
        var initial = Assert.Single(events.Events, item => item.Id == events.DefaultId);
        Assert.Equal("Charlie Brown Christmas", initial.Title);
        var gallery = Events + "/" + initial.Id + "/images/";
        Assert.Equal(HttpStatusCode.BadRequest, (await owner.DeleteAsync(gallery + "original")).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await owner.GetAsync(Public)).StatusCode);
        var swimming = Assert.Single(events.Events, item => item.Title == "Swimming");
        Assert.True(swimming.Published);
        Assert.Equal("7:30 PM – 8:30 PM", swimming.Time);
        Assert.Equal("2026-12-18", swimming.IsoDate);
        var draft = Assert.Single(events.Events, item => !item.Published);
        var id = swimming.Id;
        gallery = Events + "/" + id + "/images";
        Assert.Equal(HttpStatusCode.BadRequest, (await owner.PutAsJsonAsync(Home, new { eventId = id })).StatusCode);
        var photo = Assert.Single((await Upload(owner, gallery)).Images);
        Assert.Equal("1600 × 900", photo.Dims);
        Assert.Equal("", photo.Alt);
        var path = gallery + "/" + photo.Id;
        Assert.Equal(HttpStatusCode.BadRequest, (await owner.PutAsJsonAsync(path + "/cover", new { })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await owner.PutAsJsonAsync(path + "/alt", new { alt = new string('a', 141) })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await owner.PutAsJsonAsync(path + "/alt", new { alt = "  Colourful pool  " })).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await owner.GetAsync(Public + "/photo/" + photo.Id)).StatusCode);
        var uploaded = await owner.GetByteArrayAsync(photo.Src);
        Assert.False(uploaded.AsSpan().EndsWith("private metadata"u8));
        Assert.Equal(HttpStatusCode.NotFound, (await owner.GetAsync("https://oggio.ca" + photo.Src)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await owner.PutAsJsonAsync(Home, new { eventId = id })).StatusCode);
        using var visitor = site.Browser();
        var pick = await visitor.GetFromJsonAsync<JsonElement>(Public);
        Assert.Equal("Swimming", pick.GetProperty("title").GetString());
        Assert.Equal("Colourful pool", pick.GetProperty("alt").GetString());
        Assert.Equal("Free", pick.GetProperty("cost").GetString());
        Assert.Equal(["title", "date", "when", "location", "cost", "image", "alt", "id", "score"],
            pick.EnumerateObject().Select(property => property.Name));
        var publicPhoto = "https://oggio.ca" + pick.GetProperty("image").GetString();
        Assert.Equal(uploaded, await visitor.GetByteArrayAsync(publicPhoto));
        // The auth aside requests a width for its reserved slot. Welcome still gets the full photo.
        var small = publicPhoto + "?width=448&height=800";
        using var preview = SKBitmap.Decode(await visitor.GetByteArrayAsync(small));
        Assert.Equal((448, 800), (preview.Width, preview.Height));
        Assert.Equal(HttpStatusCode.BadRequest, (await visitor.GetAsync(publicPhoto + "?width=9999")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await visitor.GetAsync(photo.Src)).StatusCode);
        var other = (await Upload(owner, gallery, SKEncodedImageFormat.Jpeg)).Images.Last();
        var second = gallery + "/" + other.Id;
        Assert.Equal(HttpStatusCode.BadRequest, (await owner.DeleteAsync(path)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await owner.PutAsJsonAsync(second + "/alt", new { alt = "Pool deck" })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await owner.PutAsJsonAsync(second + "/cover", new { })).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await visitor.GetAsync(publicPhoto)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await visitor.GetAsync(small)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await owner.DeleteAsync(second)).StatusCode);
        Assert.Equal(uploaded, await visitor.GetByteArrayAsync(publicPhoto));
        Assert.Equal(HttpStatusCode.NotFound, (await owner.GetAsync(other.Src)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await owner.PostAsJsonAsync(second + "/restore", new { })).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await visitor.GetAsync(publicPhoto)).StatusCode);
        var draftPath = Events + "/" + draft.Id + "/images";
        var hidden = Assert.Single((await Upload(owner, draftPath)).Images);
        Assert.Equal(HttpStatusCode.OK, (await owner.PutAsJsonAsync(draftPath + "/" + hidden.Id + "/alt", new { alt = "Pool" })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await owner.PutAsJsonAsync(Home, new { eventId = draft.Id })).StatusCode);
        site.Clock.Advance(TimeSpan.FromDays(20));
        Assert.Equal("Pool deck", (await visitor.GetFromJsonAsync<JsonElement>(Public)).GetProperty("alt").GetString());
        // Returning to the concert closes public access to the previous cover.
        await site.SignIn(owner, Owner);
        Assert.Equal(HttpStatusCode.OK, (await owner.PutAsJsonAsync(Home, new { eventId = initial.Id })).StatusCode);
        var concert = await visitor.GetFromJsonAsync<JsonElement>(Public);
        Assert.Equal(("Charlie Brown Christmas", "/images/charlie-brown-christmas.jpg"),
            (concert.GetProperty("title").GetString(), concert.GetProperty("image").GetString()));
        Assert.Equal(HttpStatusCode.NotFound, (await visitor.GetAsync(Public + "/photo/" + other.Id)).StatusCode);
    }

    [Fact]
    public async Task UploadValidatesContentsAndDimensionsBeforeKeepingAPhoto()
    {
        await using var site = new Site();
        using var browser = site.Browser();
        await site.SignIn(browser, Owner);
        const string gallery = Events + "/charlie-brown-christmas/images";
        foreach (var bytes in new byte[][] { "<svg>"u8.ToArray(), Picture(800, 400), Picture(1599, 900), Picture(1600, 1600),
            Picture(1600, 1700), Picture(6001, 4000), Picture(1600, 900)[..150], Picture(1600, 900, SKEncodedImageFormat.Webp),
            [.. Picture(1600, 900), .. new byte[8 * 1024 * 1024]] })
        {
            using var form = Form(bytes);
            var response = await browser.PostAsync(gallery, form);
            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        }
        var all = (await browser.GetFromJsonAsync<EventList>(Events))!;
        Assert.Single(all.Events.Single(item => item.Id == all.DefaultId).Images);
    }

    [Fact]
    public async Task UploadRemovesMetadataEmbeddedInsideAPhoto()
    {
        await using var site = new Site();
        using var browser = site.Browser();
        await site.SignIn(browser, Owner);
        // A JPEG comment segment sits between the start marker and the image data.
        var secret = "43.6532,-79.3832 private location"u8.ToArray();
        var picture = Picture(1600, 900, SKEncodedImageFormat.Jpeg);
        using var form = Form([.. picture[..2], 0xFF, 0xFE, 0, (byte)(secret.Length + 2), .. secret, .. picture[2..]]);
        var response = await browser.PostAsync(Events + "/charlie-brown-christmas/images", form);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var photo = (await response.Content.ReadFromJsonAsync<AdminEvent>())!.Images.Last();
        var stored = await browser.GetByteArrayAsync(photo.Src);
        Assert.Equal(-1, stored.AsSpan().IndexOf(secret));
    }

    [Fact]
    public async Task OnlyTheDeletingAdminCanUndoWithinOneMinute()
    {
        await using var site = new Site();
        using var owner = site.Browser();
        await site.SignIn(owner, Owner);
        await owner.PostAsJsonAsync(Accounts, new { email = Editor, role = "Editor" });
        using var editor = site.Browser();
        await site.SignIn(editor, Editor);
        var events = (await editor.GetFromJsonAsync<EventList>(Events))!;
        var gallery = Events + "/" + events.Events.Single(item => item.Title == "Swimming").Id + "/images";
        var first = Assert.Single((await Upload(editor, gallery)).Images);
        var path = gallery + "/" + first.Id;
        await editor.PutAsJsonAsync(path + "/alt", new { alt = "Pool" });
        await Upload(editor, gallery);

        Assert.Equal(HttpStatusCode.OK, (await editor.DeleteAsync(path)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await owner.PostAsJsonAsync(path + "/restore", new { })).StatusCode);
        site.Clock.Advance(TimeSpan.FromSeconds(59));
        var restored = (await (await editor.PostAsJsonAsync(path + "/restore", new { })).Content.ReadFromJsonAsync<AdminEvent>())!;
        Assert.Equal(first.Id, restored.CoverId);
        Assert.Equal(2, restored.Images.Length);
        Assert.Equal((first.Id, "Pool"), (restored.Images[0].Id, restored.Images[0].Alt));
        Assert.Equal(HttpStatusCode.NotFound, (await editor.PostAsJsonAsync(path + "/restore", new { })).StatusCode);

        Assert.Equal(HttpStatusCode.OK, (await editor.DeleteAsync(path)).StatusCode);
        site.Clock.Advance(TimeSpan.FromSeconds(60));
        Assert.Equal(HttpStatusCode.NotFound, (await editor.PostAsJsonAsync(path + "/restore", new { })).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await editor.GetAsync(first.Src)).StatusCode);
    }

    [Fact]
    public async Task PrivateResponsesStayUncachedAndCookiesWorkOnlyOnTheirOwnHost()
    {
        await using var site = new Site();
        var jar = new CookieContainerHandler();
        using var owner = site.CreateDefaultClient(new Uri(Admin), jar);
        owner.DefaultRequestHeaders.Add("X-Oggio-Admin", "1");
        await site.SignIn(owner, Owner);
        var events = (await owner.GetFromJsonAsync<EventList>(Events))!;
        var swimming = events.Events.Single(item => item.Title == "Swimming");
        var photo = Assert.Single((await Upload(owner, Events + "/" + swimming.Id + "/images")).Images);
        var session = jar.Container.GetCookieHeader(new Uri(Admin));

        // Replay cookies by hand, as a client that ignores their host-only scope could.
        using var raw = site.CreateDefaultClient();
        async Task Check(string url, string cookie, HttpStatusCode expected, HttpMethod? method = null)
        {
            using var request = new HttpRequestMessage(method ?? HttpMethod.Get, url);
            request.Headers.Add("Cookie", cookie);
            request.Headers.Add("X-Oggio-Admin", "1");
            using var response = await raw.SendAsync(request);
            Assert.Equal((url, expected), (url, response.StatusCode));
            Assert.True(response.Headers.CacheControl?.NoStore, url);
        }
        foreach (var path in new[] { Session, Events, Accounts, photo.Src })
        {
            await Check(Admin + path, session, HttpStatusCode.OK);
            await Check("https://oggio.ca" + path, session, HttpStatusCode.NotFound);
            await Check("https://www.oggio.ca" + path, session, HttpStatusCode.NotFound);
        }
        await Check("https://oggio.ca" + Home, session, HttpStatusCode.NotFound, HttpMethod.Put);
        foreach (var method in new[] { HttpMethod.Get, HttpMethod.Post, HttpMethod.Delete })
            await Check(Admin + "/api/household", session, HttpStatusCode.NotFound, method);
        await Check(Admin + "/api/home-pick", session, HttpStatusCode.NotFound, HttpMethod.Post);

        using var created = await raw.PostAsync("https://oggio.ca/api/household", null);
        var family = Assert.Single(created.Headers.GetValues("Set-Cookie")).Split(';')[0];
        Assert.StartsWith("__Host-oggio=", family);
        foreach (var path in new[] { Events, Accounts, photo.Src })
            await Check(Admin + path, family, HttpStatusCode.Unauthorized);
        await Check(Admin + Home, family, HttpStatusCode.Unauthorized, HttpMethod.Put);
    }

    internal static async Task<AdminEvent> Upload(HttpClient client, string gallery, SKEncodedImageFormat format = SKEncodedImageFormat.Png)
    {
        using var content = Form([.. Picture(1600, 900, format), .. "private metadata"u8]);
        var response = await client.PostAsync(gallery, content);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<AdminEvent>())!;
    }

    internal static byte[] Picture(int width, int height, SKEncodedImageFormat format = SKEncodedImageFormat.Png)
    {
        using var bitmap = new SKBitmap(width, height);
        bitmap.Erase(SKColors.CornflowerBlue);
        using var encoded = bitmap.Encode(format, 90);
        return encoded.ToArray();
    }

    internal static MultipartFormDataContent Form(byte[] contents) =>
        new() { { new ByteArrayContent(contents), "file", "test.jpg" } };

    public sealed class Site : WebApplicationFactory<Program>
    {
        private readonly string path = Path.Combine(Path.GetTempPath(), $"oggio-admin-{Guid.NewGuid():N}.db");
        private readonly bool configured;
        private readonly Action<IWebHostBuilder>? extend;
        public Clock Clock { get; } = new(new DateTimeOffset(2026, 12, 18, 21, 30, 0, TimeSpan.Zero));
        private readonly GoogleStub google = new();

        public Site(bool configured = true, Action<IWebHostBuilder>? extend = null)
        {
            this.configured = configured;
            this.extend = extend;
            TestDatabase.Create(path);
        }

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment("Production").UseSetting("Admin:Owner", configured ? Owner : "")
                .UseSetting("Admin:Google:ClientId", "client")
                .UseSetting("Admin:Google:ClientSecret", "test")
                .UseSetting("Admin:Smtp:Host", "")
                .UseSetting("ConnectionStrings:Sql", "")
                .UseSetting("LocalDatabase", path)
                .ConfigureServices(services =>
                {
                    services.PostConfigure<GoogleOptions>(GoogleDefaults.AuthenticationScheme,
                        options =>
                        {
                            options.Backchannel = new HttpClient(google);
                            // Its cookie carries a date, and a test browser drops cookies by the real clock. With this
                            // site's clock, every sign-in would fail from the day that clock stands at.
                            options.TimeProvider = TimeProvider.System;
                        });
                    var now = Clock.GetUtcNow();
                    var swim = new Listing("Swimming", now.AddHours(3), now.AddHours(4), "Pool", 43.65, -79.38,
                        "https://example.org", 0, 0, 120, ["Swimming"], now);
                    services.AddFastTestDatabase();
                    services.AddSingleton<TimeProvider>(Clock);
                    services.AddSingleton<Application.IListings>(new FakeListings(swim,
                        swim with { Title = "Music", VerifiedAt = null }));
                });
            extend?.Invoke(builder);
        }

        public HttpClient Browser()
        {
            var client = CreateClient(new() { BaseAddress = new Uri(Admin), AllowAutoRedirect = false });
            client.DefaultRequestHeaders.Add("X-Oggio-Admin", "1");
            return client;
        }

        public void GoogleAccount(string email, bool verified = true, string? subject = null) =>
            google.User = new { email, email_verified = verified, sub = subject ?? email, name = "Test Editor" };

        public async Task SignIn(HttpClient client, string email, bool allow = true, bool verified = true, string? subject = null)
        {
            GoogleAccount(email, verified, subject);
            var start = await client.GetAsync("/api/admin/google");
            var state = QueryHelpers.ParseQuery(start.Headers.Location!.Query)["state"];
            var response = await client.GetAsync("/api/admin/google/callback?code=fake&state=" + state);
            Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
            Assert.Equal(allow ? "/events" : "/sign-in?state=denied", response.Headers.Location?.OriginalString);
            if (allow)
            {
                var cookie = Assert.Single(response.Headers.GetValues("Set-Cookie"),
                    header => header.StartsWith("__Host-oggio-admin=", StringComparison.Ordinal));
                Assert.Contains("secure", cookie, StringComparison.OrdinalIgnoreCase);
                Assert.Contains("httponly", cookie, StringComparison.OrdinalIgnoreCase);
                Assert.DoesNotContain("Domain=", cookie, StringComparison.OrdinalIgnoreCase);
            }
        }

        public override async ValueTask DisposeAsync()
        {
            await base.DisposeAsync();
            using var connection = new SqliteConnection(new SqliteConnectionStringBuilder { DataSource = path }.ToString());
            SqliteConnection.ClearPool(connection);
            File.Delete(path);
        }
    }

    // Exercise the real challenge, state, correlation cookie, token exchange
    // and membership checks. Only Google's external responses are fixtures.
    private sealed class GoogleStub : HttpMessageHandler
    {
        public object User { get; set; } = new { };
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            object body = request.Method == HttpMethod.Post
                ? new { access_token = "sample", token_type = "Bearer", expires_in = 3600 }
                : User;
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = JsonContent.Create(body) });
        }
    }
}
