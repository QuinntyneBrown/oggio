// Acceptance Test
// Traces to: L2-256, L2-257, L2-259, L2-260, L2-261, L2-262, L2-293, L2-304
// Description: Apply an import to one database in a single transaction, and recover when it cannot complete.
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.EntityFrameworkCore;
using Oggio.Domain;
using Oggio.Infrastructure;
using Oggio.Infrastructure.Transfer;
namespace Oggio.Tests;

public sealed class OgImportTests : IDisposable
{
    private readonly TransferSite site = new();
    // L2-304
    [Fact]
    public async Task DetailsRoundTripWithoutHistoryOrOverwritingStaffEdits()
    {
        await Destination();
        var id = Verification.EventId(Walk());
        await using var db = site.Db();
        db.EventDetails.Add(new() { EventId = id, Key = "about", Value = "\"Bring boots\"", History = "private editor" });
        await db.SaveChangesAsync();
        var path = site.File("details.json");
        Assert.Equal(0, site.Og("events", "export", "--local", "--output", path).Exit);
        Assert.DoesNotContain("private editor", File.ReadAllText(path));
        using var empty = new TransferSite();
        await empty.Seed(TransferSite.Approved(One));
        Assert.Equal(0, empty.Og("events", "import", "--local", "--input", path).Exit);
        await using var target = empty.Db();
        var row = await target.EventDetails.SingleAsync();
        Assert.Equal("\"Bring boots\"", row.Value);
        row.Value = "\"Warm coat\"";
        await target.SaveChangesAsync();
        Assert.Equal(0, empty.Og("events", "import", "--local", "--input", path).Exit);
        await target.Entry(row).ReloadAsync();
        Assert.Equal("\"Warm coat\"", row.Value);
    }
    [Fact]
    public async Task ImportKeepsTheDestinationAddressAndEditsAfterACorrection()
    {
        var corrected = Walk() with { OriginalOccurrence = new("Winter hikes", Walk().Start, Walk().Venue) };
        await site.Seed(TransferSite.Approved(One), TransferSite.Row(One, new(One, Ten, null, null, [corrected])));
        await using var db = site.Db();
        db.EventDetails.Add(new() { EventId = Verification.EventId(corrected), Key = "about", Value = "\"Bring boots\"" });
        await db.SaveChangesAsync();
        var feed = Feed(Eleven, One, Walk(5));
        feed["Listings"]![0]!["Details"] = new JsonObject { ["summary"] = "Morning walk" };
        Assert.Equal(0, Import(EventFile.Document(feed)).Exit);
        var applied = Assert.Single(EffectiveFeed.Imported(Assert.Single(await Rows()))!);
        Assert.Equal(Verification.EventId(corrected), Verification.EventId(Assert.Single(applied.Listings)));
        Assert.Equal(2, await db.EventDetails.CountAsync(x => x.EventId == Verification.EventId(corrected)));
    }

    public void Dispose() => site.Dispose();
    private static DateTimeOffset Now => TransferSite.Now;
    private static readonly DateTimeOffset Ten = Now.AddHours(-2), Eleven = Now.AddHours(-1);
    private const string One = "https://one.example.org/events";
    private const string Two = "https://two.example.org/events";

    private static Listing Walk(decimal price = 0, string title = "Winter walks") => TransferSite.Listing(title, price: price);
    private static JsonObject Feed(DateTimeOffset checkedAt, string source, params Listing[] listings) =>
        OgPreviewTests.Feed(checkedAt, source, listings);

    private Task Destination() => site.Seed(TransferSite.Approved(One), TransferSite.Approved(Two),
        TransferSite.Row(One, new(One, Ten, null, null, [Walk(), Walk(title: "Kept")])));

    private (int Exit, JsonElement Summary, string Error) Import(JsonObject document, params string[] flags)
    {
        var path = site.Write($"{Guid.NewGuid():N}.json", document);
        return ImportFile(path, flags.Length == 0 ? ["--local"] : flags);
    }

    private (int Exit, JsonElement Summary, string Error) ImportFile(string path, params string[] flags)
    {
        var result = site.Og(["events", "import", .. flags, "--input", path, "--json"]);
        return (result.Exit, JsonDocument.Parse(result.Out).RootElement, result.Error);
    }

    private static (long, long) Counts(JsonElement summary, string name)
    {
        var counts = summary.GetProperty("counts").GetProperty(name);
        return (counts.GetProperty("added").GetInt64(), counts.GetProperty("updated").GetInt64());
    }

