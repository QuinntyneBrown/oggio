// Acceptance Test
// Traces to: L2-328, L2-329, L2-330, L2-333, L2-341, L2-396
// Description: An admin chooses events by a rule. The server works them out for the editor, the list and the public page, and new events join by themselves.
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
using Oggio.Infrastructure.Scores;

namespace Oggio.Tests;

public sealed class AdminCollectionRuleTests : IAsyncLifetime
{
    private const string Path = "/api/admin/collections";
    private const string Page = "https://oggio.ca/api/collections/little-ones";

    // Pages read the stored inventory, which the plain fake leaves empty.
    private sealed class Stored(Listing[] data) : FakeListings(data), IListings
    {
        private readonly EventInventory inventory = new(data, []) { Upcoming = new([.. data.Select(item => new KnownEvent(item, item.Start))]) };
        Task<EventInventory> IListings.ReadInventory(CancellationToken token) => Task.FromResult(inventory);
    }

    // The site's clock starts on Friday 18 December 2026, 4:30 PM in Toronto.
    private static readonly DateTimeOffset Now = new(2026, 12, 18, 21, 30, 0, TimeSpan.Zero);
    private static Listing Event(string title, double days, string activity, decimal? price = 0) => new(title, Now.AddDays(days), Now.AddDays(days).AddHours(1),
        "Main branch", 43.65, -79.38, "https://example.org/" + title.Replace(' ', '-'), price, 0, 120, [activity], Now);

    private static readonly Listing Tonight = Event("Story by the fire", 0.1, "Storytime");
    private static readonly Listing Swim = Event("Family swim", 2, "Swimming", 5) with { Provider = "City Pools" };
    // Half past midnight on Sunday in Halifax, still Saturday in Toronto.
    private static readonly Listing East = Event("Night swim", 31 / 24.0, "Swimming") with { Latitude = 44.65, Longitude = -63.59 };
    private static readonly Listing Plain = Event("Swim with no picture", 4, "Swimming");
    private static readonly Listing Unchecked = Event("Swim not published", 5, "Swimming") with { VerifiedAt = null };
    private static readonly Listing Over = Event("Swim that ended", -1, "Swimming");
    private static readonly Listing[] Many = [.. Enumerable.Range(0, 220).Select(n => Event($"Puppet show {n:000}", 10 + n * 0.01, "Theatre"))];
    private static string Id(Listing item) => Verification.EventId(item);
    private static readonly Guid Photo = Guid.NewGuid();
    private static readonly HeroImage Hero = new(Photo.ToString("N"), "Children by a fire", "middle");

    private readonly AdminApiTests.Site site = new(extend: builder => builder.UseSetting("Collections:Enabled", "true")
        .ConfigureServices(services => services.AddSingleton<IListings>(new Stored([Tonight, Swim, East, Plain, Unchecked, Over, .. Many]))));
    private HttpClient admin = null!;
    private HttpClient visitor = null!;
    private Guid collection;

    public async Task InitializeAsync()
    {
        admin = site.Browser();
        visitor = site.Browser();
        await site.SignIn(admin, "owner@example.org");
        await Change(db =>
        {
            db.AdminPhotos.Add(new() { Id = Photo, Bytes = [1], ContentType = "image/jpeg" });
            db.EventScores.Add(new() { Id = Id(Swim), Data = JsonSerializer.Serialize(ScoreState.First(new(88, [], [], null, null, Now))) });
        });
        await Picture([Tonight, Swim, East, Unchecked, Over, .. Many]);
        collection = (await Ok(await admin.PostAsJsonAsync(Path, new { name = "Little Ones" }), HttpStatusCode.Created)).GetProperty("id").GetGuid();
    }

    public async Task DisposeAsync()
    {
        admin.Dispose();
        visitor.Dispose();
        await site.DisposeAsync();
    }

    private async Task Change(Action<FamilyDb> change)
    {
        await using var scope = site.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<FamilyDb>();
        change(db);
        await db.SaveChangesAsync();
    }

