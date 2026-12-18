// Acceptance Test
// Traces to: L2-397
// Description: In production og reads tags with the tag reader role and changes them only with the tag writer role, through
// one procedure. A change without the role leaves everything as it was, and a restaurant export and update carry tags.
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Oggio.Domain;
using Oggio.Infrastructure;
using Oggio.Infrastructure.Discovery;
namespace Oggio.Tests;

public sealed class OgTagsProductionTests : IDisposable
{
    private const string Feed = "https://example.org/walks.ics";
    private static readonly Listing Walk = TransferSite.Listing("Lantern walk");
    private readonly TransferSite site = new();
    public void Dispose() => site.Dispose();

    // GitHub Actions supplies a disposable SQL Server.
    private static async Task<TestSqlServer?> Production()
    {
        if (Environment.GetEnvironmentVariable("OGGIO_TEST_SQL") is not { Length: > 0 }) return null;
        var server = await TestSqlServer.Create();
        await server.Execute(File.ReadAllText(TestSqlServer.Repository("infra/transfer-roles.sql")));
        await server.Execute("CREATE USER feeds WITHOUT LOGIN; ALTER ROLE oggio_transfer_reader ADD MEMBER feeds;" +
            "CREATE USER looker WITHOUT LOGIN; ALTER ROLE oggio_tag_reader ADD MEMBER looker;" +
            "CREATE USER tagger WITHOUT LOGIN; ALTER ROLE oggio_tag_writer ADD MEMBER tagger;" +
            "CREATE USER reader WITHOUT LOGIN; ALTER ROLE oggio_restaurant_reader ADD MEMBER reader;" +
            "CREATE USER keeper WITHOUT LOGIN; ALTER ROLE oggio_restaurant_writer ADD MEMBER keeper;");
        await using var db = server.Db();
        var pasta = new RestaurantRow
        {
            Id = Guid.NewGuid(), Slug = "pasta-corner", Name = "Pasta Corner", Cuisine = "Italian", Area = "Centretown",
            Status = RestaurantRules.Draft, UpdatedBy = "ada@example.org"
        };
        db.AddRange(pasta, new RestaurantSlugRow { Slug = pasta.Slug, RestaurantId = pasta.Id },
            TransferSite.Approved(Feed), TransferSite.Row(Feed, new(Feed, TransferSite.Now, null, null, [Walk])),
            new AdminDocument
            {
                Id = FeedStore.FilmKey, Data = JsonSerializer.Serialize(new FilmCatalogue(TransferSite.Now, new(),
                    [new Film(1184918, "The Kite Makers", "G", 88, DateOnly.FromDateTime(TransferSite.Now.Date).AddDays(7), "", "Animation", "")]))
            });
        await db.SaveChangesAsync();
        return server;
    }

    private static async Task<string[]> Stored(TestSqlServer server, string kind)
    {
        await using var db = server.Db();
        return [.. (await db.ItemTags.AsNoTracking().Where(x => x.Kind == kind).ToListAsync()).OrderBy(x => x.AddedTicks).Select(x => x.Label)];
    }

