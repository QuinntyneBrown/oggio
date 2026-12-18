// Acceptance Test
// Traces to: L2-370, L2-371, L2-372
// Description: In production og creates and removes events and changes collection events only with the roles that
// each step needs, through the procedures of event imports, event images and collection edits.
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.EntityFrameworkCore;
using Oggio.Application.Collections;
using Oggio.Domain;
using Oggio.Infrastructure;
using Oggio.Infrastructure.Discovery;
using Oggio.Infrastructure.Transfer;
using SkiaSharp;
namespace Oggio.Tests;

public sealed class OgEventCommandsProductionTests : IDisposable
{
    private readonly TransferSite site = new();
    public void Dispose() => site.Dispose();

    private static readonly Guid WinterId = Guid.Parse("6f0d3c1e-2a4b-4c5d-8e9f-0a1b2c3d4e5f");
    private static JsonObject Skate() => EventFile.Listing("Pop-up skate");
    private static string SkateId => Verification.EventId(JsonSerializer.Deserialize<Listing>(Skate().ToJsonString())!);

    // GitHub Actions supplies a disposable SQL Server.
    private static async Task<TestSqlServer?> Production()
    {
        if (Environment.GetEnvironmentVariable("OGGIO_TEST_SQL") is not { Length: > 0 }) return null;
        var server = await TestSqlServer.Create();
        await server.Execute(File.ReadAllText(TestSqlServer.Repository("infra/transfer-roles.sql")));
        await server.Execute("CREATE USER reader WITHOUT LOGIN; ALTER ROLE oggio_transfer_reader ADD MEMBER reader;" +
            "CREATE USER writer WITHOUT LOGIN; ALTER ROLE oggio_transfer_writer ADD MEMBER writer;" +
            "CREATE USER pictures WITHOUT LOGIN; ALTER ROLE oggio_image_writer ADD MEMBER pictures;" +
            "CREATE USER curator WITHOUT LOGIN; ALTER ROLE oggio_collection_writer ADD MEMBER curator;" +
            "CREATE USER everything WITHOUT LOGIN; ALTER ROLE oggio_transfer_writer ADD MEMBER everything;" +
            "ALTER ROLE oggio_image_writer ADD MEMBER everything; ALTER ROLE oggio_collection_writer ADD MEMBER everything;");
        await using var db = server.Db();
        await TransferPolicy.Sync(db, new([]), [], default);
        var draft = new CollectionDraft("Winter weekends", "Warm ideas for cold days", "Indoor play and skating.", "winter-weekends",
            null, new("picked", [SkateId]), []);
        var book = new CollectionBook
        {
            Collections = [new(WinterId, draft) { Version = 4, History = [new("created it", "Ada", TransferSite.Now)] }]
        };
        book.Slugs["winter-weekends"] = WinterId;
        db.AdminDocuments.Add(new() { Id = "collections", Data = JsonSerializer.Serialize(book), Version = Guid.NewGuid() });
        await db.SaveChangesAsync();
        return server;
    }

    private string Input() => site.Write("event.json", Skate());

    private string Picture()
    {
        var path = site.File("poster.jpg");
        using var bitmap = new SKBitmap(1800, 1000);
        bitmap.Erase(new SKColor(90, 120, 160));
        using var data = bitmap.Encode(SKEncodedImageFormat.Jpeg, 85);
        File.WriteAllBytes(path, data.ToArray());
        return path;
    }

    private static async Task<string?> Imported(TestSqlServer server)
    {
        await using var db = server.Db();
        return (await db.Feeds.SingleOrDefaultAsync(feed => feed.Id == FeedStore.Id(Verification.AdminSource)))?.Imported;
    }

    private static async Task<StoredCollection> Collection(TestSqlServer server)
    {
        await using var db = server.Db();
        return JsonSerializer.Deserialize<CollectionBook>((await db.AdminDocuments.SingleAsync(d => d.Id == "collections")).Data)!.Collections.Single();
    }

