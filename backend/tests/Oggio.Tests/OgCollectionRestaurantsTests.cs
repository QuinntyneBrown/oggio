// Acceptance Test
// Traces to: L2-383
// Description: og adds restaurants to a collection's draft and removes them, with the editor's history, refuses an unknown restaurant, and shows them.
using System.Text.Json;
using Oggio.Application.Collections;
using Oggio.Domain;
using Oggio.Infrastructure;
namespace Oggio.Tests;

public sealed class OgCollectionRestaurantsTests : IDisposable
{
    private readonly TransferSite site = new();
    public void Dispose() => site.Dispose();

    private static readonly Guid WinterId = Guid.Parse("6f0d3c1e-2a4b-4c5d-8e9f-0a1b2c3d4e5f");
    private static readonly RestaurantRow Pasta = Row("Pasta Corner");
    private static readonly RestaurantRow Thai = Row("Bangkok Table");

    private static RestaurantRow Row(string name) => new()
    {
        Id = Guid.NewGuid(), Slug = RestaurantRules.Slugify(name), Name = name, Cuisine = "Italian", Area = "Centretown", Status = RestaurantRules.Published,
        PriceRange = 2, Summary = "Somewhere to eat.", Address = "1 Main St", UpdatedBy = "ada@example.org", Hours = "[]"
    };

    private async Task Seed()
    {
        var winter = new StoredCollection(WinterId,
            new("Winter weekends", "Warm ideas", "Indoor play and markets for families in January.", "winter-weekends", null, new("picked", []),
                [new("text") { Heading = "About", Text = "Ideas for the season." }])) { Version = 4, History = [new("created it", "Ada", TransferSite.Now.AddDays(-3))] };
        var book = new CollectionBook { Collections = [winter] };
        book.Slugs["winter-weekends"] = WinterId;
        await site.Seed(Pasta, Thai, new RestaurantSlugRow { Slug = Pasta.Slug, RestaurantId = Pasta.Id },
            new RestaurantSlugRow { Slug = Thai.Slug, RestaurantId = Thai.Id },
            new AdminDocument { Id = "collections", Data = JsonSerializer.Serialize(book), Version = Guid.NewGuid() });
    }

    private StoredCollection Stored()
    {
        using var db = site.Db();
        return JsonSerializer.Deserialize<CollectionBook>(db.AdminDocuments.Single(d => d.Id == "collections").Data)!.Collections.Single();
    }

    private static string[] Run(string verb, params string[] more) =>
        ["collections", "restaurants", verb, "--local", "--collection", "winter-weekends", .. more];

    [Fact]
    public async Task Adding_saves_the_draft_in_order_with_the_history_and_a_second_add_changes_nothing()
    {
        await Seed();
        var added = site.Og(Run("add", "--restaurant", "bangkok-table,pasta-corner"));
        Assert.True(added.Exit == 0, added.Error);
        var stored = Stored();
        Assert.Equal([Thai.Id.ToString("N"), Pasta.Id.ToString("N")], stored.Draft.RestaurantIds);
        Assert.Equal(5, stored.Version);
        Assert.Equal("changed the restaurants", stored.History[^1].Summary);

        var again = site.Og(Run("add", "--restaurant", "pasta-corner"));
        Assert.Equal(0, again.Exit);
        Assert.Equal(5, Stored().Version);
    }

    [Fact]
    public async Task Removing_takes_one_out_and_a_preview_changes_nothing()
    {
        await Seed();
        Assert.Equal(0, site.Og(Run("add", "--restaurant", "pasta-corner,bangkok-table")).Exit);
        Assert.Equal(0, site.Og(Run("remove", "--restaurant", "pasta-corner", "--dry-run")).Exit);
        Assert.Equal(2, Stored().Draft.RestaurantIds.Length);
        Assert.Equal(0, site.Og(Run("remove", "--restaurant", "pasta-corner")).Exit);
        Assert.Equal([Thai.Id.ToString("N")], Stored().Draft.RestaurantIds);
    }

    [Fact]
    public async Task An_unknown_restaurant_is_refused_and_nothing_is_saved()
    {
        await Seed();
        var result = site.Og(Run("add", "--restaurant", "pasta-corner,nowhere"));
        Assert.Equal(2, result.Exit);
        Assert.Contains("nowhere", result.Error);
        Assert.Empty(Stored().Draft.RestaurantIds);
        Assert.Equal(4, Stored().Version);
    }

    [Fact]
    public async Task Show_lists_the_restaurants_and_help_names_the_commands()
    {
        await Seed();
        Assert.Equal(0, site.Og(Run("add", "--restaurant", "pasta-corner")).Exit);
        var shown = site.Og("collections", "show", "--local", "--collection", "winter-weekends", "--json");
        Assert.True(shown.Exit == 0, shown.Error);
        Assert.Contains(Pasta.Id.ToString("N"), shown.Out);
        var help = site.Og("--help");
        Assert.Contains("og collections restaurants add", help.Out);
        Assert.Equal(0, site.Og("collections", "restaurants", "--help").Exit);
    }
}