    private async Task<FeedRow[]> Rows()
    {
        await using var db = site.Db();
        return await db.Feeds.AsNoTracking().OrderBy(r => r.Id).ToArrayAsync();
    }

    private async Task<string> Stored() => JsonSerializer.Serialize(await Rows());

    private Listing[] Exported()
    {
        var path = site.File($"{Guid.NewGuid():N}.json");
        Assert.Equal(0, site.Og("events", "export", "--local", "--output", path).Exit);
        return JsonDocument.Parse(File.ReadAllText(path)).RootElement.GetProperty("feeds").EnumerateArray()
            .SelectMany(f => f.GetProperty("Listings").EnumerateArray()).Select(x => x.Deserialize<Listing>()!).ToArray();
    }

    private static JsonObject Changes() => EventFile.Document(
        Feed(Eleven, One, Walk(5)), Feed(Eleven, Two, Walk(title: "Swim")));

    [Fact]
    public async Task L2_257_1_AnImportAppliesAcceptedChangesAndKeepsEverythingElse()
    {
        await Destination();
        var before = (await Rows()).Single();
        var preview = Import(Changes(), "--local", "--dry-run");
        var applied = Import(Changes());

        Assert.Equal((0, "completed"), (applied.Exit, applied.Summary.GetProperty("outcome").GetString()));
        Assert.Equal((1L, 1L), Counts(applied.Summary, "committed"));
        Assert.Equal(Counts(preview.Summary, "proposed"), Counts(applied.Summary, "proposed"));
        Assert.Equal((0L, 0L), Counts(preview.Summary, "committed"));
        var rows = await Rows();
        Assert.Equal([One, Two], rows.Select(r => r.Id));
        // The publisher's snapshot is untouched. The import sits beside it with its own age.
        Assert.Equal(before.Data, rows[0].Data);
        Assert.NotEqual(before.Revision, rows[0].Revision);
        Assert.Equal(("null", (DateTimeOffset?)null), (rows[1].Data, rows[1].CheckedAt));
        Assert.Equal(["Kept", "Swim", "Winter walks"], Exported().Select(x => x.Title).Order());
        Assert.Equal(5, Exported().Single(x => x.Title == "Winter walks").Price);
    }

    [Fact]
    public async Task L2_259_3_RepeatingAnImportChangesNothing()
    {
        await Destination();
        Assert.Equal(0, Import(Changes()).Exit);
        var stored = await Stored();
        var again = Import(Changes());
        Assert.Equal(0, again.Exit);
        Assert.Equal((0L, 0L), Counts(again.Summary, "committed"));
        Assert.Equal(stored, await Stored());
    }

    [Fact]
    public async Task L2_257_2_EmptyAndExcludedInputCreatesNoSnapshotAndDeletesNothing()
    {
        await Destination();
        var stored = await Stored();
        Assert.Equal(0, Import(EventFile.Document()).Exit);
        var excluded = Import(EventFile.Document(Feed(Ten, "https://unknown.example.org/c", Walk())));
        Assert.Equal((5, "completedWithExclusions"), (excluded.Exit, excluded.Summary.GetProperty("outcome").GetString()));
        Assert.Equal(0, Import(EventFile.Document(Feed(Ten, Two))).Exit);
        Assert.Equal(stored, await Stored());
    }

    [Fact]
    public async Task L2_262_1_AConflictCommitsNothing()
    {
        await Destination();
        var stored = await Stored();
        var result = Import(EventFile.Document(Feed(Eleven, Two, Walk()), Feed(Eleven, One, Walk(5), Walk(6))));
        Assert.Equal(2, result.Exit);
        Assert.Equal((0L, 0L), Counts(result.Summary, "committed"));
        Assert.Equal(stored, await Stored());
    }

    public static TheoryData<string> Interference => ["refresh", "insert", "revoke"];

    private void Interfere(string kind)
    {
        using var db = site.Db();
        if (kind == "refresh") db.Feeds.Single(r => r.Id == One).Revision = Guid.NewGuid();
        if (kind == "insert") db.Add(TransferSite.Row(Two, new(Two, Now, null, null, [])));
        if (kind == "revoke")
        {
            var source = db.TransferSources.Single(s => s.Url == Two);
            (source.Approved, source.Revision) = (false, Guid.NewGuid());
        }
        db.SaveChanges();
    }

