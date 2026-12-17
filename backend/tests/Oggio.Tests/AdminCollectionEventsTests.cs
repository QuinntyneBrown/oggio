// Acceptance Test
// Traces to: L2-328, L2-341
// Description: An admin searches for events, keeps them in an order, and those that end or lose their picture drop out by themselves.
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

public sealed class AdminCollectionEventsTests : IAsyncLifetime
{
    private const string Path = "/api/admin/collections";
    // Pages read the stored inventory, which the plain fake leaves empty.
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
    private static readonly Listing Garden = Event("Histoires: Été STORY time", 2);
    private static readonly Listing Walk = Event("Winter walk", 3);
    private static readonly Listing Plain = Event("Story with no picture", 4);
    private static readonly Listing Unchecked = Event("Story not published", 5) with { VerifiedAt = null };
    private static readonly Listing[] Many = [.. Enumerable.Range(0, 120).Select(n => Event($"Puppet show {n:000}", 10 + n * 0.01))];
    private static string Id(Listing item) => Verification.EventId(item);

    private readonly AdminApiTests.Site site = new(extend: builder => builder.UseSetting("Collections:Enabled", "true")
        .ConfigureServices(services => services.AddSingleton<IListings>(new Stored([Tonight, Garden, Walk, Plain, Unchecked, .. Many]))));
    private HttpClient admin = null!;
    private Guid collection;

    public async Task InitializeAsync()
    {
        admin = site.Browser();
        await site.SignIn(admin, "owner@example.org");
        await Pictures(catalogue =>
        {
            foreach (var item in new[] { Tonight, Garden, Walk, Unchecked }.Concat(Many))
                catalogue.Edits[Id(item)] = AdminEvent.From(item) with { CoverId = Photo, Images = [new(Photo, "", "A " + item.Title, "", "", "", "")] };
        });
        var made = await (await admin.PostAsJsonAsync(Path, new { name = "Little Ones" })).Content.ReadFromJsonAsync<JsonElement>();
        collection = made.GetProperty("id").GetGuid();
    }

    public async Task DisposeAsync()
    {
        admin.Dispose();
        await site.DisposeAsync();
    }

    private static readonly string Photo = Guid.NewGuid().ToString("N");

    private async Task Pictures(Action<Catalogue> change)
    {
        await using var scope = site.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<FamilyDb>();
        var row = await db.AdminDocuments.SingleAsync(doc => doc.Id == "catalogue");
        var catalogue = JsonSerializer.Deserialize<Catalogue>(row.Data)!;
        change(catalogue);
        row.Data = JsonSerializer.Serialize(catalogue);
        await db.SaveChangesAsync();
    }

    private async Task<string[]> Picked()
    {
        await using var scope = site.Services.CreateAsyncScope();
        var row = await scope.ServiceProvider.GetRequiredService<FamilyDb>().AdminDocuments.SingleAsync(doc => doc.Id == "collections");
        return JsonSerializer.Deserialize<CollectionBook>(row.Data)!.Collections.Single().Draft.Events.EventIds;
    }

    private async Task<string[]> Found(string q, params Listing[] except)
    {
        var response = await admin.PostAsJsonAsync(Path + "/events/search", new { q, except = except.Select(Id) });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return Titles(await response.Content.ReadFromJsonAsync<JsonElement>());
    }

    private static string[] Titles(JsonElement events) => [.. events.EnumerateArray().Select(x => x.GetProperty("title").GetString()!)];

    private Task<HttpResponseMessage> Save(int version, params string[] eventIds) => admin.PutAsJsonAsync($"{Path}/{collection}",
        new { version, name = "Little Ones", tagline = "", intro = "", slug = "little-ones", hero = (object?)null, eventIds, sections = AdminCollectionSectionsTests.Made });

    private async Task<JsonElement> Saved(int version, params Listing[] events)
    {
        var response = await Save(version, [.. events.Select(Id)]);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return await response.Content.ReadFromJsonAsync<JsonElement>();
    }

    private async Task Refused(HttpResponseMessage response, string detail)
    {
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(("events", detail), (problem.GetProperty("field").GetString(), problem.GetProperty("detail").GetString()));
        Assert.Empty(await Picked());
    }

