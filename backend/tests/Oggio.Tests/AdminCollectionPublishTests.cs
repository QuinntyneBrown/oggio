// Acceptance Test
// Traces to: L2-330, L2-341, L2-093
// Description: An admin publishes a collection. One request saves and publishes it, the page is live at once, and nothing unfinished goes out.
using System.Net;
using System.Net.Http.Json;
using System.Text.Encodings.Web;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Oggio.Application;
using Oggio.Application.Collections;
using Oggio.Domain;
using Oggio.Infrastructure;

namespace Oggio.Tests;

public sealed class AdminCollectionPublishTests : IAsyncLifetime
{
    private const string Path = "/api/admin/collections";
    private sealed class Stored(Listing[] data) : FakeListings(data), IListings
    {
        private readonly EventInventory inventory = new(data, []) { Upcoming = new([.. data.Select(item => new KnownEvent(item, item.Start))]) };
        Task<EventInventory> IListings.ReadInventory(CancellationToken token) => Task.FromResult(inventory);
    }

    // The site's clock starts on Friday 18 December 2026, 4:30 PM in Toronto.
    private static readonly DateTimeOffset Now = new(2026, 12, 18, 21, 30, 0, TimeSpan.Zero);
    private static readonly Listing Tonight = new("Story by the fire", Now.AddHours(2), Now.AddHours(3), "Main branch",
        43.65, -79.38, "https://example.org/fire", 0, 0, 120, ["Storytime"], Now);
    private static readonly string Event = Verification.EventId(Tonight);
    private static readonly Guid Photo = Guid.NewGuid();
    private static readonly HeroImage Hero = new(Photo.ToString("N"), "Children by a fire", "middle");
    private static readonly object[] Sections = [new { kind = "carousel", title = "Everything", source = "self", limit = 30 }];

    private readonly AdminApiTests.Site site = new(extend: builder => builder.UseSetting("Collections:Enabled", "true")
        .ConfigureServices(services => services.AddSingleton<IListings>(new Stored([Tonight]))));
    private HttpClient admin = null!;
    private Guid collection;

