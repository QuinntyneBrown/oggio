// Acceptance Test
// Traces to: L2-329, L2-093, L2-341
// Description: An admin builds a collection's page from ordered sections of four kinds, and the server checks each one again.
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Oggio.Application;
using Oggio.Application.Collections;
using Oggio.Domain;
using Oggio.Infrastructure;

namespace Oggio.Tests;

public sealed class AdminCollectionSectionsTests : IAsyncLifetime
{
    /// <summary>The sections a new collection starts with, as its editor sends them back.</summary>
    public static readonly object[] Made =
    [
        new { kind = "carousel", title = "Everything in this collection", source = "self", limit = 30 },
        new { kind = "signup", heading = "Get updates", text = "We’ll email you when new events are added." }
    ];

    private const string Path = "/api/admin/collections";
    private sealed class Stored(Listing[] data) : FakeListings(data), IListings
    {
        private readonly EventInventory inventory = new(data, []) { Upcoming = new([.. data.Select(item => new KnownEvent(item, item.Start))]) };
        Task<EventInventory> IListings.ReadInventory(CancellationToken token) => Task.FromResult(inventory);
    }

    // The site's clock starts on Friday 18 December 2026, 4:30 PM in Toronto.
    private static readonly DateTimeOffset Now = new(2026, 12, 18, 21, 30, 0, TimeSpan.Zero);
    private static Listing Event(string title, double days) => new(title, Now.AddDays(days), Now.AddDays(days).AddHours(1), "Main branch",
        43.65, -79.38, "https://example.org/" + title.Replace(' ', '-'), 0, 0, 120, ["Storytime"], Now);
    private static readonly Listing Tonight = Event("Story by the fire", 0.1);
    private static readonly Listing Plain = Event("Story with no picture", 4);
    private static string Id(Listing item) => Verification.EventId(item);
    private static readonly string Photo = Guid.NewGuid().ToString("N");

    private readonly AdminApiTests.Site site = new(extend: builder => builder.UseSetting("Collections:Enabled", "true")
        .ConfigureServices(services => services.AddSingleton<IListings>(new Stored([Tonight, Plain]))));
    private HttpClient admin = null!;
    private Guid collection;

    public async Task InitializeAsync()
    {
        admin = site.Browser();
        await site.SignIn(admin, "owner@example.org");
        await Change<Catalogue>("catalogue", catalogue => catalogue.Edits[Id(Tonight)] =
            AdminEvent.From(Tonight) with { CoverId = Photo, Images = [new(Photo, "", "A fire", "", "", "", "")] });
        collection = await Create("Little Ones");
    }

    public async Task DisposeAsync()
    {
        admin.Dispose();
        await site.DisposeAsync();
    }

