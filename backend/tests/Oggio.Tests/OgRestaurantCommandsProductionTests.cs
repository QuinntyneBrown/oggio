// Acceptance Test
// Traces to: L2-378, L2-379, L2-380, L2-381, L2-382
// Description: In production og reads restaurants with the restaurant reader role and changes one only with the restaurant
// writer role, through the two restaurant procedures. A change without the role leaves everything as it was.
using Microsoft.EntityFrameworkCore;
using Oggio.Domain;
using Oggio.Infrastructure;
namespace Oggio.Tests;

public sealed class OgRestaurantCommandsProductionTests : IDisposable
{
    private readonly TransferSite site = new();
    public void Dispose() => site.Dispose();

    // GitHub Actions supplies a disposable SQL Server.
    private static async Task<TestSqlServer?> Production()
    {
        if (Environment.GetEnvironmentVariable("OGGIO_TEST_SQL") is not { Length: > 0 }) return null;
        var server = await TestSqlServer.Create();
        await server.Execute(File.ReadAllText(TestSqlServer.Repository("infra/transfer-roles.sql")));
        await server.Execute("CREATE USER feeds WITHOUT LOGIN; ALTER ROLE oggio_transfer_reader ADD MEMBER feeds;" +
            "CREATE USER looker WITHOUT LOGIN; ALTER ROLE oggio_restaurant_reader ADD MEMBER looker;" +
            "CREATE USER keeper WITHOUT LOGIN; ALTER ROLE oggio_restaurant_writer ADD MEMBER keeper;");
        await using var db = server.Db();
        var pasta = Row("Pasta Corner", complete: true);
        var thin = Row("Thin Place", complete: false);
        db.AddRange(pasta, thin, new RestaurantSlugRow { Slug = pasta.Slug, RestaurantId = pasta.Id },
            new RestaurantSlugRow { Slug = thin.Slug, RestaurantId = thin.Id },
            new RestaurantPhotoRow { Id = Guid.NewGuid(), RestaurantId = pasta.Id, IsCover = true, Alt = "Pasta", Origin = "upload" });
        await db.SaveChangesAsync();
        return server;
    }

    private static RestaurantRow Row(string name, bool complete) => new()
    {
        Id = Guid.NewGuid(), Slug = RestaurantRules.Slugify(name), Name = name, Status = RestaurantRules.Draft, UpdatedBy = "ada@example.org",
        Cuisine = complete ? "Italian" : "", Summary = complete ? "Pasta." : "", Address = complete ? "1 Main St" : "", Area = complete ? "Centretown" : "",
        Hours = complete ? "[{\"weekday\":5,\"opens\":\"11:30\",\"closes\":\"21:00\"}]" : "[]"
    };

    private static async Task<string> StatusOf(TestSqlServer server, string slug)
    {
        await using var db = server.Db();
        return (await db.Restaurants.SingleAsync(x => x.Slug == slug)).Status;
    }

    [Fact]
    public async Task L2_378_5_TheRestaurantReaderListsAndShowsAndOthersAreRefused()
    {
        await using var server = await Production();
        if (server == null) return;
        site.Server = server.ConnectionString;
        site.User = "looker";
        var listed = site.Og("restaurants", "list", "--production");
        Assert.True(listed.Exit == 0, listed.Error);
        Assert.Contains("pasta-corner  Pasta Corner  draft  Italian  Centretown", listed.Out);
        Assert.Equal(0, site.Og("restaurants", "show", "--production", "--restaurant", "pasta-corner").Exit);
        // The feeds alone do not reach the restaurant tables.
        site.User = "feeds";
        Assert.NotEqual(0, site.Og("restaurants", "list", "--production").Exit);
    }

    [Fact]
    public async Task L2_379_5_OnlyTheRestaurantWriterChangesARestaurant()
    {
        await using var server = await Production();
        if (server == null) return;
        site.Server = server.ConnectionString;
        site.User = "looker";
        Assert.Equal(3, site.Og("restaurants", "publish", "--production", "--restaurant", "pasta-corner", "--confirm").Exit);
        Assert.Equal(3, site.Og("restaurants", "remove", "--production", "--restaurant", "pasta-corner", "--confirm").Exit);
        Assert.Equal("draft", await StatusOf(server, "pasta-corner"));

        site.User = "keeper";
        Assert.Equal(3, site.Og("restaurants", "publish", "--production", "--restaurant", "pasta-corner").Exit);
        Assert.Equal("draft", await StatusOf(server, "pasta-corner"));
        var published = site.Og("restaurants", "publish", "--production", "--restaurant", "pasta-corner", "--confirm");
        Assert.True(published.Exit == 0, published.Error);
        Assert.Equal("published", await StatusOf(server, "pasta-corner"));
        Assert.Equal(2, site.Og("restaurants", "publish", "--production", "--restaurant", "thin-place", "--confirm").Exit);
        Assert.Equal("draft", await StatusOf(server, "thin-place"));
    }