    public async Task InitializeAsync()
    {
        admin = site.Browser();
        await site.SignIn(admin, "owner@example.org");
        await Change(db =>
        {
            db.AdminPhotos.Add(new() { Id = Photo, Bytes = [1], ContentType = "image/jpeg" });
            var row = db.AdminDocuments.Single(doc => doc.Id == "catalogue");
            var catalogue = JsonSerializer.Deserialize<Catalogue>(row.Data)!;
            catalogue.Edits[Event] = AdminEvent.From(Tonight) with { CoverId = Hero.PhotoId, Images = [new(Hero.PhotoId, "", "A fire", "", "", "", "")] };
            row.Data = JsonSerializer.Serialize(catalogue);
        });
        collection = (await (await admin.PostAsJsonAsync(Path, new { name = "Little Ones" })).Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();
    }

    public async Task DisposeAsync()
    {
        admin.Dispose();
        await site.DisposeAsync();
    }

    private async Task Change(Action<FamilyDb> change)
    {
        await using var scope = site.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<FamilyDb>();
        change(db);
        await db.SaveChangesAsync();
    }

    private static object Body(int version, string name = "Little Ones", string tagline = "Small outings", string slug = "little-ones",
        object? hero = null, string[]? eventIds = null, object[]? sections = null) =>
        new { version, name, tagline, intro = "", slug, hero = hero ?? Hero, eventIds = eventIds ?? [Event], sections = sections ?? Sections };

    private Task<HttpResponseMessage> Publish(object body) => admin.PostAsJsonAsync($"{Path}/{collection}/publish", body);

    private static async Task<JsonElement> Ok(HttpResponseMessage response)
    {
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return await response.Content.ReadFromJsonAsync<JsonElement>();
    }

    private async Task Refused(string field, string detail, object body)
    {
        var response = await Publish(body);
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal((field, detail), (problem.GetProperty("field").GetString(), problem.GetProperty("detail").GetString()));
    }

    private static string[] History(JsonElement detail) =>
        [.. detail.GetProperty("history").EnumerateArray().Select(x => x.GetProperty("summary").GetString()!)];

    // L2-384 criterion 8: an editor chooses the featured collection, only a published one, and the public list follows.
    [Fact]
    public async Task AnEditorChoosesTheFeaturedCollectionAndOnlyAPublishedOneCanLead()
    {
        var refused = await admin.PutAsJsonAsync($"{Path}/featured", new { slug = "little-ones" });
        Assert.Equal(HttpStatusCode.BadRequest, refused.StatusCode);
        Assert.True((await Publish(Body(1))).IsSuccessStatusCode);

        Assert.True((await admin.PutAsJsonAsync($"{Path}/featured", new { slug = "little-ones" })).IsSuccessStatusCode);
        Assert.Equal("little-ones", (await admin.GetFromJsonAsync<JsonElement>($"{Path}/featured")).GetProperty("slug").GetString());
        var ordered = await admin.PutAsJsonAsync($"{Path}/featured", new { slug = "little-ones", order = new[] { "little-ones" } });
        Assert.True(ordered.IsSuccessStatusCode, await ordered.Content.ReadAsStringAsync());
        Assert.Equal(["little-ones"], (await admin.GetFromJsonAsync<JsonElement>($"{Path}/featured")).GetProperty("order").EnumerateArray().Select(x => x.GetString()));
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.PutAsJsonAsync($"{Path}/featured", new { slug = "little-ones", order = new[] { "nowhere" } })).StatusCode);
        Assert.True((await admin.PutAsJsonAsync($"{Path}/featured", new { slug = (string?)null })).IsSuccessStatusCode);
        Assert.Equal(JsonValueKind.Null, (await admin.GetFromJsonAsync<JsonElement>($"{Path}/featured")).GetProperty("slug").ValueKind);
    }

    // L2-330 criterion 5: live at once, for anyone.
    [Fact]
    public async Task PublishingSavesTheDraftAndOpensThePage()
    {
        using var visitor = site.Browser();
        const string page = "https://oggio.ca/api/collections/little-ones";
        Assert.Equal(HttpStatusCode.NotFound, (await visitor.GetAsync(page)).StatusCode);

        var published = await Ok(await Publish(Body(1)));
        Assert.Equal("published", published.GetProperty("row").GetProperty("status").GetString());
        Assert.False(published.GetProperty("unpublished").GetBoolean());
        Assert.Equal(["published it", "changed the tagline, hero image, events and sections", "created it"], History(published));

        var view = await Ok(await visitor.GetAsync(page));
        Assert.Equal("Small outings", view.GetProperty("tagline").GetString());
        Assert.Equal("2026-12-18", view.GetProperty("updatedOn").GetString());
        Assert.Equal("Story by the fire", view.GetProperty("sections")[0].GetProperty("events")[0].GetProperty("title").GetString());
    }

    // L2-330 criteria 1 and 2: a saved draft waits, and can be published later with nothing new typed.
    [Fact]
    public async Task ASavedDraftWaitsForTheNextPublish()
    {
        using var visitor = site.Browser();
        async Task<string?> Tagline() => (await Ok(await visitor.GetAsync("https://oggio.ca/api/collections/little-ones"))).GetProperty("tagline").GetString();
        var version = (await Ok(await Publish(Body(1)))).GetProperty("version").GetInt32();
        var saved = await Ok(await admin.PutAsJsonAsync($"{Path}/{collection}", Body(version, tagline: "Tiny outings")));
        Assert.True(saved.GetProperty("unpublished").GetBoolean());
        Assert.Equal("Small outings", await Tagline());

        var published = await Ok(await Publish(Body(saved.GetProperty("version").GetInt32(), tagline: "Tiny outings")));
        Assert.Equal("Tiny outings", await Tagline());
        Assert.False(published.GetProperty("unpublished").GetBoolean());
        // Publishing the same page again changes nothing.
        var same = await Ok(await Publish(Body(published.GetProperty("version").GetInt32(), tagline: "Tiny outings")));
        Assert.Equal(published.GetProperty("version").GetInt32(), same.GetProperty("version").GetInt32());
        Assert.Equal(History(published), History(same));
    }

    // L2-326 criterion 4: a changed address applies with the publish, and the old one leads to it.
    [Fact]
    public async Task AChangedAddressMovesWithThePublish()
    {
        var version = (await Ok(await Publish(Body(1)))).GetProperty("version").GetInt32();
        var moved = await Ok(await Publish(Body(version, slug: "tiny-ones")));
        Assert.Equal("tiny-ones", moved.GetProperty("row").GetProperty("slug").GetString());
        using var visitor = site.Browser();
        Assert.Equal(HttpStatusCode.OK, (await visitor.GetAsync("https://oggio.ca/api/collections/tiny-ones")).StatusCode);
        var old = await visitor.GetAsync("https://oggio.ca/api/collections/little-ones");
        Assert.Contains("tiny-ones", old.Headers.Location?.ToString() ?? await old.Content.ReadAsStringAsync());
    }

    // L2-330 criterion 4.
    [Fact]
    public async Task NothingUnfinishedIsPublished()
    {
        await Refused("name", "Enter a name.", Body(1, name: " "));
        await Refused("tagline", "Enter a tagline.", Body(1, tagline: " "));
        await Refused("hero", "Choose a hero image.", new { version = 1, name = "A", tagline = "B", intro = "", slug = "little-ones", hero = (object?)null, eventIds = new[] { Event }, sections = Sections });
        await Refused("alt", "Enter alt text.", Body(1, hero: Hero with { Alt = "" }));
        object Text(string heading, string text) => new { kind = "text", heading, text };
        await Refused("sections.1.title", "Enter a title.", Body(1, sections: [Text("A", "B"), new { kind = "carousel", title = "", source = "self", limit = 3 }]));
        await Refused("sections.0.heading", "Enter a heading.", Body(1, sections: [Text("", "B")]));
        await Refused("sections.0.text", "Enter some text.", Body(1, sections: [Text("A", "")]));
        await Refused("sections.0.eventId", "Choose an event.", Body(1, sections: [new { kind = "featured", eventId = "", why = "Cosy." }]));
        await Refused("sections.0.why", "Say why you picked it.", Body(1, sections: [new { kind = "featured", eventId = Event, why = "" }]));
        await Refused("sections", "No section shows anything yet. Choose events or add a text.", Body(1, eventIds: []));

        var opened = await Ok(await admin.GetAsync($"{Path}/{collection}"));
        Assert.Equal(("draft", 1), (opened.GetProperty("row").GetProperty("status").GetString(), opened.GetProperty("version").GetInt32()));
        Assert.Equal("", opened.GetProperty("draft").GetProperty("tagline").GetString());
        await Ok(await Publish(Body(1, eventIds: [], sections: [Text("Before you go", "Pack water.")])));
    }

    // L2-341 criteria 1 and 5, and L2-093: the body may be as long as a save's.
    [Fact]
    public async Task OnlyAnAdminPublishesTheVersionTheyOpened()
    {
        using var visitor = site.Browser();
        Assert.Equal(HttpStatusCode.Unauthorized, (await visitor.PostAsJsonAsync($"{Path}/{collection}/publish", Body(1))).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await admin.PostAsJsonAsync($"{Path}/{Guid.NewGuid()}/publish", Body(1))).StatusCode);
        object[] full = [.. Enumerable.Repeat(new { kind = "text", heading = "A", text = new string('é', 1200) }, 12)];
        // A browser sends letters as they are, so the test does too.
        await Ok(await admin.PostAsJsonAsync($"{Path}/{collection}/publish", Body(1, sections: full),
            new JsonSerializerOptions(JsonSerializerDefaults.Web) { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping }));
        Assert.Equal(HttpStatusCode.Conflict, (await Publish(Body(1))).StatusCode);
    }
}
