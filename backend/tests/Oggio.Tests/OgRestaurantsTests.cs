// Acceptance Test
// Traces to: L2-378
// Description: og lists and shows the restaurants of one database without changing them, filters the list, follows an old link, and checks every flag before it opens a database.
using System.Text.Json;
using Oggio.Domain;
using Oggio.Infrastructure;
namespace Oggio.Tests;

public sealed class OgRestaurantsTests : IDisposable
{
    private readonly TransferSite site = new();
    public void Dispose() => site.Dispose();

    private static RestaurantRow Row(string name, string cuisine, string area, string status, int? price = 2) => new()
    {
        Id = Guid.NewGuid(), Slug = RestaurantRules.Slugify(name), Name = name, Cuisine = cuisine, Area = area, Status = status, PriceRange = price,
        Summary = "Somewhere to eat.", Address = "1 Main St", UpdatedBy = "ada@example.org",
        Hours = "[{\"weekday\":5,\"opens\":\"11:30\",\"closes\":\"21:00\"}]"
    };

    private async Task Seed()
    {
        var pasta = Row("Pasta Corner", "Italian", "Centretown", RestaurantRules.Published);
        var thai = Row("Bangkok Table", "Thai", "Centretown", RestaurantRules.Draft, 1);
        var kanata = Row("Kanata Kitchen", "Italian", "Kanata", RestaurantRules.Closed, null);
        await site.Seed(pasta, thai, kanata,
            new RestaurantSlugRow { Slug = pasta.Slug, RestaurantId = pasta.Id }, new RestaurantSlugRow { Slug = "pasta-place", RestaurantId = pasta.Id },
            new RestaurantSlugRow { Slug = thai.Slug, RestaurantId = thai.Id }, new RestaurantSlugRow { Slug = kanata.Slug, RestaurantId = kanata.Id },
            new RestaurantPhotoRow { Id = Guid.NewGuid(), RestaurantId = pasta.Id, IsCover = true, Alt = "Pasta", Origin = "upload" },
            new RestaurantPhotoRow { Id = Guid.NewGuid(), RestaurantId = pasta.Id, Position = 1, Alt = "Patio", Origin = "upload" });
    }

    private (int Exit, JsonElement Summary, string Error) Json(params string[] args)
    {
        var result = site.Og([.. args, "--json"]);
        return (result.Exit, JsonDocument.Parse(result.Out).RootElement, result.Error);
    }

    private static string[] Slugs(JsonElement summary) =>
        [.. summary.GetProperty("counts").GetProperty("restaurants").EnumerateArray().Select(x => x.GetProperty("restaurant").GetString()!)];

    [Fact]
    public void HelpListsTheRestaurantCommands()
    {
        var result = site.Og("--help");
        Assert.Equal(0, result.Exit);
        Assert.Contains("og restaurants list", result.Out);
        Assert.Contains("og restaurants show", result.Out);
    }

    [Fact]
    public async Task ListShowsEveryRestaurantByNameWithItsStatusAndPhotos()
    {
        await Seed();
        var plain = site.Og("restaurants", "list", "--local");
        Assert.Equal(0, plain.Exit);
        var lines = plain.Out.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        Assert.Equal(4, lines.Length);
        Assert.Equal("3 restaurants.", lines[3]);
        Assert.StartsWith("bangkok-table  Bangkok Table  draft  Thai  Centretown  $  no photo", lines[0]);
        Assert.Contains("pasta-corner  Pasta Corner  published  Italian  Centretown  $$  2 photos", lines[2]);

        var (exit, summary, _) = Json("restaurants", "list", "--local");
        Assert.Equal(0, exit);
        Assert.Equal(["bangkok-table", "kanata-kitchen", "pasta-corner"], Slugs(summary));
        var pasta = summary.GetProperty("counts").GetProperty("restaurants")[2];
        Assert.True(pasta.GetProperty("hasCover").GetBoolean());
        Assert.Equal(2, pasta.GetProperty("photos").GetInt32());
    }

    [Fact]
    public async Task FiltersNarrowTheList()
    {
        await Seed();
        Assert.Equal(["kanata-kitchen", "pasta-corner"], Slugs(Json("restaurants", "list", "--local", "--cuisine", "italian").Summary));
        Assert.Equal(["bangkok-table", "pasta-corner"], Slugs(Json("restaurants", "list", "--local", "--area", "centretown").Summary));
        Assert.Equal(["pasta-corner"], Slugs(Json("restaurants", "list", "--local", "--area", "Centretown", "--status", "published").Summary));
        Assert.Equal("No restaurants.", site.Og("restaurants", "list", "--local", "--area", "Nowhere").Out.Trim());
    }

    [Fact]
    public async Task ShowGivesTheDetailsHoursAndPhotosOfOneRestaurant()
    {
        await Seed();
        var (exit, summary, _) = Json("restaurants", "show", "--local", "--restaurant", "pasta-corner");
        Assert.Equal(0, exit);
        var detail = summary.GetProperty("counts").GetProperty("restaurant");
        Assert.Equal("Pasta Corner", detail.GetProperty("name").GetString());
        Assert.Equal("11:30", detail.GetProperty("hours")[0].GetProperty("opens").GetString());
        Assert.Equal("ada@example.org", detail.GetProperty("updatedBy").GetString());

        var text = site.Og("restaurants", "show", "--local", "--restaurant", "pasta-corner").Out;
        Assert.Contains("Pasta Corner (oggio.ca/restaurants/pasta-corner)", text);
        Assert.Contains("Friday  11:30 to 21:00", text);
        Assert.Contains("Photos: 2, with a cover", text);
    }

    [Fact]
    public async Task AnOldLinkShowsTheRestaurantThatHadIt()
    {
        await Seed();
        var (exit, summary, _) = Json("restaurants", "show", "--local", "--restaurant", "pasta-place");
        Assert.Equal(0, exit);
        Assert.Equal("pasta-corner", summary.GetProperty("counts").GetProperty("restaurant").GetProperty("restaurant").GetString());
    }

    [Fact]
    public async Task ALinkNoRestaurantHasIsRefused()
    {
        await Seed();
        var result = site.Og("restaurants", "show", "--local", "--restaurant", "nowhere");
        Assert.Equal(2, result.Exit);
        Assert.Contains("No restaurant has that link", result.Error);
    }

    [Fact]
    public async Task NothingIsChanged()
    {
        await Seed();
        site.Og("restaurants", "list", "--local");
        site.Og("restaurants", "show", "--local", "--restaurant", "pasta-corner");
        using var db = site.Db();
        Assert.Equal(3, db.Restaurants.Count());
        Assert.Equal(2, db.RestaurantPhotos.Count());
    }

    [Theory]
    [InlineData("list")]
    [InlineData("list", "--local", "--production")]
    [InlineData("list", "--local", "--status", "gone")]
    [InlineData("list", "--local", "--area", " ")]
    [InlineData("show", "--local")]
    [InlineData("show", "--local", "--restaurant", " ")]
    public void EveryFlagErrorExitsTwoBeforeADatabaseIsOpened(params string[] args)
    {
        var result = site.Og(["restaurants", .. args]);
        Assert.Equal(2, result.Exit);
        Assert.DoesNotContain("Target:", result.Error);
    }

    [Fact]
    public void AMissingLocalDatabaseIsNamedAndNothingIsCreated()
    {
        File.Delete(site.Database);
        var result = site.Og("restaurants", "list", "--local");
        Assert.NotEqual(0, result.Exit);
        Assert.Contains("There is no local database", result.Error);
        Assert.False(File.Exists(site.Database));
    }
}
