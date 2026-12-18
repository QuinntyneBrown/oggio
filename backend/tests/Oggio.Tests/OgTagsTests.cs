// Acceptance Test
// Traces to: L2-397
// Description: og lists the tags in use and the tags of one item, and adds and removes tags on an event, a restaurant or a
// film in the local database, with the Admin API's rules, a preview and a command that is safe to repeat.
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Oggio.Domain;
using Oggio.Infrastructure;
using Oggio.Infrastructure.Discovery;
namespace Oggio.Tests;

public sealed class OgTagsTests : IDisposable
{
    private const string Feed = "https://example.org/walks.ics";
    private readonly TransferSite site = new();
    public void Dispose() => site.Dispose();

    private static readonly Listing Walk = TransferSite.Listing("Lantern walk");
    private static string WalkId => Verification.EventId(Walk);
    private Guid pasta;

    private async Task Seed()
    {
        var row = new RestaurantRow
        {
            Id = Guid.NewGuid(), Slug = "pasta-corner", Name = "Pasta Corner", Cuisine = "Italian", Area = "Centretown",
            Status = RestaurantRules.Published, UpdatedBy = "ada@example.org"
        };
        pasta = row.Id;
        await site.Seed(row, new RestaurantSlugRow { Slug = row.Slug, RestaurantId = row.Id },
            new RestaurantSlugRow { Slug = "pasta-place", RestaurantId = row.Id },
            TransferSite.Approved(Feed), TransferSite.Row(Feed, new(Feed, TransferSite.Now, null, null, [Walk])),
            new AdminDocument
            {
                Id = FeedStore.FilmKey, Data = JsonSerializer.Serialize(new FilmCatalogue(TransferSite.Now, new(),
                    [new Film(1184918, "The Kite Makers", "G", 88, DateOnly.FromDateTime(TransferSite.Now.Date).AddDays(7), "", "Animation", "")]))
            });
    }

    private async Task<string[]> Stored(string kind, string item)
    {
        await using var db = site.Db();
        return [.. (await db.ItemTags.AsNoTracking().Where(x => x.Kind == kind && x.ItemId == item).ToListAsync())
            .OrderBy(x => x.AddedTicks).Select(x => x.Label)];
    }

    private JsonElement Json(params string[] args)
    {
        var result = site.Og([.. args, "--json"]);
        Assert.True(result.Exit == 0, result.Error);
        return JsonDocument.Parse(result.Out).RootElement.GetProperty("counts");
    }

    [Fact]
    public void L2_397_7_HelpListsTheTagCommandsWithAnExampleOfEach()
    {
        var all = site.Og("--help");
        Assert.Equal(0, all.Exit);
        foreach (var command in new[] { "og tags list", "og tags add", "og tags remove" }) Assert.Contains(command, all.Out);
        var one = site.Og("tags", "add", "--help");
        Assert.Equal(0, one.Exit);
        Assert.Contains("--kind", one.Out);
        Assert.Contains("--tag", one.Out);
        Assert.Contains("og tags add --production --kind event", one.Out);
    }

    [Fact]
    public async Task L2_397_2_AddPutsTagsOnARestaurantAnEventAndAFilmAndCanBeRunAgain()
    {
        await Seed();
        var added = site.Og("tags", "add", "--local", "--kind", "restaurant", "--item", "pasta-corner", "--tag", "Date Night, 18+");
        Assert.True(added.Exit == 0, added.Error);
        Assert.Contains("Added 2 tags to Pasta Corner.", added.Out);
        Assert.Equal(["Date Night", "18+"], await Stored("restaurant", ItemTagStore.Id(pasta)));

        // A tag the item carries is left as it is, whatever its letter case. An old link and the ID name the same restaurant.
        var again = Json("tags", "add", "--local", "--kind", "restaurant", "--item", "pasta-place", "--tag", "date night,Hidden gem");
        Assert.Equal(["Hidden gem"], [.. again.GetProperty("added").EnumerateArray().Select(x => x.GetString()!)]);
        Assert.Equal(["Date Night", "18+", "Hidden gem"], [.. again.GetProperty("tags").EnumerateArray().Select(x => x.GetString()!)]);
        var same = site.Og("tags", "add", "--local", "--kind", "restaurant", "--item", pasta.ToString(), "--tag", "18+");
        Assert.Equal(0, same.Exit);
        Assert.Contains("Pasta Corner already carries 18+.", same.Out);

        // A tag in use keeps the spelling first stored.
        Assert.Equal(0, site.Og("tags", "add", "--local", "--kind", "event", "--item", WalkId, "--tag", "DATE NIGHT").Exit);
        Assert.Equal(["Date Night"], await Stored("event", WalkId));
        Assert.Equal(0, site.Og("tags", "add", "--local", "--kind", "film", "--item", "1184918", "--tag", "Rainy day").Exit);
        Assert.Equal(["Rainy day"], await Stored("film", "1184918"));
    }

