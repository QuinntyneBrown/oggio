// Acceptance Test
// Traces to: L2-303, L2-304, L2-294, L2-298
// Description: Staff add optional details to an event in Oggio Admin. The public event answer carries what is stored and nothing else.
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Oggio.Domain;
using Oggio.Infrastructure;

namespace Oggio.Tests;

public sealed class EventDetailTests
{
    private const string Events = "/api/admin/events";

    // The admin fixture's events, also listed as upcoming so that each has a public page.
    private sealed class Stored(params Listing[] data) : FakeListings(data), Application.IListings
    {
        private readonly Application.EventInventory inventory = new(data, [])
        {
            Upcoming = new([.. data.Select(item => new KnownEvent(item, item.Start.AddDays(-1)))])
        };
        public Task<Application.EventInventory> ReadInventory(CancellationToken token) => Task.FromResult(inventory);
    }

    private static AdminApiTests.Site Site() => new(extend: builder => builder.ConfigureServices(services =>
    {
        var start = new DateTimeOffset(2026, 12, 19, 15, 0, 0, TimeSpan.Zero);
        services.AddSingleton<Application.IListings>(new Stored(new Listing("Swimming", start, start.AddHours(1), "Pool",
            43.65, -79.38, "https://example.org/swim", 0, 0, 120, ["Swimming"], start.AddDays(-1))));
    }));

    private static async Task<(string Id, string Url)> Swimming(HttpClient browser)
    {
        var list = await browser.GetFromJsonAsync<JsonElement>(Events);
        var id = list.GetProperty("events").EnumerateArray()
            .First(e => e.GetProperty("title").GetString() == "Swimming").GetProperty("id").GetString()!;
        return (id, $"{Events}/{id}/details");
    }

    private static async Task<JsonElement> Public(AdminApiTests.Site site, string id)
    {
        using var visitor = site.CreateClient();
        return await visitor.GetFromJsonAsync<JsonElement>("/api/events/" + id[..16]);
    }

    private static object Valid(string version) => new
    {
        version,
        details = new
        {
            summary = "  Lane swimming with floats and slides for under-tens.  ",
            about = new[] { "The shallow pool opens to families.", "", "Lifeguards are on deck throughout." },
            goodToKnow = new[] { "Bring a lock for the lockers", "Family change rooms" },
            ages = "3–10",
            priceNote = "Pay at the desk",
            address = "100 Pool Lane, Toronto",
            organiser = "City pools",
            gettingThere = new { car = "Free parking behind the pool", transit = "Bus 7 stops outside", bike = "" },
            status = "sold-out"
        }
    };

    [Fact]
    public async Task AnEventStartsWithNoDetailsAndThePageSaysWhereItIs()
    {
        await using var site = Site();
        using var browser = site.Browser();
        Assert.Equal(HttpStatusCode.Unauthorized, (await browser.GetAsync(Events + "/x/details")).StatusCode);
        await site.SignIn(browser, "owner@example.org");
        var (id, url) = await Swimming(browser);

        var page = await browser.GetFromJsonAsync<JsonElement>(url);
        Assert.Equal(("Swimming", "Pool"), (page.GetProperty("title").GetString(), page.GetProperty("venue").GetString()));
        Assert.Equal("/e/swimming-pool-" + id[..16], page.GetProperty("address").GetString());
        Assert.Empty(page.GetProperty("details").EnumerateObject());
        Assert.False(page.TryGetProperty("changedBy", out var by) && by.ValueKind != JsonValueKind.Null);
        Assert.Equal(HttpStatusCode.NotFound, (await browser.GetAsync(Events + "/missing/details")).StatusCode);

        var shown = await Public(site, id);
        Assert.False(shown.TryGetProperty("details", out _));
        Assert.False(shown.TryGetProperty("status", out _));
    }