    [Theory]
    [MemberData(nameof(Interference))]
    public async Task L2_262_2_AChangeAfterComparisonCancelsTheWholeImport(string kind)
    {
        await Destination();
        var concurrent = "";
        site.Fault = point =>
        {
            if (point != "import.compared") return;
            Interfere(kind);
            concurrent = Stored().GetAwaiter().GetResult();
        };
        var result = Import(Changes());
        Assert.Equal((4, "failed"), (result.Exit, result.Summary.GetProperty("outcome").GetString()));
        Assert.Equal((0L, 0L), Counts(result.Summary, "committed"));
        Assert.Contains("changed", result.Error);
        // The concurrent write survives and nothing from the file is there.
        Assert.Equal(concurrent, await Stored());
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task L2_262_2_CancellationOrStorageFailureAfterTheFirstWriteRollsBack(bool cancelled)
    {
        await Destination();
        var stored = await Stored();
        using var cancel = new CancellationTokenSource();
        site.Cancel = cancel.Token;
        site.Fault = point =>
        {
            if (point != "import.write") return;
            if (cancelled) cancel.Cancel();
            else throw new IOException("Disk full.");
        };
        var result = Import(Changes());
        Assert.Equal(4, result.Exit);
        Assert.Equal((0L, 0L), Counts(result.Summary, "committed"));
        Assert.Equal(stored, await Stored());

        // A retry compares again and applies the changes.
        (site.Fault, site.Cancel) = (null, default);
        Assert.Equal((1L, 1L), Counts(Import(Changes()).Summary, "committed"));
    }

    [Fact]
    public async Task L2_262_3_ALostAcknowledgementIsUnknownAndTheSuggestedPreviewSettlesIt()
    {
        await Destination();
        site.Fault = point =>
        {
            if (point == "import.committed") throw new IOException("Connection lost.");
        };
        var path = site.Write("it's events.json", Changes());
        var result = ImportFile(path, "--local");
        Assert.Equal((4, "unknown"), (result.Exit, result.Summary.GetProperty("outcome").GetString()));
        var committed = result.Summary.GetProperty("counts").GetProperty("committed");
        Assert.Equal(JsonValueKind.Null, committed.GetProperty("added").ValueKind);
        Assert.Equal(JsonValueKind.Null, committed.GetProperty("updated").ValueKind);
        var quoted = OperatingSystem.IsWindows() ? path.Replace("'", "''") : path.Replace("'", "'\\''");
        Assert.Contains($"og events import --local --input '{quoted}' --dry-run", result.Error);

        site.Fault = null;
        var retry = ImportFile(path, "--local", "--dry-run");
        Assert.Equal((0L, 0L), Counts(retry.Summary, "proposed"));
        Assert.Equal(2, retry.Summary.GetProperty("counts").GetProperty("unchanged").GetInt64());
    }

    [Fact]
    public async Task L2_261_3_ImportsStoredUnderAFormerAddressMoveToTheCurrentOne()
    {
        const string current = "https://moved.example.org/c?v=2", former = "https://moved.example.org/c?v=1";
        await site.Seed(TransferSite.Approved(current, formerly: former),
            TransferSite.Row(former, null, new ImportedBlock(former, Ten, null, [Walk()])) );
        await using (var db = site.Db())
        {
            db.Feeds.Single().Data = "null";
            await db.SaveChangesAsync();
        }
        Assert.Equal(0, Import(EventFile.Document(Feed(Eleven, former, Walk(5)))).Exit);
        var rows = await Rows();
        Assert.Null(rows.Single(r => r.Id == former).Imported);
        Assert.Equal(current, Assert.Single(JsonSerializer.Deserialize<ImportedBlock[]>(rows.Single(r => r.Id == current).Imported!)!).Source);
        Assert.Equal(5, Assert.Single(Exported()).Price);
    }

    private static string[] Facts(string path) =>
        JsonDocument.Parse(File.ReadAllText(path)).RootElement.GetProperty("feeds").EnumerateArray()
            .SelectMany(feed => feed.GetProperty("Listings").EnumerateArray().Select(item =>
                $"{feed.GetProperty("Source").GetString()} {feed.GetProperty("CheckedAt").GetDateTimeOffset():O} " +
                ListingFacts.Of(item.Deserialize<Listing>()!, null)))
            .Order(StringComparer.Ordinal).ToArray();

    private async Task Full()
    {
        var verified = Walk(title: "Verified") with { VerifiedAt = Ten.AddDays(-1) };
        await site.Seed(TransferSite.Approved(One), TransferSite.Approved(Two),
            TransferSite.Row(One, new(One, Ten, null, Ten.AddHours(-1), [Walk(5), verified])),
            TransferSite.Row(Two, new(Two, Eleven, null, null, [Walk(title: "Swim")])));
    }

    [Fact]
    public async Task L2_256_3_AnExportImportedIntoAnEmptyDestinationExportsTheSameFacts()
    {
        await Full();
        var first = site.File("first.json");
        Assert.Equal(0, site.Og("events", "export", "--local", "--output", first).Exit);

        using var empty = new TransferSite();
        await empty.Seed(TransferSite.Approved(One), TransferSite.Approved(Two));
        Assert.Equal(0, empty.Og("events", "import", "--local", "--input", first).Exit);
        var second = empty.File("second.json");
        Assert.Equal(0, empty.Og("events", "export", "--local", "--output", second).Exit);

        Assert.Equal(3, Facts(first).Length);
        Assert.Equal(Facts(first), Facts(second));
    }

    // GitHub Actions supplies a disposable SQL Server.
    private static async Task<TestSqlServer?> Production()
    {
        if (Environment.GetEnvironmentVariable("OGGIO_TEST_SQL") is not { Length: > 0 }) return null;
        var server = await TestSqlServer.Create();
        await server.Execute(File.ReadAllText(TestSqlServer.Repository("infra/transfer-roles.sql")));
        await server.Execute("CREATE USER reader WITHOUT LOGIN; ALTER ROLE oggio_transfer_reader ADD MEMBER reader;" +
            "CREATE USER writer WITHOUT LOGIN; ALTER ROLE oggio_transfer_writer ADD MEMBER writer;");
        await using var db = server.Db();
        db.AddRange(TransferSite.Approved(One), TransferSite.Approved(Two));
        await db.SaveChangesAsync();
        return server;
    }

    [Fact]
    public async Task L2_257_1_EveryPairingOfLocalAndProductionTransfers()
    {
        await using var server = await Production();
        if (server == null) return;
        await Full();
        (site.Server, site.User) = (server.ConnectionString, "writer");
        string Path(string name) => site.File(name);
        int Move(string from, string to, string file) =>
            site.Og("events", "export", from, "--output", file).Exit +
            site.Og(["events", "import", to, "--input", file, .. to == "--production" ? new[] { "--confirm" } : []]).Exit;

        Assert.Equal(0, Move("--local", "--local", Path("local-local.json")));
        Assert.Equal(0, Move("--local", "--production", Path("local-production.json")));
        Assert.Equal(0, Move("--production", "--production", Path("production-production.json")));
        using var fresh = new TransferSite();
        await fresh.Seed(TransferSite.Approved(One), TransferSite.Approved(Two));
        Assert.Equal(0, fresh.Og("events", "import", "--local", "--input", Path("production-production.json")).Exit);
        Assert.Equal(0, fresh.Og("events", "export", "--local", "--output", Path("back.json")).Exit);
        Assert.Equal(Facts(Path("local-local.json")), Facts(Path("back.json")));
    }

    [Fact]
    public async Task L2_261_1_WritingProductionNeedsTheWriterRole()
    {
        await using var server = await Production();
        if (server == null) return;
        (site.Server, site.User) = (server.ConnectionString, "reader");
        var refused = Import(Changes(), "--production", "--confirm");
        Assert.Equal((3, "refused"), (refused.Exit, refused.Summary.GetProperty("outcome").GetString()));
        await using (var db = server.Db()) Assert.Empty(db.Feeds);

        site.User = "writer";
        var applied = Import(Changes(), "--production", "--confirm");
        Assert.Equal((0, (2L, 0L)), (applied.Exit, Counts(applied.Summary, "committed")));
        await using (var db = server.Db()) Assert.Equal(2, db.Feeds.Count());
    }

    [Fact]
    public async Task L2_262_2_AConcurrentProductionWriteCancelsTheImport()
    {
        await using var server = await Production();
        if (server == null) return;
        (site.Server, site.User) = (server.ConnectionString, "writer");
        site.Fault = point =>
        {
            if (point != "import.compared") return;
            using var db = server.Db();
            db.Add(TransferSite.Row(Two, new(Two, Now, null, null, [])));
            db.SaveChanges();
        };
        var result = Import(Changes(), "--production", "--confirm");
        Assert.Equal(4, result.Exit);
        await using var after = server.Db();
        Assert.Null(Assert.Single(after.Feeds).Imported);
    }
}