    [Fact]
    public async Task L2_380_4_OnlyTheRestaurantWriterCreatesARestaurantAndALinkCannotBeTakenTwice()
    {
        await using var server = await Production();
        if (server == null) return;
        site.Server = server.ConnectionString;
        var path = site.Write("maple.json", System.Text.Json.Nodes.JsonNode.Parse(
            "{\"name\":\"Maple Bistro\",\"cuisine\":\"Canadian\",\"summary\":\"Pancakes.\",\"address\":\"5 Bank St\",\"area\":\"Centretown\",\"hours\":[{\"weekday\":6,\"opens\":\"09:00\",\"closes\":\"15:00\"}]}")!);
        site.User = "looker";
        Assert.Equal(3, site.Og("restaurants", "create", "--production", "--input", path, "--confirm").Exit);
        await using (var db = server.Db()) Assert.Equal(2, await db.Restaurants.CountAsync());
        site.User = "keeper";
        var created = site.Og("restaurants", "create", "--production", "--input", path, "--publish", "--confirm");
        Assert.True(created.Exit == 0, created.Error);
        Assert.Equal("published", await StatusOf(server, "maple-bistro"));
        await using var after = server.Db();
        Assert.Equal("maple-bistro", (await after.RestaurantSlugs.SingleAsync(x => x.Slug == "maple-bistro")).Slug);
        Assert.Equal(0, site.Og("restaurants", "create", "--production", "--input", path, "--confirm").Exit);
    }

    [Fact]
    public async Task L2_381_5_OnlyTheRestaurantWriterSavesAnEditAndAStaleCopyIsRefused()
    {
        await using var server = await Production();
        if (server == null) return;
        site.Server = server.ConnectionString;
        site.User = "looker";
        var path = site.File("production.json");
        Assert.Equal(0, site.Og("restaurants", "export", "--production", "--output", path).Exit);
        var document = System.Text.Json.Nodes.JsonNode.Parse(File.ReadAllText(path))!.AsObject();
        document["restaurants"]!.AsArray().Select(x => x!.AsObject()).Single(x => (string)x["slug"]! == "pasta-corner")["cuisine"] = "Pizza";
        File.WriteAllText(path, document.ToJsonString());
        Assert.Equal(3, site.Og("restaurants", "update", "--production", "--input", path, "--confirm").Exit);
        site.User = "keeper";
        Assert.Equal(3, site.Og("restaurants", "update", "--production", "--input", path).Exit);
        await using (var db = server.Db()) Assert.Equal("Italian", (await db.Restaurants.SingleAsync(x => x.Slug == "pasta-corner")).Cuisine);
        var saved = site.Og("restaurants", "update", "--production", "--input", path, "--confirm");
        Assert.True(saved.Exit == 0, saved.Error);
        await using (var db = server.Db()) Assert.Equal("Pizza", (await db.Restaurants.SingleAsync(x => x.Slug == "pasta-corner")).Cuisine);
        // The same file is now a stale copy.
        Assert.Equal(2, site.Og("restaurants", "update", "--production", "--input", path, "--confirm").Exit);
    }

