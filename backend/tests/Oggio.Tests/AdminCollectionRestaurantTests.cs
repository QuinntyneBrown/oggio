// Acceptance Test
// Traces to: L2-383
// Description: An admin puts restaurants in a collection, in order. They stay until removed, are checked to exist, and the editor sees which ones families can no longer see.
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Oggio.Application;
using Oggio.Domain;

namespace Oggio.Tests;

public sealed class AdminCollectionRestaurantTests : IAsyncLifetime
{
    private const string Path = "/api/admin/collections";
    private sealed class Stored(Listing[] data) : FakeListings(data), IListings
    {
        private readonly EventInventory inventory = new(data, []) { Upcoming = new([.. data.Select(item => new KnownEvent(item, item.Start))]) };
        Task<EventInventory> IListings.ReadInventory(CancellationToken token) => Task.FromResult(inventory);
    }

    private readonly AdminApiTests.Site site = new(extend: builder => builder.UseSetting("Collections:Enabled", "true")
        .ConfigureServices(services =>
        {
            var plain = (FakeListings)services.Last(service => service.ServiceType == typeof(IListings)).ImplementationInstance!;
            services.AddSingleton<IListings>(new Stored(plain.Read(default).Result));
        }));
    private HttpClient admin = null!;

    public async Task InitializeAsync()
    {
        admin = site.Browser();
        await site.SignIn(admin, "owner@example.org");
    }

    public async Task DisposeAsync()
    {
        admin.Dispose();
        await site.DisposeAsync();
    }

    private async Task<string> Restaurant(string name)
    {
        var response = await admin.PostAsJsonAsync("/api/admin/restaurants", new { name, cuisine = "Italian" });
        Assert.True(response.IsSuccessStatusCode, await response.Content.ReadAsStringAsync());
        return (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid().ToString("N");
    }

    private async Task<(Guid Id, int Version)> Collection()
    {
        var response = await admin.PostAsJsonAsync(Path, new { name = "Summer by the Water" });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var made = await response.Content.ReadFromJsonAsync<JsonElement>();
        var id = made.GetProperty("id").GetGuid();
        return (id, (await Read(id)).GetProperty("version").GetInt32());
    }

    private Task<JsonElement> Read(Guid id) => admin.GetFromJsonAsync<JsonElement>($"{Path}/{id}");

    private Task<HttpResponseMessage> Save(Guid id, int version, string[]? restaurantIds, string name = "Summer by the Water") =>
        admin.PutAsJsonAsync($"{Path}/{id}", new
        {
            version, name, tagline = "", intro = "", slug = "summer", hero = (object?)null, eventIds = Array.Empty<string>(),
            sections = AdminCollectionSectionsTests.Made, restaurantIds
        });

    private static async Task<JsonElement> Saved(HttpResponseMessage response)
    {
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return await response.Content.ReadFromJsonAsync<JsonElement>();
    }

    private static string[] Names(JsonElement detail) =>
        [.. detail.GetProperty("restaurants").EnumerateArray().Select(x => x.GetProperty("name").GetString()!)];

    [Fact]
    public async Task RestaurantsAreKeptInTheOrderTheEditorChoseAndTheHistorySaysSo()
    {
        var (a, b) = (await Restaurant("Pasta Corner"), await Restaurant("Bangkok Table"));
        var (id, version) = await Collection();
        var saved = await Saved(await Save(id, version, [b, a]));
        Assert.Equal(["Bangkok Table", "Pasta Corner"], Names(saved));
        Assert.Equal("draft", saved.GetProperty("restaurants")[0].GetProperty("status").GetString());
        var last = saved.GetProperty("history")[0];
        Assert.EndsWith("restaurants", last.GetProperty("summary").GetString());

        // The order can change, and leaving the list out of a save keeps it.
        var reordered = await Saved(await Save(id, saved.GetProperty("version").GetInt32(), [a, b]));
        Assert.Equal(["Pasta Corner", "Bangkok Table"], Names(reordered));
        var kept = await Saved(await Save(id, reordered.GetProperty("version").GetInt32(), null, "Summer"));
        Assert.Equal(["Pasta Corner", "Bangkok Table"], Names(kept));
        var emptied = await Saved(await Save(id, kept.GetProperty("version").GetInt32(), []));
        Assert.Empty(Names(emptied));
    }

    [Fact]
    public async Task AnUnchangedListRecordsNothing()
    {
        var a = await Restaurant("Pasta Corner");
        var (id, version) = await Collection();
        var saved = await Saved(await Save(id, version, [a, a]));
        Assert.Equal(["Pasta Corner"], Names(saved));
        var again = await Saved(await Save(id, saved.GetProperty("version").GetInt32(), [a]));
        Assert.Equal(saved.GetProperty("version").GetInt32(), again.GetProperty("version").GetInt32());
    }

    [Fact]
    public async Task ARestaurantThatDoesNotExistOrIsNotAnIdIsRefused()
    {
        var (id, version) = await Collection();
        foreach (var bad in new[] { Guid.NewGuid().ToString("N"), "nonsense" })
        {
            var response = await Save(id, version, [bad]);
            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        }
        Assert.Empty(Names(await Read(id)));
    }

    [Fact]
    public async Task ACollectionHoldsAtMostFiftyRestaurants()
    {
        var a = await Restaurant("Pasta Corner");
        var (id, version) = await Collection();
        var response = await Save(id, version, [.. Enumerable.Range(0, 51).Select(_ => Guid.NewGuid().ToString("N")), a]);
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task AClosedOrRemovedRestaurantStaysListedWithItsStatusAndOtherSavesStillWork()
    {
        var (a, b) = (await Restaurant("Pasta Corner"), await Restaurant("Bangkok Table"));
        var (id, version) = await Collection();
        var saved = await Saved(await Save(id, version, [a, b]));
        var removed = await admin.DeleteAsync($"/api/admin/restaurants/{Guid.ParseExact(b, "N")}");
        Assert.True(removed.IsSuccessStatusCode, await removed.Content.ReadAsStringAsync());

        var detail = await Read(id);
        Assert.Equal(["draft", "removed"], detail.GetProperty("restaurants").EnumerateArray().Select(x => x.GetProperty("status").GetString()));
        // Renaming the collection works while the list still names the removed restaurant.
        var renamed = await Saved(await Save(id, detail.GetProperty("version").GetInt32(), [a, b], "Summer"));
        Assert.Equal(2, renamed.GetProperty("restaurants").GetArrayLength());
        var cleaned = await Saved(await Save(id, renamed.GetProperty("version").GetInt32(), [a], "Summer"));
        Assert.Equal(["Pasta Corner"], Names(cleaned));
    }
}
