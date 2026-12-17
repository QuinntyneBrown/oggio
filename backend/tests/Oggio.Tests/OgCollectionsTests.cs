// Acceptance Test
// Traces to: L2-352, L2-358, L2-359, L2-361
// Description: og lists, shows and exports collections without changing them, saves an edited export as drafts over
// the version it read, refuses a stale copy, and checks every collection flag before it opens a database.
using System.Text.Json;
using System.Text.Json.Nodes;
using Oggio.Application.Collections;
using Oggio.Infrastructure;
namespace Oggio.Tests;

public sealed class OgCollectionsTests : IDisposable
{
    private readonly TransferSite site = new();
    public void Dispose() => site.Dispose();

    private static readonly Guid WinterId = Guid.Parse("6f0d3c1e-2a4b-4c5d-8e9f-0a1b2c3d4e5f");
    private static readonly Guid SpringId = Guid.Parse("7a1e4d2f-3b5c-4d6e-9f0a-1b2c3d4e5f60");

    private static StoredCollection Winter() => new(WinterId,
        new("Winter weekends", "Warm ideas for cold days", "Indoor play, skating and markets for families in January.",
            "winter-weekends", null, new("picked", []), [new("text") { Heading = "About", Text = "Ideas for the season." }]))
    {
        Version = 4,
        History = [new("created it", "Ada", TransferSite.Now.AddDays(-3))]
    };

    private static StoredCollection Spring() => new(SpringId,
        new("Spring outside", "First warm days", "Parks, farms and trails for the first warm weekends.",
            "spring-outside", null, new("picked", []), [new("text") { Heading = "About", Text = "Ideas for the season." }]))
    {
        Version = 1,
        History = [new("created it", "Ada", TransferSite.Now.AddDays(-1))]
    };

    private async Task Collections(params StoredCollection[] items)
    {
        var book = new CollectionBook { Collections = [.. items] };
        foreach (var item in items) book.Slugs[item.Draft.Slug] = item.Id;
        await site.Seed(new AdminDocument { Id = "collections", Data = JsonSerializer.Serialize(book), Version = Guid.NewGuid() });
    }

    private string Stored()
    {
        using var db = site.Db();
        return db.AdminDocuments.Single(d => d.Id == "collections").Data;
    }

    private CollectionBook Book() => JsonSerializer.Deserialize<CollectionBook>(Stored())!;

    private (int Exit, JsonElement Summary, string Error) Json(params string[] args)
    {
        var result = site.Og([.. args, "--json"]);
        return (result.Exit, JsonDocument.Parse(result.Out).RootElement, result.Error);
    }

    private string Export()
    {
        var path = site.File("collections-" + Guid.NewGuid().ToString("N") + ".json");
        Assert.Equal(0, site.Og("collections", "export", "--local", "--output", path).Exit);
        return path;
    }

    private static string Edit(string path, Guid id, Action<JsonObject> change)
    {
        var document = JsonNode.Parse(File.ReadAllText(path))!.AsObject();
        change(document["collections"]!.AsArray().Select(entry => entry!.AsObject()).Single(entry => (Guid)entry["id"]! == id));
        File.WriteAllText(path, document.ToJsonString());
        return path;
    }

    [Fact]
    public void L2_352_1_HelpListsTheCollectionCommands()
    {
        var result = site.Og("--help");
        Assert.Equal(0, result.Exit);
        foreach (var expected in new[]
        {
            "og collections list", "og collections show", "og collections export", "og collections update",
            "og collections hero set", "og collections images fetch", "og collections images generate", "--publish", "--schedule"
        })
            Assert.Contains(expected, result.Out);
    }