    [Fact]
    public async Task L2_370_6_OnlyTheTransferWriterCreatesAnEvent()
    {
        await using var server = await Production();
        if (server == null) return;
        site.Server = server.ConnectionString;
        foreach (var role in new[] { "reader", "pictures", "curator" })
        {
            site.User = role;
            Assert.Equal(3, site.Og("events", "create", "--production", "--input", Input(), "--confirm").Exit);
        }
        Assert.Null(await Imported(server));
        site.User = "writer";
        Assert.Equal(3, site.Og("events", "create", "--production", "--input", Input()).Exit);
        var created = site.Og("events", "create", "--production", "--input", Input(), "--confirm");
        Assert.True(created.Exit == 0, created.Error);
        Assert.Contains("Pop-up skate", await Imported(server) ?? "");
    }

    [Fact]
    public async Task L2_370_6_APictureNeedsTheImageWriterAsWellAndRefusalChangesNothing()
    {
        await using var server = await Production();
        if (server == null) return;
        site.Server = server.ConnectionString;
        site.User = "writer";
        var refused = site.Og("events", "create", "--production", "--input", Input(), "--image-file", Picture(), "--alt", "Skaters", "--confirm");
        Assert.Equal(3, refused.Exit);
        Assert.Null(await Imported(server));
        site.User = "everything";
        var created = site.Og("events", "create", "--production", "--input", Input(), "--image-file", Picture(), "--alt", "Skaters", "--confirm");
        Assert.True(created.Exit == 0, created.Error);
        await using var db = server.Db();
        Assert.Equal(1, await db.AdminPhotos.CountAsync());
    }

    [Fact]
    public async Task L2_371_5_RemovingAnEventNeedsTheTransferAndCollectionWriters()
    {
        await using var server = await Production();
        if (server == null) return;
        site.Server = server.ConnectionString;
        site.User = "writer";
        Assert.Equal(0, site.Og("events", "create", "--production", "--input", Input(), "--confirm").Exit);
        foreach (var role in new[] { "writer", "curator", "pictures" })
        {
            site.User = role;
            Assert.Equal(3, site.Og("events", "remove", "--production", "--event", SkateId, "--confirm").Exit);
        }
        Assert.Contains("Pop-up skate", await Imported(server) ?? "");
        Assert.Equal(4, (await Collection(server)).Version);

        site.User = "everything";
        var removed = site.Og("events", "remove", "--production", "--event", SkateId, "--confirm");
        Assert.True(removed.Exit == 0, removed.Error);
        Assert.DoesNotContain("Pop-up skate", await Imported(server) ?? "");
        var saved = await Collection(server);
        Assert.Empty(saved.Draft.Events.EventIds);
        Assert.Equal(5, saved.Version);
    }

    [Fact]
    public async Task L2_372_6_OnlyTheCollectionWriterChangesACollectionsEvents()
    {
        await using var server = await Production();
        if (server == null) return;
        site.Server = server.ConnectionString;
        foreach (var role in new[] { "reader", "writer", "pictures" })
        {
            site.User = role;
            Assert.Equal(3, site.Og("collections", "events", "remove", "--production", "--collection", "winter-weekends",
                "--event", SkateId, "--confirm").Exit);
        }
        Assert.Equal(4, (await Collection(server)).Version);
        site.User = "curator";
        Assert.Equal(3, site.Og("collections", "events", "remove", "--production", "--collection", "winter-weekends", "--event", SkateId).Exit);
        var removed = site.Og("collections", "events", "remove", "--production", "--collection", "winter-weekends", "--event", SkateId, "--confirm");
        Assert.True(removed.Exit == 0, removed.Error);
        var saved = await Collection(server);
        Assert.Empty(saved.Draft.Events.EventIds);
        Assert.Equal(("changed the events", "og"), (saved.History[^1].Summary, saved.History[^1].Actor));
    }
}
