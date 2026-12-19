// Acceptance Test
// Traces to: L2-401
// Description: In production og renames and deletes a tag everywhere only with the tag writer role, each through one
// procedure, and every replica learns of the change from the revision row.
using Microsoft.EntityFrameworkCore;
using Oggio.Domain;
using Oggio.Infrastructure;
namespace Oggio.Tests;

public sealed class OgTagRenameProductionTests : IDisposable
{
    private readonly TransferSite site = new();
    public void Dispose() => site.Dispose();

    private static ItemTagRow Row(string kind, string item, string label, long ticks) => new()
    {
        Kind = kind, ItemId = item, Key = TagRules.Key(label), Label = label, AddedBy = "ada@example.org", AddedTicks = ticks
    };

    // GitHub Actions supplies a disposable SQL Server.
    private static async Task<TestSqlServer?> Production()
    {
        if (Environment.GetEnvironmentVariable("OGGIO_TEST_SQL") is not { Length: > 0 }) return null;
        var server = await TestSqlServer.Create();
        await server.Execute(File.ReadAllText(TestSqlServer.Repository("infra/transfer-roles.sql")));
        await server.Execute("CREATE USER looker WITHOUT LOGIN; ALTER ROLE oggio_tag_reader ADD MEMBER looker;" +
            "CREATE USER tagger WITHOUT LOGIN; ALTER ROLE oggio_tag_writer ADD MEMBER tagger;");
        await using var db = server.Db();
        db.AddRange(Row("event", "walk", "Date night", 1), Row("restaurant", "pasta", "Date night", 2),
            Row("restaurant", "pasta", "Hidden gem", 3), Row("film", "1184918", "Hidden gem", 4), Row("event", "fair", "Expensive", 5),
            new TagStyleRow { Key = "date night", Colour = "rose", Meaning = "", UpdatedBy = "ada@example.org" },
            new TagStyleRow { Key = "expensive", Colour = "ink", Meaning = "", UpdatedBy = "ada@example.org" },
            new AdminDocument { Id = ItemTagStore.RevisionId, Data = "{}" });
        await db.SaveChangesAsync();
        return server;
    }

    private static async Task<string[]> Stored(TestSqlServer server, string kind, string item)
    {
        await using var db = server.Db();
        return [.. (await db.ItemTags.AsNoTracking().Where(x => x.Kind == kind && x.ItemId == item).ToListAsync()).OrderBy(x => x.AddedTicks).Select(x => x.Label)];
    }

    [Fact]
    public async Task L2_401_4_OnlyTheTagWriterRenamesAndDeletesATag()
    {
        await using var server = await Production();
        if (server == null) return;
        site.Server = server.ConnectionString;

        site.User = "looker";
        var refused = site.Og("tags", "rename", "--production", "--from", "Date night", "--to", "Date Night", "--confirm");
        Assert.Equal(3, refused.Exit);
        Assert.Contains("oggio_tag_writer", refused.Error);
        Assert.Equal(3, site.Og("tags", "delete", "--production", "--tag", "Expensive", "--confirm").Exit);
        Assert.Equal(["Date night"], await Stored(server, "event", "walk"));

        site.User = "tagger";
        Guid revision;
        await using (var db = server.Db()) revision = (await db.AdminDocuments.SingleAsync(x => x.Id == ItemTagStore.RevisionId)).Version;
        var renamed = site.Og("tags", "rename", "--production", "--from", "Date night", "--to", "Evening out", "--confirm");
        Assert.True(renamed.Exit == 0, renamed.Error);
        Assert.Contains("Renamed “Date night” to “Evening out” on 2 items.", renamed.Out);
        Assert.Equal(["Evening out", "Hidden gem"], await Stored(server, "restaurant", "pasta"));
        await using (var db = server.Db())
        {
            Assert.NotEqual(revision, (await db.AdminDocuments.SingleAsync(x => x.Id == ItemTagStore.RevisionId)).Version);
            Assert.Equal("rose", (await db.TagStyles.SingleAsync(x => x.Key == "evening out")).Colour);
        }

        var merged = site.Og("tags", "rename", "--production", "--from", "Hidden gem", "--to", "evening OUT", "--confirm");
        Assert.True(merged.Exit == 0, merged.Error);
        Assert.Contains("Merged “Hidden gem” into “Evening out” on 2 items.", merged.Out);
        Assert.Equal(["Evening out"], await Stored(server, "restaurant", "pasta"));
        Assert.Equal(["Evening out"], await Stored(server, "film", "1184918"));

        var deleted = site.Og("tags", "delete", "--production", "--tag", "expensive", "--confirm");
        Assert.True(deleted.Exit == 0, deleted.Error);
        Assert.Contains("Deleted “Expensive” from 1 item.", deleted.Out);
        Assert.Empty(await Stored(server, "event", "fair"));
        await using (var db = server.Db()) Assert.False(await db.TagStyles.AnyAsync(x => x.Key == "expensive"));
        Assert.Equal(2, site.Og("tags", "delete", "--production", "--tag", "expensive", "--confirm").Exit);
    }
}