    private Task Picture(params Listing[] events) => Change(db =>
    {
        var row = db.AdminDocuments.Single(doc => doc.Id == "catalogue");
        var catalogue = JsonSerializer.Deserialize<Catalogue>(row.Data)!;
        foreach (var item in events)
            catalogue.Edits[Id(item)] = AdminEvent.From(item) with { CoverId = Hero.PhotoId, Images = [new(Hero.PhotoId, "", "A " + item.Title, "", "", "", "")] };
        row.Data = JsonSerializer.Serialize(catalogue);
    });

    private static async Task<JsonElement> Ok(HttpResponseMessage response, HttpStatusCode status = HttpStatusCode.OK)
    {
        Assert.Equal(status, response.StatusCode);
        return await response.Content.ReadFromJsonAsync<JsonElement>();
    }
    private static async Task Refused(string field, string detail, HttpResponseMessage response)
    {
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal((field, detail), (problem.GetProperty("field").GetString(), problem.GetProperty("detail").GetString()));
    }

    private static string[] Titles(JsonElement events) => [.. events.EnumerateArray().Select(x => x.GetProperty("title").GetString()!)];
    private Task<HttpResponseMessage> Match(string rule) => admin.PostAsJsonAsync(Path + "/events/match", new { rule });
    private async Task<(string[] Titles, int Count, int NoPicture)> Matched(string rule)
    {
        var match = await Ok(await Match(rule));
        return (Titles(match.GetProperty("events")), match.GetProperty("count").GetInt32(), match.GetProperty("noPicture").GetInt32());
    }

    private static object Body(int version, string mode, string rule, params Listing[] events) => new
    {
        version,
        name = "Little Ones",
        tagline = "Small outings",
        intro = "",
        slug = "little-ones",
        hero = Hero,
        mode,
        rule,
        eventIds = events.Select(Id),
        sections = new[] { new { kind = "carousel", title = "Everything", source = "self", limit = 30 } }
    };
    private Task<HttpResponseMessage> Save(int version, string mode, string rule, params Listing[] events) =>
        admin.PutAsJsonAsync($"{Path}/{collection}", Body(version, mode, rule, events));
    private Task<HttpResponseMessage> Publish(int version, string mode, string rule, params Listing[] events) =>
        admin.PostAsJsonAsync($"{Path}/{collection}/publish", Body(version, mode, rule, events));

    // L2-328 criteria 5, 7 and 8: published, not ended, with a picture, in every area. The rest with no picture are counted.
    [Fact]
    public async Task ARuleChoosesFromWhatACollectionCanShow()
    {
        var (titles, count, noPicture) = await Matched("activity = \"Swimming\"");
        Assert.Equal(["Night swim", "Family swim"], titles);
        Assert.Equal((2, 1), (count, noPicture));
        Assert.Equal(["Family swim", "Night swim"], (await Matched("activity = \"swimming\" ORDER BY title")).Titles);
        Assert.Equal(["Family swim"], (await Matched("organiser = \"City Pools\" AND price > 4 AND score >= 80 AND verified = true")).Titles);
        Assert.Equal(["Story by the fire"], (await Matched("date = today")).Titles);
        var first = (await Ok(await Match("title = \"Family swim\""))).GetProperty("events")[0];
        Assert.Equal((Id(Swim), "Sun 20 Dec", "Main branch", "Swimming", "/api/admin/photos/" + Hero.PhotoId),
            (first.GetProperty("id").GetString(), first.GetProperty("day").GetString(), first.GetProperty("venue").GetString(),
                first.GetProperty("activity").GetString(), first.GetProperty("photo").GetString()));
    }

    // L2-328 criterion 5: the day, the time and the city are those where the event is.
    [Fact]
    public async Task ADayIsCountedWhereTheEventIs()
    {
        Assert.Equal(["Night swim"], (await Matched("city = \"Halifax\" AND date = 2026-12-20 AND startTime = \"00:30\"")).Titles);
        Assert.Equal("Sun 20 Dec", (await Ok(await Match("city = \"Halifax\""))).GetProperty("events")[0].GetProperty("day").GetString());
    }

