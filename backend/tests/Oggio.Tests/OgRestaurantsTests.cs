// Acceptance Test
// Traces to: L2-378, L2-379, L2-380, L2-381, L2-382
// Description: og publishes, unpublishes, closes and removes one restaurant, and lists and shows the restaurants of one database without changing them, filters the list, follows an old link, and checks every flag before it opens a database.
using System.Text.Json;
using System.Text.Json.Nodes;
using Oggio.Domain;
using Oggio.Infrastructure;
using SkiaSharp;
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


    private string StatusOf(string slug)
    {
        using var db = site.Db();
        return db.Restaurants.Single(x => x.Slug == slug).Status;
    }

    [Fact]
    public async Task APreviewSaysWhatWouldChangeAndChangesNothing()
    {
        await Seed();
        var result = site.Og("restaurants", "publish", "--local", "--restaurant", "bangkok-table", "--dry-run");
        Assert.Equal(0, result.Exit);
        Assert.Contains("Would make Bangkok Table published.", result.Out);
        Assert.Equal("draft", StatusOf("bangkok-table"));
    }

    [Fact]
    public async Task ACompleteDraftIsPublishedAndLaterUnpublishedAndClosed()
    {
        await Seed();
        Assert.Equal(0, site.Og("restaurants", "publish", "--local", "--restaurant", "bangkok-table").Exit);
        Assert.Equal("published", StatusOf("bangkok-table"));
        using (var db = site.Db())
            Assert.Equal("og", db.Restaurants.Single(x => x.Slug == "bangkok-table").UpdatedBy);
        Assert.Equal(0, site.Og("restaurants", "unpublish", "--local", "--restaurant", "bangkok-table").Exit);
        Assert.Equal("draft", StatusOf("bangkok-table"));
        Assert.Equal(0, site.Og("restaurants", "close", "--local", "--restaurant", "bangkok-table").Exit);
        Assert.Equal("closed", StatusOf("bangkok-table"));
    }

    [Fact]
    public async Task ARestaurantAlreadyInThatStatusIsReportedUnchanged()
    {
        await Seed();
        var (exit, summary, _) = Json("restaurants", "publish", "--local", "--restaurant", "pasta-corner");
        Assert.Equal(0, exit);
        Assert.Equal("unchanged", summary.GetProperty("outcome").GetString());
    }

    [Fact]
    public async Task AnIncompleteRestaurantIsNotPublishedAndTheMissingDetailsAreNamed()
    {
        var thin = Row("Thin Place", "", "", RestaurantRules.Draft);
        thin.Summary = "";
        thin.Hours = "[]";
        await site.Seed(thin, new RestaurantSlugRow { Slug = thin.Slug, RestaurantId = thin.Id },
            new RestaurantPhotoRow { Id = Guid.NewGuid(), RestaurantId = thin.Id, IsCover = true, Alt = "", Origin = "upload" });
        var result = site.Og("restaurants", "publish", "--local", "--restaurant", "thin-place");
        Assert.Equal(2, result.Exit);
        Assert.Contains("cuisine, summary, area, hours, photo alt text", result.Error);
        Assert.Equal("draft", StatusOf("thin-place"));
    }

    [Fact]
    public async Task RemovingAPreviewedRestaurantTakesItsPhotosAndLinksToo()
    {
        await Seed();
        Assert.Contains("Would remove Pasta Corner and its 2 photos.", site.Og("restaurants", "remove", "--local", "--restaurant", "pasta-corner", "--dry-run").Out);
        using (var db = site.Db()) Assert.Equal(3, db.Restaurants.Count());
        // An old link finds it too.
        Assert.Equal(0, site.Og("restaurants", "remove", "--local", "--restaurant", "pasta-place").Exit);
        using var after = site.Db();
        Assert.Equal(["bangkok-table", "kanata-kitchen"], after.Restaurants.Select(x => x.Slug).OrderBy(x => x));
        Assert.Empty(after.RestaurantPhotos);
        Assert.DoesNotContain(after.RestaurantSlugs, x => x.Slug.StartsWith("pasta"));
    }

    [Fact]
    public async Task ALinkNoRestaurantHasChangesNothing()
    {
        await Seed();
        var result = site.Og("restaurants", "close", "--local", "--restaurant", "nowhere");
        Assert.Equal(2, result.Exit);
        Assert.Contains("No restaurant has that link", result.Error);
    }

    [Fact]
    public async Task AProductionChangeNeedsConfirmAndStopsBeforeADatabaseIsOpened()
    {
        await Seed();
        var result = site.Og("restaurants", "remove", "--production", "--restaurant", "pasta-corner");
        Assert.Equal(3, result.Exit);
        Assert.Contains("--confirm", result.Error);
        Assert.DoesNotContain("Target:", result.Error);
    }

    [Theory]
    [InlineData("publish")]
    [InlineData("publish", "--local", "--production", "--restaurant", "x")]
    [InlineData("close", "--local", "--restaurant", "x", "--dry-run", "--confirm")]
    [InlineData("remove", "--local", "--restaurant", " ")]
    public void EveryChangeFlagErrorExitsTwoBeforeADatabaseIsOpened(params string[] args)
    {
        var result = site.Og(["restaurants", .. args]);
        Assert.Equal(2, result.Exit);
        Assert.DoesNotContain("Target:", result.Error);
    }


    private string Input(Action<JsonObject>? change = null)
    {
        var details = new JsonObject
        {
            ["name"] = "Maple Bistro", ["cuisine"] = "Canadian", ["summary"] = "Poutine and pancakes.", ["address"] = "5 Bank St, Ottawa",
            ["area"] = "Centretown", ["priceRange"] = 2, ["website"] = "https://example.org/maple",
            ["familyDetails"] = new JsonArray("kidsMenu"), ["hours"] = new JsonArray(new JsonObject { ["weekday"] = 6, ["opens"] = "09:00", ["closes"] = "15:00" })
        };
        change?.Invoke(details);
        return site.Write("restaurant-" + Guid.NewGuid().ToString("N") + ".json", details);
    }

    [Fact]
    public void ACreatedRestaurantIsADraftWithItsLinkAndNoOldLinksMissing()
    {
        var created = site.Og("restaurants", "create", "--local", "--input", Input());
        Assert.Equal(0, created.Exit);
        Assert.Contains("Created Maple Bistro as a draft.", created.Out);
        using var db = site.Db();
        var row = db.Restaurants.Single();
        Assert.Equal(("maple-bistro", "draft", "og", "Canadian", 2), (row.Slug, row.Status, row.UpdatedBy, row.Cuisine, row.PriceRange));
        Assert.Contains("kidsMenu", row.FamilyDetails);
        Assert.Equal("maple-bistro", db.RestaurantSlugs.Single().Slug);
        Assert.Equal("draft", site.Og("restaurants", "show", "--local", "--restaurant", "maple-bistro", "--json").Out.Contains("\"status\":\"draft\"") ? "draft" : "?");
    }

    [Fact]
    public void CreateWithPublishMakesItPublic()
    {
        Assert.Equal(0, site.Og("restaurants", "create", "--local", "--input", Input(), "--publish").Exit);
        using var db = site.Db();
        Assert.Equal("published", db.Restaurants.Single().Status);
    }

    [Fact]
    public void APreviewCreatesNothing()
    {
        var result = site.Og("restaurants", "create", "--local", "--input", Input(), "--dry-run");
        Assert.Equal(0, result.Exit);
        Assert.Contains("Would create Maple Bistro at oggio.ca/restaurants/maple-bistro as a draft.", result.Out);
        using var db = site.Db();
        Assert.Empty(db.Restaurants);
    }

    [Fact]
    public void RunningItAgainChangesNothingButAnotherRestaurantWithThatLinkIsRefused()
    {
        var input = Input();
        Assert.Equal(0, site.Og("restaurants", "create", "--local", "--input", input).Exit);
        var again = site.Og("restaurants", "create", "--local", "--input", input);
        Assert.Equal(0, again.Exit);
        Assert.Contains("already exists", again.Out);
        var other = site.Og("restaurants", "create", "--local", "--input", Input(d => d["address"] = "9 Elsewhere Rd"));
        Assert.Equal(2, other.Exit);
        Assert.Contains("Another restaurant has used the link maple-bistro", other.Error);
        using var db = site.Db();
        Assert.Single(db.Restaurants);
    }

    [Fact]
    public void EveryProblemInTheFileIsNamedAndNothingIsCreated()
    {
        var result = site.Og("restaurants", "create", "--local", "--input", Input(d => { d["name"] = ""; d["priceRange"] = 7; d["website"] = "ftp://x"; }));
        Assert.Equal(2, result.Exit);
        Assert.Contains("Give the restaurant a name.", result.Error);
        Assert.Contains("price range", result.Error);
        Assert.Contains("website", result.Error);
        using var db = site.Db();
        Assert.Empty(db.Restaurants);
    }

    [Fact]
    public void PublishNeedsTheDetailsAFamilySees()
    {
        var result = site.Og("restaurants", "create", "--local", "--input", Input(d => { d.Remove("summary"); d["hours"] = new JsonArray(); }), "--publish");
        Assert.Equal(2, result.Exit);
        Assert.Contains("cannot be published without its summary", result.Error);
        using var db = site.Db();
        Assert.Empty(db.Restaurants);
    }

    [Theory]
    [InlineData("create")]
    [InlineData("create", "--local", "--input", "missing.json")]
    [InlineData("create", "--local", "--production", "--input", "x.json")]
    public void ACreateFlagOrFileErrorExitsTwoBeforeADatabaseIsOpened(params string[] args)
    {
        var result = site.Og(["restaurants", .. args]);
        Assert.Equal(2, result.Exit);
        Assert.DoesNotContain("Target:", result.Error);
    }

    [Fact]
    public void AnUnknownFieldInTheFileIsRefused()
    {
        var result = site.Og("restaurants", "create", "--local", "--input", Input(d => d["status"] = "published"));
        Assert.Equal(2, result.Exit);
        using var db = site.Db();
        Assert.Empty(db.Restaurants);
    }

    [Fact]
    public void AProductionCreateNeedsConfirm()
    {
        var result = site.Og("restaurants", "create", "--production", "--input", Input());
        Assert.Equal(3, result.Exit);
        Assert.DoesNotContain("Target:", result.Error);
    }


    private string Exported()
    {
        var path = site.File("restaurants-" + Guid.NewGuid().ToString("N") + ".json");
        Assert.Equal(0, site.Og("restaurants", "export", "--local", "--output", path).Exit);
        return path;
    }

    private static string Edit(string path, string slug, Action<JsonObject> change)
    {
        var document = JsonNode.Parse(File.ReadAllText(path))!.AsObject();
        change(document["restaurants"]!.AsArray().Select(x => x!.AsObject()).Single(x => (string)x["slug"]! == slug));
        File.WriteAllText(path, document.ToJsonString());
        return path;
    }

    [Fact]
    public async Task AnExportHoldsEveryRestaurantAndNeverReplacesAFile()
    {
        await Seed();
        var path = Exported();
        var restaurants = JsonNode.Parse(File.ReadAllText(path))!["restaurants"]!.AsArray();
        Assert.Equal(["Bangkok Table", "Kanata Kitchen", "Pasta Corner"], restaurants.Select(x => (string)x!["name"]!));
        var pasta = restaurants[2]!;
        Assert.Equal("published", (string)pasta["status"]!);
        Assert.Equal("11:30", (string)pasta["hours"]![0]!["opens"]!);
        var again = site.Og("restaurants", "export", "--local", "--output", path);
        Assert.Equal(4, again.Exit);
        Assert.Equal(restaurants.ToJsonString(), JsonNode.Parse(File.ReadAllText(path))!["restaurants"]!.ToJsonString());
    }

    [Fact]
    public async Task AnEditedExportSavesOnlyWhatChangedAndAnUntouchedOneChangesNothing()
    {
        await Seed();
        var untouched = site.Og("restaurants", "update", "--local", "--input", Exported());
        Assert.Equal(0, untouched.Exit);
        Assert.Contains("Nothing differs", untouched.Out);

        var path = Edit(Exported(), "pasta-corner", x => { x["cuisine"] = "Italian and pizza"; x["priceRange"] = 3; x["status"] = "closed"; });
        var preview = site.Og("restaurants", "update", "--local", "--input", path, "--dry-run");
        Assert.Contains("Would change 1 restaurant.", preview.Out);
        using (var before = site.Db()) Assert.Equal("Italian", before.Restaurants.Single(x => x.Slug == "pasta-corner").Cuisine);

        var saved = site.Og("restaurants", "update", "--local", "--input", path);
        Assert.Equal(0, saved.Exit);
        Assert.Contains("Changed 1 restaurant.", saved.Out);
        using var db = site.Db();
        var row = db.Restaurants.Single(x => x.Slug == "pasta-corner");
        Assert.Equal(("Italian and pizza", 3, "og"), (row.Cuisine, row.PriceRange, row.UpdatedBy));
        // The status is changed with publish, unpublish or close, never by an edit of the file.
        Assert.Equal("published", row.Status);
    }

    [Fact]
    public async Task ACopyThatIsOutOfDateIsRefusedWholeAndNothingIsOverwritten()
    {
        await Seed();
        var stale = Exported();
        // Someone else saves the restaurant after the export.
        Assert.Equal(0, site.Og("restaurants", "update", "--local", "--input", Edit(Exported(), "pasta-corner", x => x["summary"] = "New summary.")).Exit);
        Edit(stale, "pasta-corner", x => x["summary"] = "My older edit.");
        Edit(stale, "bangkok-table", x => x["cuisine"] = "Lao");
        var result = site.Og("restaurants", "update", "--local", "--input", stale);
        Assert.Equal(2, result.Exit);
        Assert.Contains("pasta-corner: it changed after you exported it", result.Error);
        using var db = site.Db();
        Assert.Equal("New summary.", db.Restaurants.Single(x => x.Slug == "pasta-corner").Summary);
        Assert.Equal("Thai", db.Restaurants.Single(x => x.Slug == "bangkok-table").Cuisine);
    }

    [Fact]
    public async Task ALinkCannotBeChangedAndEveryProblemIsNamed()
    {
        await Seed();
        var renamed = site.Og("restaurants", "update", "--local", "--input", Edit(Exported(), "pasta-corner", x => x["slug"] = "pasta-place-2"));
        Assert.Equal(2, renamed.Exit);
        Assert.Contains("a link cannot change here", renamed.Error);
        var bad = site.Og("restaurants", "update", "--local", "--input", Edit(Exported(), "pasta-corner", x => { x["name"] = ""; x["priceRange"] = 9; }));
        Assert.Equal(2, bad.Exit);
        Assert.Contains("Give the restaurant a name.", bad.Error);
        Assert.Contains("price range", bad.Error);
        using var db = site.Db();
        Assert.Equal("Pasta Corner", db.Restaurants.Single(x => x.Slug == "pasta-corner").Name);
    }

    [Theory]
    [InlineData("export")]
    [InlineData("export", "--local", "--output", " ")]
    [InlineData("update", "--local", "--input", "missing.json")]
    [InlineData("update", "--local", "--production", "--input", "x.json")]
    public void AnExportOrUpdateFlagOrFileErrorExitsTwoBeforeADatabaseIsOpened(params string[] args)
    {
        var result = site.Og(["restaurants", .. args]);
        Assert.Equal(2, result.Exit);
        Assert.DoesNotContain("Target:", result.Error);
    }


    private static int shade;

    // Each picture differs, because the same picture is added to a restaurant once (L2-382 criterion 8).
    private string Picture(int width = 1800, int height = 1000)
    {
        var path = site.File("photo-" + Guid.NewGuid().ToString("N") + ".jpg");
        using var bitmap = new SKBitmap(width, height);
        bitmap.Erase(new SKColor((byte)(40 + Interlocked.Increment(ref shade) * 7 % 180), 120, 160));
        using var data = bitmap.Encode(SKEncodedImageFormat.Jpeg, 85);
        File.WriteAllBytes(path, data.ToArray());
        return path;
    }

    private static HttpResponseMessage Gemini(byte[] picture, string alt = "A sunny table set for a family") =>
        new(System.Net.HttpStatusCode.OK)
        {
            Content = new StringContent(JsonSerializer.Serialize(new
            {
                candidates = new[] { new { content = new { parts = new object[]
                {
                    new { inlineData = new { mimeType = "image/png", data = Convert.ToBase64String(picture) } },
                    new { text = alt }
                } } } }
            }), System.Text.Encoding.UTF8, "application/json")
        };

    // L2-382 criterion 7: Nano Banana makes a photo for each restaurant without one, labelled generated, and it becomes the cover.
    [Fact]
    public async Task GeneratingPhotosForRestaurantsWithNoneStopsAtTheLimitAndNeverTouchesOthers()
    {
        await Seed();
        var preview = site.Og("restaurants", "images", "generate", "--local", "--missing-only", "--dry-run");
        Assert.Equal(0, preview.Exit);
        Assert.Contains("2 to generate", preview.Out + preview.Error);
        Assert.Contains("Bangkok Table", preview.Out + preview.Error);
        using (var db = site.Db()) Assert.Equal(2, db.RestaurantPhotos.Count());

        Assert.Equal(3, site.Og("restaurants", "images", "generate", "--local", "--missing-only").Exit);
        site.GeminiKey = "test-key-382";
        var prompts = new List<string>();
        site.Web = request =>
        {
            prompts.Add(request.Content!.ReadAsStringAsync().Result);
            using var bitmap = new SKBitmap(1200, 700);
            bitmap.Erase(new SKColor(200, 180, 120));
            using var data = bitmap.Encode(SKEncodedImageFormat.Png, 90);
            return Gemini(data.ToArray());
        };
        var result = site.Og("restaurants", "images", "generate", "--local", "--missing-only", "--limit", "1");
        Assert.True(result.Exit == 0, result.Error);
        Assert.DoesNotContain("test-key-382", result.Out + result.Error);
        Assert.Single(prompts);
        using var check = site.Db();
        var made = Assert.Single(check.RestaurantPhotos.Where(x => x.Origin == "generated").ToList());
        Assert.True(made.IsCover);
        Assert.Equal("A sunny table set for a family", made.Alt);
        var owner = check.Restaurants.Single(x => x.Id == made.RestaurantId);
        Assert.Contains(owner.Name, made.Prompt);
        Assert.Contains(owner.Slug, new[] { "bangkok-table", "kanata-kitchen" });
        Assert.Equal("og", owner.UpdatedBy);
        Assert.Equal(2, check.RestaurantPhotos.Count(x => x.Origin == "upload"));
        // Pasta Corner has photos and is left alone.
        Assert.Equal(2, check.RestaurantPhotos.Count(x => x.RestaurantId == check.Restaurants.Single(r => r.Slug == "pasta-corner").Id));
    }

    // L2-382 criterion 8: the same file added twice to one restaurant adds nothing the second time.
    [Fact]
    public async Task TheSameFileAddedTwiceAddsNothingTheSecondTime()
    {
        await Seed();
        var file = Picture();
        Assert.Equal(0, site.Og("restaurants", "images", "set", "--local", "--restaurant", "bangkok-table", "--file", file, "--alt", "The patio").Exit);
        var again = site.Og("restaurants", "images", "set", "--local", "--restaurant", "bangkok-table", "--file", file, "--alt", "The patio again");
        Assert.Equal(0, again.Exit);
        Assert.Contains("already has that photo", again.Out + again.Error);
        using var db = site.Db();
        Assert.Equal(1, db.RestaurantPhotos.Count(x => x.Alt.StartsWith("The patio")));
        // Another restaurant may hold the same picture.
        Assert.Equal(0, site.Og("restaurants", "images", "set", "--local", "--restaurant", "kanata-kitchen", "--file", file, "--alt", "The patio").Exit);
    }

    [Fact]
    public async Task AFirstPhotoBecomesTheCoverAndALaterOneOnlyWhenAsked()
    {
        await Seed();
        var added = site.Og("restaurants", "images", "set", "--local", "--restaurant", "bangkok-table", "--file", Picture(), "--alt", "The dining room");
        Assert.Equal(0, added.Exit);
        Assert.Matches("Its ID is [0-9a-f]{32}\\.", added.Out);
        Assert.Equal(0, site.Og("restaurants", "images", "set", "--local", "--restaurant", "bangkok-table", "--file", Picture(), "--alt", "The patio").Exit);
        using (var db = site.Db())
        {
            var photos = db.RestaurantPhotos.Where(x => x.Alt == "The dining room" || x.Alt == "The patio").OrderBy(x => x.Position).ToList();
            Assert.Equal([true, false], photos.Select(x => x.IsCover));
            Assert.Equal("upload", photos[0].Origin);
            Assert.Equal(2, db.AdminPhotos.Count());
            Assert.Equal("og", db.Restaurants.Single(x => x.Slug == "bangkok-table").UpdatedBy);
        }
        Assert.Equal(0, site.Og("restaurants", "images", "set", "--local", "--restaurant", "bangkok-table", "--file", Picture(), "--alt", "The bar", "--cover").Exit);
        using var after = site.Db();
        Assert.Equal(["The bar"], after.RestaurantPhotos.Where(x => x.IsCover && x.Alt != "Pasta").Select(x => x.Alt));
    }

    [Fact]
    public async Task ShowListsEachPhotoWithItsIdAndRemoveTakesOneOutPassingTheCoverOn()
    {
        await Seed();
        site.Og("restaurants", "images", "set", "--local", "--restaurant", "bangkok-table", "--file", Picture(), "--alt", "The dining room");
        site.Og("restaurants", "images", "set", "--local", "--restaurant", "bangkok-table", "--file", Picture(), "--alt", "The patio");
        var shown = Json("restaurants", "show", "--local", "--restaurant", "bangkok-table").Summary.GetProperty("counts").GetProperty("restaurant").GetProperty("pictures");
        Assert.Equal(["The dining room", "The patio"], shown.EnumerateArray().Select(x => x.GetProperty("alt").GetString()!));
        var cover = shown[0].GetProperty("image").GetString()!;
        Assert.Contains(cover + "  cover  The dining room", site.Og("restaurants", "show", "--local", "--restaurant", "bangkok-table").Out);

        var gone = site.Og("restaurants", "images", "remove", "--local", "--restaurant", "bangkok-table", "--image", cover);
        Assert.Equal(0, gone.Exit);
        using var db = site.Db();
        var left = db.RestaurantPhotos.Where(x => x.Alt == "The patio" || x.Alt == "The dining room").ToList();
        Assert.Equal(["The patio"], left.Select(x => x.Alt));
        Assert.True(left[0].IsCover);
        // The picture's bytes stay in the catalogue.
        Assert.Equal(2, db.AdminPhotos.Count());
    }

    [Fact]
    public async Task APreviewChangesNothingAndABadFileOrAltIsRefusedBeforeADatabaseIsOpened()
    {
        await Seed();
        Assert.Contains("Would add a photo to Bangkok Table as its cover.",
            site.Og("restaurants", "images", "set", "--local", "--restaurant", "bangkok-table", "--file", Picture(), "--alt", "x", "--dry-run").Out);
        using (var db = site.Db()) Assert.Empty(db.AdminPhotos);
        foreach (var args in new[]
        {
            new[] { "--file", Picture(800, 400), "--alt", "Too small" },
            new[] { "--file", Picture(1800, 2400), "--alt", "Portrait" },
            new[] { "--file", "missing.jpg", "--alt", "Missing" },
            new[] { "--file", Picture(), "--alt", " " }
        })
        {
            var result = site.Og(["restaurants", "images", "set", "--local", "--restaurant", "bangkok-table", .. args]);
            Assert.Equal(2, result.Exit);
            Assert.DoesNotContain("Target:", result.Error);
        }
        using var after = site.Db();
        Assert.Empty(after.AdminPhotos);
    }

    [Fact]
    public async Task APhotoThatIsNotTheRestaurantsOrALinkNobodyHasIsRefused()
    {
        await Seed();
        Assert.Equal(2, site.Og("restaurants", "images", "remove", "--local", "--restaurant", "bangkok-table", "--image", Guid.NewGuid().ToString("N")).Exit);
        Assert.Equal(2, site.Og("restaurants", "images", "remove", "--local", "--restaurant", "bangkok-table", "--image", "nonsense").Exit);
        Assert.Equal(2, site.Og("restaurants", "images", "set", "--local", "--restaurant", "nowhere", "--file", Picture(), "--alt", "x").Exit);
        using var db = site.Db();
        Assert.Empty(db.AdminPhotos);
        Assert.Equal(2, db.RestaurantPhotos.Count());
    }

    [Fact]
    public async Task AProductionPhotoChangeNeedsConfirm()
    {
        await Seed();
        var result = site.Og("restaurants", "images", "set", "--production", "--restaurant", "pasta-corner", "--file", Picture(), "--alt", "x");
        Assert.Equal(3, result.Exit);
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