    [Fact]
    public async Task SavedDetailsReachTheEventPageWithinAMinuteAndEmptiedOnesGo()
    {
        await using var site = Site();
        using var browser = site.Browser();
        await site.SignIn(browser, "owner@example.org");
        var (id, url) = await Swimming(browser);
        await Public(site, id);
        var version = (await browser.GetFromJsonAsync<JsonElement>(url)).GetProperty("version").GetString()!;

        var saved = await browser.PutAsJsonAsync(url, Valid(version));
        Assert.Equal(HttpStatusCode.OK, saved.StatusCode);
        var page = await saved.Content.ReadFromJsonAsync<JsonElement>();
        Assert.NotEqual(version, page.GetProperty("version").GetString());
        Assert.Equal("Test Editor", page.GetProperty("changedBy").GetString());
        var stored = page.GetProperty("details");
        Assert.Equal("Lane swimming with floats and slides for under-tens.", stored.GetProperty("summary").GetString());
        Assert.Equal(2, stored.GetProperty("about").GetArrayLength());
        Assert.False(stored.GetProperty("gettingThere").TryGetProperty("bike", out _));

        site.Clock.Advance(TimeSpan.FromSeconds(61));
        var shown = await Public(site, id);
        Assert.Equal("sold-out", shown.GetProperty("status").GetString());
        var details = shown.GetProperty("details");
        Assert.Equal("Lane swimming with floats and slides for under-tens.", details.GetProperty("summary").GetString());
        Assert.Equal(["The shallow pool opens to families.", "Lifeguards are on deck throughout."],
            details.GetProperty("about").EnumerateArray().Select(p => p.GetString()));
        Assert.Equal("Bus 7 stops outside", details.GetProperty("gettingThere").GetProperty("transit").GetString());
        Assert.Equal(("3–10", "Pay at the desk", "100 Pool Lane, Toronto", "City pools"), (details.GetProperty("ages").GetString(),
            details.GetProperty("priceNote").GetString(), details.GetProperty("address").GetString(), details.GetProperty("organiser").GetString()));
        Assert.False(details.TryGetProperty("status", out _));
        Assert.DoesNotContain("Test Editor", shown.GetRawText());

        version = page.GetProperty("version").GetString()!;
        var cleared = await browser.PutAsJsonAsync(url, new { version, details = new { summary = "Just a summary", status = "" } });
        Assert.Equal(HttpStatusCode.OK, cleared.StatusCode);
        Assert.Equal(["summary"], (await cleared.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("details").EnumerateObject().Select(p => p.Name));
        site.Clock.Advance(TimeSpan.FromSeconds(61));
        shown = await Public(site, id);
        Assert.False(shown.TryGetProperty("status", out _));
        Assert.Equal(["summary"], shown.GetProperty("details").EnumerateObject().Select(p => p.Name));
    }

    public static TheoryData<string, string> Refused => new()
    {
        { "summary", JsonSerializer.Serialize(new string('x', 201)) },
        { "summary", "\"See https://example.org\"" },
        { "summary", "\"Visit www.example.org\"" },
        { "summary", "\"Two\\nlines\"" },
        { "summary", "42" },
        { "about", "[\"1\",\"2\",\"3\",\"4\",\"5\"]" },
        { "about", "\"one paragraph\"" },
        { "goodToKnow", JsonSerializer.Serialize(new[] { new string('x', 81) }) },
        { "gettingThere", "{\"boat\":\"Row\"}" },
        { "status", "\"postponed\"" },
        { "colour", "\"blue\"" }
    };

    [Theory, MemberData(nameof(Refused))]
    public async Task AnInvalidDetailIsNamedAndNothingIsStored(string key, string json)
    {
        await using var site = Site();
        using var browser = site.Browser();
        await site.SignIn(browser, "owner@example.org");
        var (_, url) = await Swimming(browser);
        var version = (await browser.GetFromJsonAsync<JsonElement>(url)).GetProperty("version").GetString()!;
        var body = JsonSerializer.Serialize(new Dictionary<string, object>
        {
            ["version"] = version,
            ["details"] = new Dictionary<string, JsonElement> { ["ages"] = JsonSerializer.SerializeToElement("3–10"), [key] = JsonDocument.Parse(json).RootElement }
        });

        var response = await browser.PutAsync(url, new StringContent(body, System.Text.Encoding.UTF8, "application/json"));
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.True(problem.GetProperty("errors").TryGetProperty(key, out var messages), problem.GetRawText());
        Assert.NotEmpty(messages.EnumerateArray());
        Assert.Empty((await browser.GetFromJsonAsync<JsonElement>(url)).GetProperty("details").EnumerateObject());
    }

    [Fact]
    public async Task ASaveFromAnOlderVersionIsRefusedAndOnlyAdminsMayWrite()
    {
        await using var site = Site();
        using var browser = site.Browser();
        await site.SignIn(browser, "owner@example.org");
        var (id, url) = await Swimming(browser);
        var version = (await browser.GetFromJsonAsync<JsonElement>(url)).GetProperty("version").GetString()!;
        Assert.Equal(HttpStatusCode.OK, (await browser.PutAsJsonAsync(url, new { version, details = new { ages = "3–10" } })).StatusCode);

        var stale = await browser.PutAsJsonAsync(url, new { version, details = new { ages = "All ages" } });
        Assert.Equal(HttpStatusCode.Conflict, stale.StatusCode);
        Assert.Equal("3–10", (await browser.GetFromJsonAsync<JsonElement>(url)).GetProperty("details").GetProperty("ages").GetString());

        browser.DefaultRequestHeaders.Remove("X-Oggio-Admin");
        Assert.Equal(HttpStatusCode.Forbidden, (await browser.PutAsJsonAsync(url, new { version, details = new { } })).StatusCode);
        using var stranger = site.Browser();
        Assert.Equal(HttpStatusCode.Unauthorized, (await stranger.PutAsJsonAsync(url, new { version, details = new { } })).StatusCode);
        using var visitor = site.CreateClient();
        Assert.NotEqual(HttpStatusCode.OK, (await visitor.GetAsync($"/api/admin/events/{id}/details")).StatusCode);
    }

    [Fact]
    public async Task AStoredKeyThisReleaseDoesNotKnowIsIgnored()
    {
        await using var site = Site();
        using var browser = site.Browser();
        await site.SignIn(browser, "owner@example.org");
        var (id, _) = await Swimming(browser);
        using (var scope = site.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<FamilyDb>();
            db.EventDetails.Add(new() { EventId = id, Key = "mascot", Value = "\"Otter\"", ChangedBy = "Later release", ChangedTicks = 1 });
            db.EventDetails.Add(new() { EventId = id, Key = "summary", Value = "{broken", ChangedBy = "Later release", ChangedTicks = 1 });
            db.EventDetails.Add(new() { EventId = id, Key = "ages", Value = "\"5+\"", ChangedBy = "Later release", ChangedTicks = 1 });
            db.AdminDocuments.Add(new() { Id = EventDetailStore.RevisionId, Data = "{}", Version = Guid.NewGuid() });
            await db.SaveChangesAsync();
        }
        var shown = await Public(site, id);
        Assert.Equal(["ages"], shown.GetProperty("details").EnumerateObject().Select(p => p.Name));
    }

    [Fact]
    public void EveryKnownKeyHasALimitAndReadsBackAsStored()
    {
        Assert.Equal(["summary", "about", "goodToKnow", "ages", "priceNote", "address", "organiser", "gettingThere", "status"], DetailKeys.All);
        var (stored, problem) = DetailKeys.Check("goodToKnow", JsonSerializer.SerializeToElement(new[] { " Wellies ", "" }));
        Assert.Equal(("[\"Wellies\"]", null), (stored, problem));
        Assert.Equal((null, null), DetailKeys.Check("summary", JsonSerializer.SerializeToElement("   ")));
        Assert.True(new EventDetails().Empty);
        Assert.False(DetailKeys.Read([new("status", "\"cancelled\"")]).Empty);
    }

    // L2-294 criterion 3.
    [Fact]
    public async Task PhotosWithAltTextShowOnTheEventPageCoverFirst()
    {
        await using var site = Site();
        using var browser = site.Browser();
        await site.SignIn(browser, "owner@example.org");
        var (id, _) = await Swimming(browser);
        var gallery = $"{Events}/{id}/images";
        var first = (await AdminApiTests.Upload(browser, gallery)).Images.Last();
        var second = (await AdminApiTests.Upload(browser, gallery)).Images.Last();
        var silent = (await AdminApiTests.Upload(browser, gallery)).Images.Last();
        await browser.PutAsJsonAsync($"{gallery}/{first.Id}/alt", new { alt = "Children in the shallow pool" });
        await browser.PutAsJsonAsync($"{gallery}/{second.Id}/alt", new { alt = "The slide" });
        await browser.PutAsync($"{gallery}/{second.Id}/cover", null);

        var photos = (await Public(site, id)).GetProperty("photos").EnumerateArray().ToArray();
        Assert.Equal(["The slide", "Children in the shallow pool"], photos.Select(p => p.GetProperty("alt").GetString()));
        var src = photos[0].GetProperty("src").GetString()!;
        Assert.Equal($"/api/events/{id[..16]}/photos/{second.Id}", src);
        using var visitor = site.CreateClient();
        var picture = await visitor.GetAsync(src);
        Assert.Equal((HttpStatusCode.OK, "image/"), (picture.StatusCode, picture.Content.Headers.ContentType!.MediaType![..6]));
        Assert.True(picture.Headers.CacheControl!.Public);
        Assert.Equal(HttpStatusCode.NotFound, (await visitor.GetAsync($"/api/events/{id[..16]}/photos/{silent.Id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await visitor.GetAsync($"/api/events/0000000000000000/photos/{second.Id}")).StatusCode);
    }

    // L2-367 criteria 1 and 4.
    [Fact]
    public async Task AGeneratedPhotoIsMarkedAsAnIllustrationAndNothingElseIsSaid()
    {
        await using var site = Site();
        using var browser = site.Browser();
        await site.SignIn(browser, "owner@example.org");
        var (id, _) = await Swimming(browser);
        var gallery = $"{Events}/{id}/images";
        var made = (await AdminApiTests.Upload(browser, gallery)).Images.Last();
        var taken = (await AdminApiTests.Upload(browser, gallery)).Images.Last();
        await browser.PutAsJsonAsync($"{gallery}/{made.Id}/alt", new { alt = "A drawing of a pool" });
        await browser.PutAsJsonAsync($"{gallery}/{taken.Id}/alt", new { alt = "The slide" });
        await using (var scope = site.Services.CreateAsyncScope())
        {
            // As Oggio Admin and og record a picture from Nano Banana (L2-350, L2-364).
            var db = scope.ServiceProvider.GetRequiredService<FamilyDb>();
            var row = await db.AdminDocuments.SingleAsync(doc => doc.Id == "catalogue");
            var state = JsonSerializer.Deserialize<Catalogue>(row.Data)!;
            state.Edits[id] = state.Edits[id] with
            {
                Images = [.. state.Edits[id].Images.Select(image => image.Id != made.Id ? image
                    : image with { Origin = "generated", Model = "gemini-2.5-flash-image", Prompt = "A private prompt" })]
            };
            row.Data = JsonSerializer.Serialize(state);
            row.Version = Guid.NewGuid();
            await db.SaveChangesAsync();
        }

        using var visitor = site.CreateClient();
        var body = await visitor.GetStringAsync("/api/events/" + id[..16]);
        var photos = JsonDocument.Parse(body).RootElement.GetProperty("photos").EnumerateArray().ToArray();
        Assert.True(photos[0].GetProperty("illustration").GetBoolean());
        Assert.False(photos[1].TryGetProperty("illustration", out _));
        Assert.DoesNotContain("A private prompt", body);
        Assert.DoesNotContain("gemini", body);
    }
}
