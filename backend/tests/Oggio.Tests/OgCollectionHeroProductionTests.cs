// Acceptance Test
// Traces to: L2-357
// Description: In production og generates a collection's hero only as the collection writer, through one view and
// two procedures that cannot publish, change an address or remove a collection.
using System.Net;
using System.Text;
using System.Text.Json;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Oggio.Application.Collections;
using Oggio.Infrastructure;
using SkiaSharp;
namespace Oggio.Tests;

public sealed class OgCollectionHeroProductionTests : IDisposable
{
    private readonly TransferSite site = new();
    public void Dispose() => site.Dispose();

    private static readonly Guid WinterId = Guid.Parse("6f0d3c1e-2a4b-4c5d-8e9f-0a1b2c3d4e5f");

    private static CollectionBook Book()
    {
        var draft = new CollectionDraft("Winter weekends", "Warm ideas for cold days", "Indoor play and skating.", "winter-weekends",
            null, new("picked", []), []);
        var book = new CollectionBook
        {
            Collections = [new(WinterId, draft) { Live = draft, PublishedAt = TransferSite.Now, History = [new("created it", "Ada", TransferSite.Now)] }]
        };
        book.Slugs["winter-weekends"] = WinterId;
        return book;
    }

    // GitHub Actions supplies a disposable SQL Server.
    private static async Task<TestSqlServer?> Production()
    {
        if (Environment.GetEnvironmentVariable("OGGIO_TEST_SQL") is not { Length: > 0 }) return null;
        var server = await TestSqlServer.Create();
        await server.Execute(File.ReadAllText(TestSqlServer.Repository("infra/transfer-roles.sql")));
        await server.Execute("CREATE USER reader WITHOUT LOGIN; ALTER ROLE oggio_transfer_reader ADD MEMBER reader;" +
            "CREATE USER writer WITHOUT LOGIN; ALTER ROLE oggio_transfer_writer ADD MEMBER writer;" +
            "CREATE USER pictures WITHOUT LOGIN; ALTER ROLE oggio_image_writer ADD MEMBER pictures;" +
            "CREATE USER curator WITHOUT LOGIN; ALTER ROLE oggio_collection_writer ADD MEMBER curator;");
        await using var db = server.Db();
        db.AdminDocuments.Add(new() { Id = "collections", Data = JsonSerializer.Serialize(Book()), Version = Guid.NewGuid() });
        await db.SaveChangesAsync();
        return server;
    }

    private static HttpResponseMessage Gemini()
    {
        using var bitmap = new SKBitmap(3168, 1344);
        bitmap.Erase(new SKColor(40, 110, 170));
        using var data = bitmap.Encode(SKEncodedImageFormat.Png, 90);
        return new(HttpStatusCode.OK)
        {
            Content = new StringContent(JsonSerializer.Serialize(new
            {
                candidates = new[] { new { content = new { parts = new object[]
                {
                    new { inlineData = new { mimeType = "image/png", data = Convert.ToBase64String(data.ToArray()) } },
                    new { text = "Children skating on a frozen pond" }
                } } } }
            }), Encoding.UTF8, "application/json")
        };
    }

    private (int Exit, string Out, string Error) Generate(string run) =>
        site.Og("collections", "hero", "generate", "--production", "--collection", "winter-weekends", run);

    [Fact]
    public async Task L2_357_11_OnlyTheCollectionWriterGeneratesAHero()
    {
        await using var server = await Production();
        if (server == null) return;
        site.Server = server.ConnectionString;
        site.GeminiKey = "key";
        site.Web = _ => Gemini();
        foreach (var role in new[] { "reader", "writer", "pictures" })
        {
            site.User = role;
            Assert.Equal(3, Generate("--dry-run").Exit);
        }
        Assert.Empty(site.Requests);
        site.User = "curator";
        foreach (var run in new[] { "--dry-run", "--confirm" })
        {
            var result = Generate(run);
            Assert.True(result.Exit == 0, result.Error);
        }
        await using var db = server.Db();
        var book = JsonSerializer.Deserialize<CollectionBook>((await db.AdminDocuments.SingleAsync(d => d.Id == "collections")).Data)!;
        var item = book.Collections.Single();
        Assert.Equal("Children skating on a frozen pond", item.Draft.Hero!.Alt);
        Assert.Null(item.Live!.Hero);
        Assert.Equal(1, await db.AdminPhotos.CountAsync());
    }