    [Fact]
    public async Task L2_397_4_OnlyTheTagWriterChangesTagsAndTheReaderListsThem()
    {
        await using var server = await Production();
        if (server == null) return;
        site.Server = server.ConnectionString;

        // A reader cannot change tags, and the feeds alone do not reach them.
        site.User = "looker";
        var refused = site.Og("tags", "add", "--production", "--kind", "restaurant", "--item", "pasta-corner", "--tag", "Date Night", "--confirm");
        Assert.Equal(3, refused.Exit);
        Assert.Contains("oggio_tag_writer", refused.Error);
        Assert.Empty(await Stored(server, "restaurant"));

        site.User = "tagger";
        Assert.Equal(3, site.Og("tags", "add", "--production", "--kind", "restaurant", "--item", "pasta-corner", "--tag", "Date Night").Exit);
        var preview = site.Og("tags", "add", "--production", "--kind", "restaurant", "--item", "pasta-corner", "--tag", "Date Night", "--dry-run");
        Assert.True(preview.Exit == 0, preview.Error);
        Assert.Empty(await Stored(server, "restaurant"));
        var added = site.Og("tags", "add", "--production", "--kind", "restaurant", "--item", "pasta-corner", "--tag", "Date Night,18+", "--confirm");
        Assert.True(added.Exit == 0, added.Error);
        Assert.Equal(["Date Night", "18+"], await Stored(server, "restaurant"));
        // Each of the three kinds is found, and a tag in use keeps its first spelling.
        var onEvent = site.Og("tags", "add", "--production", "--kind", "event", "--item", Verification.EventId(Walk), "--tag", "date night", "--confirm");
        Assert.True(onEvent.Exit == 0, onEvent.Error);
        Assert.Equal(["Date Night"], await Stored(server, "event"));
        var onFilm = site.Og("tags", "add", "--production", "--kind", "film", "--item", "1184918", "--tag", "Rainy day", "--confirm");
        Assert.True(onFilm.Exit == 0, onFilm.Error);
        Assert.Equal(2, site.Og("tags", "add", "--production", "--kind", "film", "--item", "7", "--tag", "Rainy day", "--confirm").Exit);
        // Every replica learns of a change from the revision row.
        Guid revision;
        await using (var db = server.Db()) revision = (await db.AdminDocuments.SingleAsync(x => x.Id == ItemTagStore.RevisionId)).Version;
        var removed = site.Og("tags", "remove", "--production", "--kind", "restaurant", "--item", "pasta-corner", "--tag", "18+", "--confirm");
        Assert.True(removed.Exit == 0, removed.Error);
        Assert.Equal(["Date Night"], await Stored(server, "restaurant"));
        await using (var db = server.Db())
            Assert.NotEqual(revision, (await db.AdminDocuments.SingleAsync(x => x.Id == ItemTagStore.RevisionId)).Version);

        site.User = "looker";
        var listed = site.Og("tags", "list", "--production");
        Assert.True(listed.Exit == 0, listed.Error);
        Assert.Contains("Date Night  1 event  1 restaurant  0 films", listed.Out);
        var one = site.Og("tags", "list", "--production", "--kind", "film", "--item", "1184918");
        Assert.True(one.Exit == 0, one.Error);
        Assert.Contains("Rainy day", one.Out);
    }

    [Fact]
    public async Task L2_397_5_ARestaurantReaderExportsTagsAndARestaurantWriterStoresThem()
    {
        await using var server = await Production();
        if (server == null) return;
        site.Server = server.ConnectionString;
        site.User = "tagger";
        Assert.Equal(0, site.Og("tags", "add", "--production", "--kind", "restaurant", "--item", "pasta-corner", "--tag", "Date Night", "--confirm").Exit);

        site.User = "reader";
        var path = site.File("production.json");
        var exported = site.Og("restaurants", "export", "--production", "--output", path);
        Assert.True(exported.Exit == 0, exported.Error);
        var document = System.Text.Json.Nodes.JsonNode.Parse(File.ReadAllText(path))!.AsObject();
        var entry = document["restaurants"]!.AsArray().Single()!.AsObject();
        Assert.Equal(["Date Night"], [.. entry["tags"]!.AsArray().Select(x => (string)x!)]);
        entry["tags"] = new System.Text.Json.Nodes.JsonArray("Patio");
        File.WriteAllText(path, document.ToJsonString());
        Assert.Equal(3, site.Og("restaurants", "update", "--production", "--input", path, "--confirm").Exit);
        Assert.Equal(["Date Night"], await Stored(server, "restaurant"));

        site.User = "keeper";
        var saved = site.Og("restaurants", "update", "--production", "--input", path, "--confirm");
        Assert.True(saved.Exit == 0, saved.Error);
        Assert.Equal(["Patio"], await Stored(server, "restaurant"));
    }
}