    // L2-328 criteria 1 and 5: 200 at most, and 100 to start a hand-picked list from. A blank rule chooses nothing.
    [Fact]
    public async Task ARuleHoldsTheFirst200AndABlankOneNone()
    {
        var (titles, count, _) = await Matched("title ~ \"puppet\"");
        Assert.Equal((100, 200, "Puppet show 000"), (titles.Length, count, titles[0]));
        var (none, zero, left) = await Matched("  ");
        Assert.Empty(none);
        Assert.Equal((0, 0), (zero, left));
    }

    // L2-328 criteria 3 and 4.
    [Fact]
    public async Task ARuleWithAProblemIsRefusedEverywhere()
    {
        const string broken = "activity = \"Swimming\" AND driveMinutes <= 30";
        const string detail = "driveMinutes needs a household, so a collection can’t use it. (column 27)";
        await Refused("rule", detail, await Match(broken));
        await Refused("rule", detail, await Save(1, "rule", broken));
        await Refused("rule", detail, await Publish(1, "rule", broken));
        await Refused("events", "Say which events belong.", await Save(1, "guess", ""));
        await Refused("rule", "Shorten the query to 2,000 characters. (column 2001)", await Save(1, "picked", new string('x', 2001)));
        Assert.Equal(1, (await Ok(await admin.GetAsync($"{Path}/{collection}"))).GetProperty("version").GetInt32());
    }

    // L2-328 criteria 1 and 7, L2-341.
    [Fact]
    public async Task ASavedRuleIsWorkedOutEachTimeItIsOpened()
    {
        var saved = await Ok(await Save(1, "rule", " activity = \"Swimming\" "));
        Assert.Equal(("rule", 2, "activity = \"Swimming\"", 1), (saved.GetProperty("row").GetProperty("mode").GetString(),
            saved.GetProperty("row").GetProperty("events").GetInt32(), saved.GetProperty("rule").GetString(), saved.GetProperty("noPicture").GetInt32()));
        Assert.Equal(["Night swim", "Family swim"], Titles(saved.GetProperty("events")));

        // A picture is all that kept the last one out.
        await Picture(Plain);
        var opened = await Ok(await admin.GetAsync($"{Path}/{collection}"));
        Assert.Equal(["Night swim", "Family swim", "Swim with no picture"], Titles(opened.GetProperty("events")));
        Assert.Equal(3, (await Ok(await admin.GetAsync(Path))).GetProperty("rows")[0].GetProperty("events").GetInt32());
        Assert.Equal(2, opened.GetProperty("version").GetInt32());

        Assert.Equal(2, (await Ok(await Save(2, "rule", "activity = \"Swimming\""))).GetProperty("version").GetInt32());
        var changed = await Ok(await Save(2, "rule", "price = 0"));
        Assert.Equal("changed the rule", changed.GetProperty("history")[0].GetProperty("summary").GetString());
        // The rule last used stays for when the team comes back to it.
        var picked = await Ok(await Save(3, "picked", "price = 0", Tonight));
        Assert.Equal(("picked", "price = 0", 0, "changed the events"), (picked.GetProperty("row").GetProperty("mode").GetString(), picked.GetProperty("rule").GetString(),
            picked.GetProperty("noPicture").GetInt32(), picked.GetProperty("history")[0].GetProperty("summary").GetString()));
        Assert.Equal(["Story by the fire"], Titles(picked.GetProperty("events")));
    }

    // L2-328 criterion 9 and L2-330 criterion 4.
    [Fact]
    public async Task ThePublicPageShowsTheRulesEvents()
    {
        await Refused("sections", "No section shows anything yet. Choose events or add a text.", await Publish(1, "rule", ""));
        await Refused("sections", "No section shows anything yet. Choose events or add a text.", await Publish(1, "rule", "title = \"nothing\""));
        await Ok(await Publish(1, "rule", "activity = \"Swimming\" ORDER BY price DESC"));
        var view = await Ok(await visitor.GetAsync(Page));
        Assert.Equal(2, view.GetProperty("count").GetInt32());
        Assert.Equal(["Family swim", "Night swim"], Titles(view.GetProperty("sections")[0].GetProperty("events")));
    }

