// Acceptance Test
// Traces to: L2-351
// Description: In production og adds pictures only as the image writer, through one view and two procedures.
using System.Text.Json;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Oggio.Domain;
using Oggio.Infrastructure;
using SkiaSharp;
namespace Oggio.Tests;

public sealed class OgImagesProductionTests : IDisposable
{
    private readonly TransferSite site = new();
    public void Dispose() => site.Dispose();

    private static readonly DateTimeOffset Now = TransferSite.Now;
    private const string Feed = "https://example.org/events.ics";
    private static readonly Listing Walk = TransferSite.Listing("Winter walks", Now.AddDays(3));

    // GitHub Actions supplies a disposable SQL Server.
    private static async Task<TestSqlServer?> Production()
    {
        if (Environment.GetEnvironmentVariable("OGGIO_TEST_SQL") is not { Length: > 0 }) return null;
        var server = await TestSqlServer.Create();
        await server.Execute(File.ReadAllText(TestSqlServer.Repository("infra/transfer-roles.sql")));
        await server.Execute("CREATE USER reader WITHOUT LOGIN; ALTER ROLE oggio_transfer_reader ADD MEMBER reader;" +
            "CREATE USER writer WITHOUT LOGIN; ALTER ROLE oggio_transfer_writer ADD MEMBER writer;" +
            "CREATE USER pictures WITHOUT LOGIN; ALTER ROLE oggio_image_writer ADD MEMBER pictures;");
        await using var db = server.Db();
        db.Add(TransferSite.Row(Feed, new(Feed, Now, null, null, [Walk])));
        await db.SaveChangesAsync();
        return server;
    }

    private string Picture()
    {
        using var bitmap = new SKBitmap(1800, 1000);
        bitmap.Erase(new SKColor(30, 120, 160));
        using var data = bitmap.Encode(SKEncodedImageFormat.Jpeg, 85);
        var path = site.File("walk.jpg");
        File.WriteAllBytes(path, data.ToArray());
        return path;
    }

    private (int Exit, string Out, string Error) Set(params string[] more) =>
        site.Og(["events", "images", "set", "--production", "--event", Verification.EventId(Walk), "--file", Picture(),
            "--alt", "A snowy trail", .. more]);

    [Fact]
    public async Task L2_350_1_OnlyTheImageWriterAddsPictures()
    {
        await using var server = await Production();
        if (server == null) return;
        site.Server = server.ConnectionString;
        foreach (var role in new[] { "reader", "writer" })
        {
            site.User = role;
            Assert.Equal(3, Set("--confirm").Exit);
        }
        site.User = "pictures";
        foreach (var run in new[] { "--dry-run", "--confirm" })
        {
            var result = Set(run);
            Assert.True(result.Exit == 0, result.Error);
        }
        await using var db = server.Db();
        var catalogue = JsonSerializer.Deserialize<Catalogue>((await db.AdminDocuments.SingleAsync(d => d.Id == "catalogue")).Data)!;
        Assert.Equal("A snowy trail", catalogue.Edits[Verification.EventId(Walk)].Cover!.Alt);
        Assert.Equal(1, await db.AdminPhotos.CountAsync());
    }

    [Fact]
    public async Task L2_350_2_TheImageWriterCannotReadOrChangeAnythingElse()
    {
        await using var server = await Production();
        if (server == null) return;
        await using var connection = new SqlConnection(server.ConnectionString);
        await connection.OpenAsync();
        await using (var impersonate = connection.CreateCommand())
        {
            impersonate.CommandText = "EXECUTE AS USER = 'pictures'";
            await impersonate.ExecuteNonQueryAsync();
        }
        foreach (var statement in new[]
        {
            "SELECT TOP 1 Data FROM dbo.AdminDocuments", "SELECT TOP 1 Id FROM dbo.AdminPhotos",
            "SELECT TOP 1 Id FROM dbo.Families", "DELETE FROM dbo.AdminPhotos",
            // The procedure refuses a catalogue that moves the Welcome pick.
            "DECLARE @v uniqueidentifier = (SELECT Version FROM dbo.ImageCatalogue); DECLARE @n int; " +
            "EXEC dbo.SaveEventImages '{\"DefaultId\":\"another\"}', @v, '11111111-1111-1111-1111-111111111111'"
        })
        {
            await using var command = connection.CreateCommand();
            command.CommandText = statement;
            if (statement.StartsWith("DECLARE", StringComparison.Ordinal))
                Assert.Equal(0, Convert.ToInt32(await command.ExecuteScalarAsync()));
            else
                Assert.Equal(229, (await Assert.ThrowsAsync<SqlException>(() => command.ExecuteNonQueryAsync())).Number);
        }
    }
}