    [Theory]
    [InlineData("list")]
    [InlineData("list", "--local", "--production")]
    [InlineData("show", "--local")]
    [InlineData("export", "--local")]
    [InlineData("update", "--local")]
    [InlineData("update", "--local", "--input", "missing.json")]
    [InlineData("update", "--local", "--input", "missing.json", "--dry-run", "--confirm")]
    [InlineData("update", "--local", "--input", "missing.json", "--publish")]
    [InlineData("update", "--local", "--input", "missing.json", "--collection", "w", "--publish", "--schedule", "2027-01-09T07:00")]
    [InlineData("update", "--local", "--input", "missing.json", "--collection", "w", "--schedule", "next week")]
    [InlineData("images", "fetch", "--local", "--missing-only")]
    [InlineData("images", "fetch", "--local", "--collection", "w", "--all", "--missing-only")]
    [InlineData("images", "fetch", "--local", "--collection", "w")]
    [InlineData("images", "fetch", "--local", "--collection", "w", "--include-drafts", "--missing-only")]
    [InlineData("images", "generate", "--local", "--collection", "w", "--missing-only")]
    [InlineData("images", "generate", "--local", "--collection", "w", "--missing-only", "--limit", "0")]
    public void L2_352_2_UsageMistakesExitTwoBeforeOpeningADatabase(params string[] args)
    {
        File.Delete(site.Database);
        var result = site.Og(["collections", .. args]);
        Assert.Equal(2, result.Exit);
        Assert.DoesNotContain("Target:", result.Error);
        Assert.Empty(site.Requests);
    }

    [Fact]
    public async Task L2_358_1_ListNamesEveryCollectionNewestEditFirst()
    {
        await Collections(Winter(), Spring());
        var before = Stored();
        var result = Json("collections", "list", "--local");
        Assert.Equal(0, result.Exit);
        var listed = result.Summary.GetProperty("counts").GetProperty("collections").EnumerateArray().ToArray();
        Assert.Equal(["spring-outside", "winter-weekends"], listed.Select(item => item.GetProperty("collection").GetString()));
        Assert.All(listed, item =>
        {
            Assert.Equal("draft", item.GetProperty("status").GetString());
            Assert.Equal("hand-picked", item.GetProperty("events").GetString());
            Assert.False(item.GetProperty("hasHero").GetBoolean());
        });
        var text = site.Og("collections", "list", "--local");
        Assert.Contains("winter-weekends  Winter weekends  draft", text.Out);
        Assert.Contains("no hero", text.Out);
        Assert.Equal(before, Stored());
    }

    [Fact]
    public async Task L2_358_3_ShowGivesOneCollectionAndAnUnknownLinkIsAUsageError()
    {
        await Collections(Winter());
        var shown = Json("collections", "show", "--local", "--collection", "winter-weekends");
        Assert.Equal(0, shown.Exit);
        var collection = shown.Summary.GetProperty("counts").GetProperty("collection");
        Assert.Equal(("Winter weekends", "Warm ideas for cold days", 4),
            (collection.GetProperty("name").GetString(), collection.GetProperty("tagline").GetString(),
             collection.GetProperty("version").GetInt32()));
        Assert.Contains("Status: draft", site.Og("collections", "show", "--local", "--collection", "winter-weekends").Out);

        var missing = Json("collections", "show", "--local", "--collection", "summer-days");
        Assert.Equal(2, missing.Exit);
        Assert.Contains("No collection has that link.", missing.Error);
    }

    [Fact]
    public async Task L2_358_4_ExportWritesAFileUpdateCanReadAndNeverReplacesOne()
    {
        await Collections(Winter(), Spring());
        var before = Stored();
        var path = Export();
        var document = JsonDocument.Parse(File.ReadAllText(path)).RootElement;
        Assert.Equal(1, document.GetProperty("version").GetInt32());
        Assert.Equal(2, document.GetProperty("collections").GetArrayLength());
        Assert.Equal(4, site.Og("collections", "export", "--local", "--output", path).Exit);

        var unchanged = Json("collections", "update", "--local", "--input", path);
        Assert.True(unchanged.Exit == 0, unchanged.Error);
        Assert.Equal((2, 0), (unchanged.Summary.GetProperty("counts").GetProperty("unchanged").GetInt32(),
            unchanged.Summary.GetProperty("counts").GetProperty("changed").GetInt32()));
        Assert.Equal(before, Stored());
    }