    // L2-396 criteria 3 to 5: a rule reads staff's tags, and the public page shows its events and no tag.
    [Fact]
    public async Task ARuleChoosesEventsByTheirTags()
    {
        async Task Tag(Listing item, params string[] tags) =>
            await Ok(await admin.PutAsJsonAsync($"/api/admin/tags/event/{Id(item)}", new { tags }));
        Assert.Empty((await Matched("tag = \"Date Night\"")).Titles);
        await Tag(Swim, "Date Night", "Zebra-only-tag");
        await Tag(East, "date night", "18+");
        Assert.Equal(["Night swim", "Family swim"], (await Matched("tag = \"Date Night\"")).Titles);
        Assert.Equal(["Family swim"], (await Matched("tag = \"date night\" AND NOT tag = \"18+\"")).Titles);
        Assert.Equal(["Story by the fire"], (await Matched("tag = null AND activity = \"Storytime\"")).Titles);
        Assert.Empty((await Matched("tag = \"Nobody\"")).Titles);

        await Ok(await Publish(1, "rule", "tag = \"Date Night\""));
        var page = await visitor.GetAsync(Page);
        var body = await page.Content.ReadAsStringAsync();
        Assert.Equal(["Night swim", "Family swim"], Titles(JsonDocument.Parse(body).RootElement.GetProperty("sections")[0].GetProperty("events")));
        Assert.DoesNotContain("Zebra", body);
        Assert.DoesNotContain("Date Night", body);
        Assert.DoesNotContain("\"tags\"", body);

        // A tag taken off in Admin leaves the editor's answer at once.
        await Tag(East);
        Assert.Equal(["Family swim"], (await Matched("tag = \"Date Night\"")).Titles);
    }

    // L2-342 criterion 3: a change to the catalogue reaches the published page.
    [Fact]
    public async Task ThePublicPageFollowsTheCatalogueWithinFiveMinutes()
    {
        await Ok(await Publish(1, "rule", "activity = \"Swimming\""));
        Assert.Equal(2, (await Ok(await visitor.GetAsync(Page))).GetProperty("count").GetInt32());
        await Picture(Plain);
        site.Clock.Advance(TimeSpan.FromMinutes(5));
        Assert.Equal(3, (await Ok(await visitor.GetAsync(Page))).GetProperty("count").GetInt32());
    }

    // L2-329 criterion 4: a carousel can show another collection, whichever way its events are chosen.
    [Fact]
    public async Task AnotherCollectionCanShowItsEvents()
    {
        await Ok(await Publish(1, "rule", "activity = \"Swimming\""));
        var other = (await Ok(await admin.PostAsJsonAsync(Path, new { name = "Rainy days" }), HttpStatusCode.Created)).GetProperty("id").GetGuid();
        var opened = await Ok(await admin.GetAsync($"{Path}/{other}"));
        Assert.Equal(("Little Ones", 2), (opened.GetProperty("others")[0].GetProperty("name").GetString(), opened.GetProperty("others")[0].GetProperty("events").GetInt32()));
        await Ok(await admin.PostAsJsonAsync($"{Path}/{other}/publish", new
        {
            version = 1,
            name = "Rainy days",
            tagline = "Indoors",
            intro = "",
            slug = "rainy-days",
            hero = Hero,
            eventIds = Array.Empty<string>(),
            sections = new[] { new { kind = "carousel", title = "Pools", source = collection.ToString(), limit = 30 } }
        }));
        var view = await Ok(await visitor.GetAsync("https://oggio.ca/api/collections/rainy-days"));
        Assert.Equal(["Night swim", "Family swim"], Titles(view.GetProperty("sections")[0].GetProperty("events")));
    }

    private Task<HttpResponseMessage> WithCarousels(bool publish, int version, params object[] carousels)
    {
        var body = new
        {
            version,
            name = "Little Ones",
            tagline = "Small outings",
            intro = "",
            slug = "little-ones",
            hero = Hero,
            eventIds = Array.Empty<string>(),
            sections = carousels
        };
        return publish ? admin.PostAsJsonAsync($"{Path}/{collection}/publish", body) : admin.PutAsJsonAsync($"{Path}/{collection}", body);
    }
    private static object Query(string query, int limit = 12) => new { kind = "carousel", title = "In the water", source = "query", query, limit };