    [Fact]
    public async Task L2_397_2_RemoveTakesTagsOffAndIgnoresOneTheItemDoesNotCarry()
    {
        await Seed();
        site.Og("tags", "add", "--local", "--kind", "restaurant", "--item", "pasta-corner", "--tag", "Date Night,18+");
        var removed = site.Og("tags", "remove", "--local", "--kind", "restaurant", "--item", "pasta-corner", "--tag", "date night,Never there");
        Assert.True(removed.Exit == 0, removed.Error);
        Assert.Contains("Removed 1 tag from Pasta Corner.", removed.Out);
        Assert.Equal(["18+"], await Stored("restaurant", ItemTagStore.Id(pasta)));
        var nothing = site.Og("tags", "remove", "--local", "--kind", "restaurant", "--item", "pasta-corner", "--tag", "Never there");
        Assert.Equal(0, nothing.Exit);
        Assert.Contains("Pasta Corner does not carry Never there.", nothing.Out);
    }

    [Fact]
    public async Task L2_397_1_ListPrintsTheTagsInUseAndTheTagsOfOneItemAndChangesNothing()
    {
        await Seed();
        site.Og("tags", "add", "--local", "--kind", "restaurant", "--item", "pasta-corner", "--tag", "Date Night,18+");
        site.Og("tags", "add", "--local", "--kind", "event", "--item", WalkId, "--tag", "Date Night");
        site.Og("tags", "add", "--local", "--kind", "film", "--item", "1184918", "--tag", "Date Night,Rainy day");
        var before = System.IO.File.GetLastWriteTimeUtc(site.Database);

        var plain = site.Og("tags", "list", "--local");
        Assert.True(plain.Exit == 0, plain.Error);
        var lines = plain.Out.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        // Most used first, then by name.
        Assert.Equal(["Date Night  1 event  1 restaurant  1 film", "18+  0 events  1 restaurant  0 films",
            "Rainy day  0 events  0 restaurants  1 film", "3 tags."], lines);
        var tags = Json("tags", "list", "--local").GetProperty("tags");
        Assert.Equal(3, tags.GetArrayLength());
        Assert.Equal("Date Night", tags[0].GetProperty("tag").GetString());
        Assert.Equal(1, tags[0].GetProperty("films").GetInt32());

        var one = site.Og("tags", "list", "--local", "--kind", "restaurant", "--item", "pasta-corner");
        Assert.Equal(0, one.Exit);
        Assert.Equal(["Date Night", "18+", "Pasta Corner carries 2 tags."],
            one.Out.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries));
        Assert.Equal(before, System.IO.File.GetLastWriteTimeUtc(site.Database));
        // One of --kind and --item alone names no item.
        Assert.Equal(2, site.Og("tags", "list", "--local", "--kind", "restaurant").Exit);
        Assert.Equal(2, site.Og("tags", "list", "--local", "--dry-run").Exit);
    }

    [Fact]
    public async Task L2_397_3_ABrokenRuleAnUnknownKindOrAMissingItemChangesNothingAndExitsTwo()
    {
        await Seed();
        var tooLong = site.Og("tags", "add", "--local", "--kind", "restaurant", "--item", "pasta-corner", "--tag", "Fine," + new string('x', 61));
        Assert.Equal(2, tooLong.Exit);
        Assert.Contains("Keep a tag to 60 characters.", tooLong.Error);
        var empty = site.Og("tags", "add", "--local", "--kind", "restaurant", "--item", "pasta-corner", "--tag", " , ");
        Assert.Equal(2, empty.Exit);
        Assert.Contains("Enter a tag.", empty.Error);
        Assert.Empty(await Stored("restaurant", ItemTagStore.Id(pasta)));

        var kind = site.Og("tags", "add", "--local", "--kind", "venue", "--item", "x", "--tag", "A");
        Assert.Equal(2, kind.Exit);
        Assert.Contains("--kind is event, restaurant or film.", kind.Error);
        foreach (var (what, item) in new[] { ("restaurant", "no-such-place"), ("event", "0000"), ("film", "7"), ("film", "seven") })
        {
            var missing = site.Og("tags", "add", "--local", "--kind", what, "--item", item, "--tag", "A");
            Assert.Equal(2, missing.Exit);
            Assert.Contains($"No {what} has that", missing.Error);
        }
        await using var db = site.Db();
        Assert.Empty(await db.ItemTags.ToListAsync());
    }

    [Fact]
    public async Task L2_397_4_ADryRunChangesNothingAndProductionNeedsConfirm()
    {
        await Seed();
        var preview = site.Og("tags", "add", "--local", "--kind", "restaurant", "--item", "pasta-corner", "--tag", "Date Night", "--dry-run");
        Assert.True(preview.Exit == 0, preview.Error);
        Assert.Contains("Would add 1 tag to Pasta Corner: Date Night.", preview.Out);
        Assert.Empty(await Stored("restaurant", ItemTagStore.Id(pasta)));
        Assert.Equal(2, site.Og("tags", "add", "--local", "--kind", "restaurant", "--item", "pasta-corner", "--tag", "A", "--dry-run", "--confirm").Exit);

        // Refused before a database opens: this site has no production server at all.
        var refused = site.Og("tags", "add", "--production", "--kind", "restaurant", "--item", "pasta-corner", "--tag", "A");
        Assert.Equal(3, refused.Exit);
        Assert.Contains("A production change needs --confirm.", refused.Error);
    }

    [Fact]
    public async Task L2_397_2_AChangeTellsEveryReplicaThroughTheRevision()
    {
        await Seed();
        site.Og("tags", "add", "--local", "--kind", "event", "--item", WalkId, "--tag", "A");
        Guid first;
        await using (var db = site.Db()) first = (await db.AdminDocuments.SingleAsync(x => x.Id == ItemTagStore.RevisionId)).Version;
        site.Og("tags", "remove", "--local", "--kind", "event", "--item", WalkId, "--tag", "A");
        await using (var db = site.Db())
            Assert.NotEqual(first, (await db.AdminDocuments.SingleAsync(x => x.Id == ItemTagStore.RevisionId)).Version);
        // A command that changes nothing leaves the revision alone.
        Guid second;
        await using (var db = site.Db()) second = (await db.AdminDocuments.SingleAsync(x => x.Id == ItemTagStore.RevisionId)).Version;
        site.Og("tags", "remove", "--local", "--kind", "event", "--item", WalkId, "--tag", "A");
        await using (var db = site.Db())
            Assert.Equal(second, (await db.AdminDocuments.SingleAsync(x => x.Id == ItemTagStore.RevisionId)).Version);
    }

    [Fact]
    public async Task L2_397_5_ARestaurantExportCarriesTagsAndAnUpdateStoresThem()
    {
        await Seed();
        site.Og("tags", "add", "--local", "--kind", "restaurant", "--item", "pasta-corner", "--tag", "Date Night,18+");
        site.Og("tags", "add", "--local", "--kind", "event", "--item", WalkId, "--tag", "Hidden Gem");
        var path = site.File("restaurants.json");
        Assert.Equal(0, site.Og("restaurants", "export", "--local", "--output", path).Exit);
        var document = System.Text.Json.Nodes.JsonNode.Parse(System.IO.File.ReadAllText(path))!.AsObject();
        var entry = document["restaurants"]!.AsArray().Single()!.AsObject();
        Assert.Equal(["Date Night", "18+"], [.. entry["tags"]!.AsArray().Select(x => (string)x!)]);

        // The file as exported changes nothing.
        var same = site.Og("restaurants", "update", "--local", "--input", path);
        Assert.True(same.Exit == 0, same.Error);
        Assert.Contains("Nothing differs from the database.", same.Out);

        // An edited list becomes the restaurant's tags. A tag in use keeps the spelling first stored.
        entry["tags"] = new System.Text.Json.Nodes.JsonArray("18+", "hidden gem", " Patio ");
        System.IO.File.WriteAllText(path, document.ToJsonString());
        var preview = site.Og("restaurants", "update", "--local", "--input", path, "--dry-run");
        Assert.True(preview.Exit == 0, preview.Error);
        Assert.Contains("Would change 1 restaurant.", preview.Out);
        Assert.Equal(["Date Night", "18+"], await Stored("restaurant", ItemTagStore.Id(pasta)));
        var saved = site.Og("restaurants", "update", "--local", "--input", path);
        Assert.True(saved.Exit == 0, saved.Error);
        Assert.Equal(["18+", "Hidden Gem", "Patio"], (await Stored("restaurant", ItemTagStore.Id(pasta))).Order(StringComparer.Ordinal));

        // An entry without tags, as a file from before tags has, leaves them alone.
        entry.Remove("tags");
        System.IO.File.WriteAllText(path, document.ToJsonString());
        Assert.Equal(0, site.Og("restaurants", "update", "--local", "--input", path).Exit);
        Assert.Equal(["18+", "Hidden Gem", "Patio"], (await Stored("restaurant", ItemTagStore.Id(pasta))).Order(StringComparer.Ordinal));

        // A tag that breaks a rule is refused before a database opens.
        entry["tags"] = new System.Text.Json.Nodes.JsonArray("Fine", new string('x', 61));
        System.IO.File.WriteAllText(path, document.ToJsonString());
        var refused = site.Og("restaurants", "update", "--local", "--input", path);
        Assert.Equal(2, refused.Exit);
        Assert.Contains("pasta-corner: Keep a tag to 60 characters.", refused.Error);
        Assert.Equal(["18+", "Hidden Gem", "Patio"], (await Stored("restaurant", ItemTagStore.Id(pasta))).Order(StringComparer.Ordinal));
    }

    [Fact]
    public async Task L2_397_6_AnEventFileCarriesTagsAndAnImportAddsThem()
    {
        await Seed();
        site.Og("tags", "add", "--local", "--kind", "event", "--item", WalkId, "--tag", "Date Night,18+");
        // A tag on an event the file does not hold stays out of it.
        await site.Seed(new ItemTagRow { Kind = "event", ItemId = "gone", Key = "old", Label = "Old", AddedBy = "og", AddedTicks = 1 });
        var path = site.File("events.json");
        var exported = site.Og("events", "export", "--local", "--output", path);
        Assert.True(exported.Exit == 0, exported.Error);
        var document = System.Text.Json.Nodes.JsonNode.Parse(System.IO.File.ReadAllText(path))!.AsObject();
        var entry = Assert.Single(document["tags"]!.AsArray())!.AsObject();
        Assert.Equal(WalkId, (string)entry["event"]!);
        Assert.Equal(["Date Night", "18+"], [.. entry["tags"]!.AsArray().Select(x => (string)x!)]);
        Assert.Equal(0, site.Og("events", "validate", "--input", path).Exit);

        // The file gives the tags back to an event that lost them, and never takes one off.
        site.Og("tags", "remove", "--local", "--kind", "event", "--item", WalkId, "--tag", "Date Night,18+");
        site.Og("tags", "add", "--local", "--kind", "event", "--item", WalkId, "--tag", "Patio");
        var preview = site.Og("events", "import", "--local", "--input", path, "--dry-run");
        Assert.True(preview.Exit == 0, preview.Error);
        Assert.Contains("Tags to add to 1 event.", preview.Out);
        Assert.Equal(["Patio"], await Stored("event", WalkId));
        var imported = site.Og("events", "import", "--local", "--input", path);
        Assert.True(imported.Exit == 0, imported.Error);
        Assert.Equal(["18+", "Date Night", "Patio"], (await Stored("event", WalkId)).Order(StringComparer.Ordinal));
        var again = site.Og("events", "import", "--local", "--input", path);
        Assert.True(again.Exit == 0, again.Error);
        Assert.DoesNotContain("Tags to add", again.Out);

        // A tag that breaks a rule makes the file invalid.
        entry["tags"] = new System.Text.Json.Nodes.JsonArray(new string('x', 61));
        System.IO.File.WriteAllText(path, document.ToJsonString());
        var invalid = site.Og("events", "import", "--local", "--input", path);
        Assert.Equal(2, invalid.Exit);
        Assert.Contains("$.tags[0].tags  tag", invalid.Error);

        // A file from before tags is still read and changes none.
        document.Remove("tags");
        System.IO.File.WriteAllText(path, document.ToJsonString());
        var older = site.Og("events", "import", "--local", "--input", path);
        Assert.True(older.Exit == 0, older.Error);
        Assert.Equal(["18+", "Date Night", "Patio"], (await Stored("event", WalkId)).Order(StringComparer.Ordinal));
    }
}