    [Fact]
    public async Task L2_357_11_TheCollectionWriterCannotReadOrChangeAnythingElse()
    {
        await using var server = await Production();
        if (server == null) return;
        await using var connection = new SqlConnection(server.ConnectionString);
        await connection.OpenAsync();
        await using (var impersonate = connection.CreateCommand())
        {
            impersonate.CommandText = "EXECUTE AS USER = 'curator'";
            await impersonate.ExecuteNonQueryAsync();
        }
        foreach (var statement in new[]
        {
            "SELECT TOP 1 Data FROM dbo.AdminDocuments", "SELECT TOP 1 Id FROM dbo.AdminPhotos",
            "SELECT TOP 1 Data FROM dbo.ImageCatalogue", "SELECT TOP 1 Id FROM dbo.Families", "DELETE FROM dbo.AdminPhotos",
            "EXEC dbo.SaveEventImages '{}', '11111111-1111-1111-1111-111111111111', '11111111-1111-1111-1111-111111111111'"
        })
        {
            await using var command = connection.CreateCommand();
            command.CommandText = statement;
            Assert.Equal(229, (await Assert.ThrowsAsync<SqlException>(() => command.ExecuteNonQueryAsync())).Number);
        }

        async Task<int> Save(Func<CollectionBook, CollectionBook> change)
        {
            await using var read = connection.CreateCommand();
            read.CommandText = "SELECT Data, Version FROM dbo.CollectionBook";
            string data;
            Guid version;
            await using (var reader = await read.ExecuteReaderAsync())
            {
                Assert.True(await reader.ReadAsync());
                (data, version) = (reader.GetString(0), reader.GetGuid(1));
            }
            await using var save = connection.CreateCommand();
            save.CommandText = "EXEC dbo.SaveCollectionHero @Data, @Expected, @Version";
            save.Parameters.AddWithValue("@Data", JsonSerializer.Serialize(change(JsonSerializer.Deserialize<CollectionBook>(data)!)));
            save.Parameters.AddWithValue("@Expected", version);
            save.Parameters.AddWithValue("@Version", Guid.NewGuid());
            return Convert.ToInt32(await save.ExecuteScalarAsync());
        }

        static StoredCollection With(CollectionBook book, Func<StoredCollection, StoredCollection> change) => change(book.Collections[0]);
        // The procedure refuses a publish, a moved address, a removed collection and a new one.
        Assert.Equal(0, await Save(book =>
        {
            book.Collections[0] = With(book, item => item with { Live = item.Live! with { Tagline = "warm ideas for cold days" } });
            return book;
        }));
        Assert.Equal(0, await Save(book =>
        {
            book.Slugs["summer"] = WinterId;
            return book;
        }));
        Assert.Equal(0, await Save(book => new CollectionBook { Slugs = book.Slugs }));
        Assert.Equal(0, await Save(book =>
        {
            book.Collections.Add(book.Collections[0] with { Id = Guid.NewGuid() });
            return book;
        }));
        Assert.Equal(0, await Save(book =>
        {
            book.Collections[0] = With(book, item => item with { GoesLiveAt = TransferSite.Now.AddDays(1) });
            return book;
        }));
        // A change to a draft is what it is for.
        Assert.Equal(1, await Save(book =>
        {
            book.Collections[0] = With(book, item => item with { Draft = item.Draft with { Hero = new("abc", "A pond", "middle") } });
            return book;
        }));
        // A copy read before that save no longer matches.
        await using var stale = connection.CreateCommand();
        stale.CommandText = "EXEC dbo.SaveCollectionHero '{}', '11111111-1111-1111-1111-111111111111', '22222222-2222-2222-2222-222222222222'";
        Assert.Equal(0, Convert.ToInt32(await stale.ExecuteScalarAsync()));

        await using var add = connection.CreateCommand();
        add.CommandText = "EXEC dbo.AddCollectionHero '33333333-3333-3333-3333-333333333333', 0x00, 'text/html'";
        Assert.Equal(50011, (await Assert.ThrowsAsync<SqlException>(() => add.ExecuteNonQueryAsync())).Number);
    }
}