    // L2-328 criterion 6: published, upcoming, with a described picture and not in the list.
    [Fact]
    public async Task TheSearchOffersEventsThatCanJoin()
    {
        Assert.Equal(["Story by the fire", "Histoires: Été STORY time"], await Found(" story "));
        Assert.Equal(["Histoires: Été STORY time"], await Found("ete"));
        Assert.Equal(["Histoires: Été STORY time"], await Found("story", Tonight));
        Assert.Equal(["Puppet show 001", "Puppet show 002", "Puppet show 003", "Puppet show 004", "Puppet show 005", "Puppet show 006"],
            await Found("puppet", Many[0]));
        Assert.Empty(await Found("  "));
        Assert.Empty(await Found("nothing like this"));
    }

    // L2-328 criterion 7.
    [Fact]
    public async Task TheListKeepsItsOrderAndSaysWhatEachEventIs()
    {
        var saved = await Saved(1, Walk, Tonight);
        Assert.Equal(["Winter walk", "Story by the fire"], Titles(saved.GetProperty("events")));
        var first = saved.GetProperty("events")[0];
        Assert.Equal((Id(Walk), "Mon 21 Dec", "Main branch", "Storytime", "/api/admin/photos/" + Photo),
            (first.GetProperty("id").GetString(), first.GetProperty("day").GetString(), first.GetProperty("venue").GetString(),
             first.GetProperty("activity").GetString(), first.GetProperty("photo").GetString()));
        Assert.Equal(2, saved.GetProperty("row").GetProperty("events").GetInt32());
        Assert.Equal("changed the events", saved.GetProperty("history")[0].GetProperty("summary").GetString());

        saved = await Saved(2, Tonight, Walk);
        Assert.Equal(["Story by the fire", "Winter walk"], Titles(saved.GetProperty("events")));
        // The same list again changes nothing.
        Assert.Equal(3, (await Saved(3, Tonight, Walk)).GetProperty("version").GetInt32());
        Assert.Empty((await Saved(3)).GetProperty("events").EnumerateArray());
    }

    // L2-328 criterion 9.
    [Fact]
    public async Task AnEventThatEndsOrLosesItsPictureDropsOutByItself()
    {
        await Saved(1, Walk, Tonight, Garden);
        site.Clock.Advance(TimeSpan.FromHours(6));
        var opened = await admin.GetFromJsonAsync<JsonElement>($"{Path}/{collection}");
        Assert.Equal(["Winter walk", "Histoires: Été STORY time"], Titles(opened.GetProperty("events")));

        // A page opened earlier still names the ended event. That is not a change.
        Assert.Equal(2, (await Saved(2, Walk, Tonight, Garden)).GetProperty("version").GetInt32());

        await Pictures(catalogue => catalogue.Edits.Remove(Id(Walk)));
        opened = await admin.GetFromJsonAsync<JsonElement>($"{Path}/{collection}");
        Assert.Equal(["Histoires: Été STORY time"], Titles(opened.GetProperty("events")));
        Assert.Equal(1, opened.GetProperty("row").GetProperty("events").GetInt32());
        // Saving something else leaves the list alone, so a picture put back brings its event back.
        Assert.Equal(2, (await Saved(2, Garden)).GetProperty("version").GetInt32());
        Assert.Equal(3, (await Picked()).Length);
    }

    [Fact]
    public async Task AListHoldsAHundredEventsThatCanBeShown()
    {
        await Refused(await Save(1, [.. Many.Take(101).Select(Id)]), "A collection can hold 100 hand-picked events.");
        foreach (var id in new[] { Id(Plain), Id(Unchecked), "unknown" })
            await Refused(await Save(1, id), "One of these events can’t be shown any more. Remove it or choose another.");
        // One named twice counts once.
        var saved = await Save(1, [.. Many.Take(100).Select(Id), Id(Many[0])]);
        Assert.Equal(HttpStatusCode.OK, saved.StatusCode);
        Assert.Equal(100, (await saved.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("events").GetArrayLength());
    }

    [Fact]
    public async Task ASaveMustSayWhatTheEventsAre()
    {
        await Saved(1, Walk);
        var body = new { version = 2, name = "Little Ones", tagline = "", intro = "", slug = "little-ones", hero = (object?)null, sections = AdminCollectionSectionsTests.Made };
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.PutAsJsonAsync($"{Path}/{collection}", body)).StatusCode);
        Assert.Single(await Picked());
    }

    [Fact]
    public async Task OnlyASignedInAdminSearches()
    {
        using var visitor = site.Browser();
        Assert.Equal(HttpStatusCode.Unauthorized, (await visitor.PostAsJsonAsync(Path + "/events/search", new { q = "story", except = Array.Empty<string>() })).StatusCode);
    }
}