    [Fact]
    public async Task L2_382_6_OnlyTheRestaurantWriterAddsAndRemovesAPhoto()
    {
        await using var server = await Production();
        if (server == null) return;
        site.Server = server.ConnectionString;
        var path = site.File("patio.jpg");
        using (var bitmap = new SkiaSharp.SKBitmap(1800, 1000))
        {
            bitmap.Erase(new SkiaSharp.SKColor(90, 120, 160));
            using var data = bitmap.Encode(SkiaSharp.SKEncodedImageFormat.Jpeg, 85);
            File.WriteAllBytes(path, data.ToArray());
        }
        site.User = "looker";
        Assert.Equal(3, site.Og("restaurants", "images", "set", "--production", "--restaurant", "thin-place", "--file", path, "--alt", "Patio", "--confirm").Exit);
        await using (var db = server.Db()) Assert.Empty(await db.AdminPhotos.ToArrayAsync());
        site.User = "keeper";
        var added = site.Og("restaurants", "images", "set", "--production", "--restaurant", "thin-place", "--file", path, "--alt", "Patio", "--confirm");
        Assert.True(added.Exit == 0, added.Error);
        string image;
        await using (var db = server.Db())
        {
            var photo = await db.RestaurantPhotos.SingleAsync(x => x.Alt == "Patio");
            Assert.True(photo.IsCover);
            image = photo.Id.ToString("N");
            Assert.Equal("image/jpeg", (await db.AdminPhotos.SingleAsync()).ContentType);
        }
        var twice = site.Og("restaurants", "images", "set", "--production", "--restaurant", "thin-place", "--file", path, "--alt", "Patio again", "--confirm");
        Assert.True(twice.Exit == 0, twice.Error);
        Assert.Contains("already has that photo", twice.Out + twice.Error);
        await using (var db = server.Db()) Assert.Single(await db.RestaurantPhotos.Where(x => x.RestaurantId == db.Restaurants.Single(r => r.Slug == "thin-place").Id).ToArrayAsync());
        var removed = site.Og("restaurants", "images", "remove", "--production", "--restaurant", "thin-place", "--image", image, "--confirm");
        Assert.True(removed.Exit == 0, removed.Error);
        await using var after = server.Db();
        Assert.Empty(await after.RestaurantPhotos.Where(x => x.Alt == "Patio").ToArrayAsync());
        Assert.Single(await after.AdminPhotos.ToArrayAsync());
    }

    [Fact]
    public async Task L2_382_7_OnlyTheRestaurantWriterAddsAGeneratedPhotoAndItRecordsTheModelAndPrompt()
    {
        await using var server = await Production();
        if (server == null) return;
        site.Server = server.ConnectionString;
        site.GeminiKey = "test-key-382";
        site.Web = _ =>
        {
            using var bitmap = new SkiaSharp.SKBitmap(1200, 700);
            bitmap.Erase(new SkiaSharp.SKColor(200, 180, 120));
            using var data = bitmap.Encode(SkiaSharp.SKEncodedImageFormat.Png, 90);
            return new System.Net.Http.HttpResponseMessage(System.Net.HttpStatusCode.OK)
            {
                Content = new StringContent(System.Text.Json.JsonSerializer.Serialize(new
                {
                    candidates = new[] { new { content = new { parts = new object[]
                    {
                        new { inlineData = new { mimeType = "image/png", data = Convert.ToBase64String(data.ToArray()) } },
                        new { text = "A sunny table set for a family" }
                    } } } }
                }), System.Text.Encoding.UTF8, "application/json")
            };
        };
        site.User = "looker";
        Assert.Equal(3, site.Og("restaurants", "images", "generate", "--production", "--restaurant", "thin-place", "--confirm").Exit);
        await using (var db = server.Db()) Assert.Empty(await db.AdminPhotos.ToArrayAsync());
        site.User = "keeper";
        Assert.Equal(3, site.Og("restaurants", "images", "generate", "--production", "--restaurant", "thin-place").Exit);
        var made = site.Og("restaurants", "images", "generate", "--production", "--restaurant", "thin-place", "--confirm");
        Assert.True(made.Exit == 0, made.Error);
        await using var after = server.Db();
        var photo = await after.RestaurantPhotos.SingleAsync(x => x.Origin == "generated");
        Assert.True(photo.IsCover);
        Assert.Equal("A sunny table set for a family", photo.Alt);
        Assert.False(string.IsNullOrWhiteSpace(photo.Model));
        Assert.Contains("Thin Place", photo.Prompt);
    }

    [Fact]
    public async Task L2_379_6_RemovingARestaurantTakesItsPhotosAndLinks()
    {
        await using var server = await Production();
        if (server == null) return;
        site.Server = server.ConnectionString;
        site.User = "keeper";
        var removed = site.Og("restaurants", "remove", "--production", "--restaurant", "pasta-corner", "--confirm");
        Assert.True(removed.Exit == 0, removed.Error);
        await using var db = server.Db();
        Assert.Equal(["thin-place"], await db.Restaurants.Select(x => x.Slug).ToArrayAsync());
        Assert.Empty(await db.RestaurantPhotos.ToArrayAsync());
        Assert.Equal(["thin-place"], await db.RestaurantSlugs.Select(x => x.Slug).ToArrayAsync());
    }
}