    // L2-329 criteria 4 and 5: the page shows the first events the query finds now, in its order.
    [Fact]
    public async Task ACarouselShowsTheEventsOfAQuery()
    {
        var saved = await Ok(await WithCarousels(true, 1, Query("  activity = \"Swimming\" ORDER BY title "), Query("activity = \"Swimming\"", 1), Query("price = 900")));
        Assert.Equal("activity = \"Swimming\" ORDER BY title", saved.GetProperty("sections")[0].GetProperty("query").GetString());
        var sections = (await Ok(await visitor.GetAsync(Page))).GetProperty("sections").EnumerateArray().ToArray();
        Assert.Equal(2, sections.Length);
        Assert.Equal(["Family swim", "Night swim"], Titles(sections[0].GetProperty("events")));
        Assert.Equal(["Night swim"], Titles(sections[1].GetProperty("events")));

        await Picture(Plain);
        site.Clock.Advance(CollectionPages.AnswerFor);
        sections = [.. (await Ok(await visitor.GetAsync(Page))).GetProperty("sections").EnumerateArray()];
        Assert.Equal(["Family swim", "Night swim", "Swim with no picture"], Titles(sections[0].GetProperty("events")));
    }

    // L2-329 criterion 4 and L2-330 criterion 4: a query is checked as a rule is, and a page needs it written.
    [Fact]
    public async Task AQueryIsCheckedWithItsSection()
    {
        const string household = "driveMinutes needs a household, so a collection can’t use it. (column 1)";
        await Refused("sections.1.query", household, await WithCarousels(false, 1, Query(""), Query("driveMinutes < 30")));
        await Refused("sections.0.query", "Shorten the query to 2,000 characters. (column 2001)", await WithCarousels(false, 1, Query(new string('a', 2001))));
        await Refused("sections.0.query", "Enter a query.", await WithCarousels(true, 1, Query(" ")));
        await Refused("sections", "No section shows anything yet. Choose events or add a text.", await WithCarousels(true, 1, Query("price = 900")));
        // A draft may wait for its query. One that shows something else keeps none.
        var saved = await Ok(await WithCarousels(false, 1, Query(""), new { kind = "carousel", title = "All", source = "self", query = "nonsense", limit = 5 }));
        Assert.Equal(["", ""], saved.GetProperty("sections").EnumerateArray().Select(x => x.GetProperty("query").GetString()));
    }

    // L2-333 criteria 6 and 7: the saved draft, before it is complete, with pictures the admin host has.
    [Fact]
    public async Task ADraftCanBeSeenAsFamiliesWouldSeeIt()
    {
        var address = $"{Path}/{collection}/page";
        var made = await Ok(await admin.GetAsync(address));
        Assert.Equal(("Little Ones", 0), (made.GetProperty("name").GetString(), made.GetProperty("sections").GetArrayLength()));
        Assert.False(made.TryGetProperty("hero", out _));

        await Ok(await WithCarousels(false, 1, Query("activity = \"Swimming\""), new { kind = "text", heading = "", text = "Pack a towel." }));
        var response = await admin.GetAsync(address);
        Assert.Equal("no-store", response.Headers.CacheControl!.ToString());
        Assert.Contains("noindex", response.Headers.GetValues("X-Robots-Tag").Single());
        var page = await Ok(response);
        Assert.Equal("/api/admin/photos/" + Hero.PhotoId, page.GetProperty("hero").GetProperty("images")[0].GetProperty("src").GetString());
        Assert.Equal("2026-12-18", page.GetProperty("updatedOn").GetString());
        var events = page.GetProperty("sections")[0].GetProperty("events");
        Assert.Equal(["Night swim", "Family swim"], Titles(events));
        Assert.Equal("/api/admin/photos/" + Hero.PhotoId, events[0].GetProperty("photo").GetProperty("src").GetString());

        // Nobody else can open it, and the public page stays as it was.
        Assert.Equal(HttpStatusCode.Unauthorized, (await visitor.GetAsync(address)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await admin.GetAsync("https://oggio.ca" + address)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await visitor.GetAsync(Page)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await admin.GetAsync($"{Path}/{Guid.NewGuid()}/page")).StatusCode);
    }
}