    [Fact]
    public async Task L2_359_1_ADryRunShowsTheChangeAndSavesNothing()
    {
        await Collections(Winter(), Spring());
        var before = Stored();
        var path = Edit(Export(), WinterId, entry => entry["tagline"] = "Cosy ideas for cold days");
        var result = Json("collections", "update", "--local", "--input", path, "--dry-run");
        Assert.True(result.Exit == 0, result.Error);
        var counts = result.Summary.GetProperty("counts");
        Assert.Equal((1, 1, 0), (counts.GetProperty("planned").GetInt32(), counts.GetProperty("unchanged").GetInt32(),
            counts.GetProperty("changed").GetInt32()));
        Assert.Equal(before, Stored());
    }

    [Fact]
    public async Task L2_359_2_AnUpdateSavesADraftAndRecordsItInTheHistory()
    {
        await Collections(Winter(), Spring());
        var path = Edit(Export(), WinterId, entry => entry["tagline"] = "Cosy ideas for cold days");
        var result = Json("collections", "update", "--local", "--input", path);
        Assert.True(result.Exit == 0, result.Error);
        Assert.Equal(1, result.Summary.GetProperty("counts").GetProperty("changed").GetInt32());

        var book = Book();
        var winter = book.Collections.Single(item => item.Id == WinterId);
        Assert.Equal("Cosy ideas for cold days", winter.Draft.Tagline);
        Assert.Null(winter.Live);
        Assert.Null(winter.GoesLiveAt);
        Assert.Equal(5, winter.Version);
        Assert.Equal("og", winter.History[^1].Actor);
        Assert.Equal(1, book.Collections.Single(item => item.Id == SpringId).Version);
    }

    [Fact]
    public async Task L2_359_3_AStaleCopyIsRefusedAndNothingChanges()
    {
        await Collections(Winter());
        var path = Edit(Export(), WinterId, entry => entry["tagline"] = "Cosy ideas for cold days");
        var changed = new CollectionBook
        {
            Collections = [Winter() with { Version = 5, History = [new("created it", "Ada", TransferSite.Now.AddDays(-3)), new("changed the tagline", "Bea", TransferSite.Now)] }]
        };
        changed.Slugs["winter-weekends"] = WinterId;
        using (var db = site.Db())
        {
            var document = db.AdminDocuments.Single(d => d.Id == "collections");
            document.Data = JsonSerializer.Serialize(changed);
            document.Version = Guid.NewGuid();
            db.SaveChanges();
        }
        var before = Stored();
        var result = Json("collections", "update", "--local", "--input", path);
        Assert.Equal(2, result.Exit);
        Assert.Contains("stale", result.Error);
        Assert.Contains("Export again", result.Error);
        Assert.Equal(before, Stored());
    }

    [Fact]
    public async Task L2_359_4_AnInvalidFileNamesEachProblemAndChangesNothing()
    {
        await Collections(Winter());
        var before = Stored();
        var path = Edit(Export(), WinterId, entry =>
        {
            entry.Remove("name");
            entry["colour"] = "blue";
        });
        var result = site.Og("collections", "update", "--local", "--input", path);
        Assert.Equal(2, result.Exit);
        Assert.Contains("collections[0].name", result.Error);
        Assert.Contains("The collections file is invalid. Nothing was changed.", result.Error);
        Assert.Equal(before, Stored());
    }

    [Fact]
    public async Task L2_359_5_AProductionChangeNeedsConfirm()
    {
        await Collections(Winter());
        var path = Edit(Export(), WinterId, entry => entry["tagline"] = "Cosy ideas for cold days");
        var result = Json("collections", "update", "--production", "--input", path);
        Assert.Equal(3, result.Exit);
        Assert.Contains("--confirm", result.Error);
        Assert.DoesNotContain("Target:", result.Error);
    }

    [Fact]
    public async Task L2_361_1_ACollectionWithNoEventsWithoutAPictureCallsNoModel()
    {
        await Collections(Winter());
        var before = Stored();
        site.GeminiKey = "key";
        var result = Json("collections", "images", "generate", "--local", "--collection", "winter-weekends", "--missing-only",
            "--limit", "5", "--dry-run");
        Assert.Equal(0, result.Exit);
        Assert.Empty(site.Requests);
        Assert.Equal(before, Stored());

        var missing = Json("collections", "images", "fetch", "--local", "--collection", "summer-days", "--missing-only", "--dry-run");
        Assert.Equal(2, missing.Exit);
        Assert.Contains("No collection has that link.", missing.Error);
    }
}