    private async Task<Guid> Create(string name) => (await (await admin.PostAsJsonAsync(Path, new { name })).Content
        .ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();

    private async Task Change<T>(string document, Action<T> change)
    {
        await using var scope = site.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<FamilyDb>();
        var row = await db.AdminDocuments.SingleAsync(doc => doc.Id == document);
        var data = JsonSerializer.Deserialize<T>(row.Data)!;
        change(data);
        row.Data = JsonSerializer.Serialize(data);
        await db.SaveChangesAsync();
    }

    private Task Place(Guid id, Func<StoredCollection, StoredCollection> change) => Change<CollectionBook>("collections", book =>
    {
        var index = book.Collections.FindIndex(item => item.Id == id);
        book.Collections[index] = change(book.Collections[index]);
    });

    private Task<HttpResponseMessage> Save(int version, params object?[] sections) => admin.PutAsJsonAsync($"{Path}/{collection}",
        new { version, name = "Little Ones", tagline = "", intro = "", slug = "little-ones", hero = (object?)null, eventIds = Array.Empty<string>(), sections });

    private async Task<JsonElement> Saved(int version, params object?[] sections)
    {
        var response = await Save(version, sections);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return await response.Content.ReadFromJsonAsync<JsonElement>();
    }

    private async Task Refused(string field, string detail, params object?[] sections)
    {
        var response = await Save(1, sections);
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal((field, detail), (problem.GetProperty("field").GetString(), problem.GetProperty("detail").GetString()));
    }

    private static string[] Kinds(JsonElement detail) =>
        [.. detail.GetProperty("sections").EnumerateArray().Select(x => x.GetProperty("kind").GetString()!)];
    private static object Text(string heading = "Before you go", string text = "Pack water.") => new { kind = "text", heading, text };
    private static object Carousel(string title = "Weekend", string source = "self", int limit = 12) => new { kind = "carousel", title, source, limit };
    private static object Featured(string eventId, string why = "Cosy.") => new { kind = "featured", eventId, why };

    // L2-329 criteria 1, 3 and 10.
    [Fact]
    public async Task ThePageKeepsItsSectionsInOrder()
    {
        var opened = await admin.GetFromJsonAsync<JsonElement>($"{Path}/{collection}");
        Assert.Equal(["carousel", "signup"], Kinds(opened));
        // What a new collection starts with, sent back, changes nothing.
        Assert.Equal(1, (await Saved(1, Made)).GetProperty("version").GetInt32());

        var saved = await Saved(1, Featured(Id(Tonight), " Cosy. "), Text(" Before you go ", "Pack water.\r\n\r\nAnd a hat. "), Made[1], Made[0]);
        Assert.Equal(["featured", "text", "signup", "carousel"], Kinds(saved));
        Assert.Equal("changed the sections", saved.GetProperty("history")[0].GetProperty("summary").GetString());
        var sections = saved.GetProperty("sections");
        Assert.Equal("Cosy.", sections[0].GetProperty("why").GetString());
        Assert.Equal(("Before you go", "Pack water.\n\nAnd a hat."),
            (sections[1].GetProperty("heading").GetString(), sections[1].GetProperty("text").GetString()));
        Assert.Equal("Story by the fire", saved.GetProperty("featured")[0].GetProperty("title").GetString());
    }

    // L2-329 criterion 3.
    [Fact]
    public async Task APageHasOneToTwelveSectionsAndOneSignup()
    {
        await Refused("sections", "A page has 1 to 12 sections.");
        await Refused("sections", "A page has 1 to 12 sections.", [.. Enumerable.Repeat(Text(), 13)]);
        await Refused("sections", "A page has one email signup at most.", Made[1], Made[1]);
        await Refused("sections", "Choose a carousel, a text, a featured event or an email signup.", new { kind = "video" });
        await Refused("sections", "Choose a carousel, a text, a featured event or an email signup.", (object?)null);
        Assert.Equal(12, Kinds(await Saved(1, [.. Enumerable.Repeat(Text(), 12)])).Length);
    }

    // L2-329 criteria 4, 6, 7 and 8. A draft can wait for its words, as it can for its tagline.
    [Fact]
    public async Task EachKindHasItsLimits()
    {
        string Long(int length) => new('a', length);
        await Refused("sections.1.title", "Use up to 40 characters.", Text(), Carousel(Long(41)));
        foreach (var limit in new[] { 0, 31 })
            await Refused("sections.0.limit", "Show 1 to 30 events.", Carousel(limit: limit));
        await Refused("sections.0.heading", "Use up to 60 characters.", Text(Long(61)));
        await Refused("sections.0.text", "Use up to 1,200 characters.", Text(text: Long(1201)));
        await Refused("sections.0.why", "Use up to 280 characters.", Featured(Id(Tonight), Long(281)));
        await Refused("sections.0.text", "Use up to 200 characters.", new { kind = "signup", heading = "Get updates", text = Long(201) });
        await Saved(1, Carousel(Long(40), limit: 30), Text(Long(60), Long(1200)), Featured(Id(Tonight), Long(280)));
        await Saved(2, Carousel(""), Text("", ""), Featured("", ""), new { kind = "signup", heading = (string?)null, text = (string?)null });
    }

    // L2-329 criterion 11. The editor draws a carousel of another collection from this.
    [Fact]
    public async Task AnotherCollectionComesWithTheEventsItWouldShow()
    {
        var free = await Create("Free This Summer");
        var soon = await Create("Rainy Days");
        EventChoice both = new("picked", [Id(Plain), Id(Tonight)]);
        // Families see the published version, so a newer draft does not count.
        await Place(free, item => item with { Live = item.Draft with { Events = both }, PublishedAt = Now });
        await Place(soon, item => item with { Draft = item.Draft with { Events = both }, GoesLiveAt = Now.AddDays(2) });

        var others = (await admin.GetFromJsonAsync<JsonElement>($"{Path}/{collection}")).GetProperty("others");
        Assert.Equal(2, others.GetArrayLength());
        foreach (var other in others.EnumerateArray())
        {
            // The one with no picture is never shown.
            Assert.Equal(1, other.GetProperty("events").GetInt32());
            Assert.Equal(["/api/admin/photos/" + Photo], other.GetProperty("photos").EnumerateArray().Select(x => x.GetString()));
        }
    }

    // L2-329 criterion 4.
    [Fact]
    public async Task ACarouselCanShowAnotherCollectionFamiliesCanReach()
    {
        var free = await Create("Free This Summer");
        var draft = await Create("Dinosaur Days");
        var soon = await Create("Rainy Days");
        await Place(free, item => item with { Live = item.Draft, PublishedAt = Now });
        await Place(soon, item => item with { GoesLiveAt = Now.AddDays(2) });

        var opened = await admin.GetFromJsonAsync<JsonElement>($"{Path}/{collection}");
        Assert.Equal(["Free This Summer", "Rainy Days"], opened.GetProperty("others").EnumerateArray().Select(x => x.GetProperty("name").GetString()));
        const string detail = "Choose a published or scheduled collection.";
        foreach (var source in new[] { draft.ToString(), collection.ToString(), Guid.NewGuid().ToString(), "everything" })
            await Refused("sections.0.source", detail, Carousel(source: source));
        await Saved(1, Carousel(source: free.ToString()), Carousel(source: soon.ToString()));

        // One that is unpublished later stays until someone changes it, so other work can still be saved.
        await Place(free, item => item with { Live = null, PublishedAt = null });
        var saved = await Saved(2, Text(), Carousel(source: free.ToString()));
        Assert.Equal(free.ToString(), saved.GetProperty("sections")[1].GetProperty("source").GetString());
        Assert.Equal(["Rainy Days"], saved.GetProperty("others").EnumerateArray().Select(x => x.GetProperty("name").GetString()));
    }

    // L2-329 criterion 7.
    [Fact]
    public async Task AFeaturedEventMustBeOneThatCanBeShown()
    {
        foreach (var id in new[] { Id(Plain), "unknown" })
            await Refused("sections.0.eventId", "This event can’t be shown. Choose another.", Featured(id));
        await Saved(1, Featured(Id(Tonight)));
        site.Clock.Advance(TimeSpan.FromHours(6));
        var opened = await admin.GetFromJsonAsync<JsonElement>($"{Path}/{collection}");
        Assert.Equal(Id(Tonight), opened.GetProperty("sections")[0].GetProperty("eventId").GetString());
        Assert.Empty(opened.GetProperty("featured").EnumerateArray());
        // It has ended, and other work can still be saved.
        await Saved(2, Featured(Id(Tonight)), Text());
    }

    [Fact]
    public async Task ASaveMustSayWhatTheSectionsAre()
    {
        var body = new { version = 1, name = "Little Ones", tagline = "", intro = "", slug = "little-ones", hero = (object?)null, eventIds = Array.Empty<string>() };
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.PutAsJsonAsync($"{Path}/{collection}", body)).StatusCode);
        await Refused("sections", "A page has 1 to 12 sections.", null!);
        Assert.Equal(HttpStatusCode.BadRequest, (await Save(1, new { kind = "text", heading = "a", text = "b", html = "<b>" })).StatusCode);
    }

    // L2-093: the largest page an admin can write must fit, in any alphabet.
    [Fact]
    public async Task TheLongestPageCanBeSavedAndNothingLarger()
    {
        var words = new string('語', 1200);
        Assert.Equal(HttpStatusCode.OK, (await Send([.. Enumerable.Repeat(Text(new('語', 60), words), 12)])).StatusCode);
        Assert.Equal(HttpStatusCode.RequestEntityTooLarge, (await Send([.. Enumerable.Repeat(Text(text: words), 30)])).StatusCode);

        // A browser sends letters as they are. JsonContent would escape each one.
        Task<HttpResponseMessage> Send(object[] sections) => admin.PutAsync($"{Path}/{collection}", new StringContent(JsonSerializer.Serialize(
            new { version = 1, name = "Little Ones", tagline = "", intro = "", slug = "little-ones", hero = (object?)null, eventIds = Array.Empty<string>(), sections },
            new JsonSerializerOptions { Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping }), System.Text.Encoding.UTF8, "application/json"));
    }
}
