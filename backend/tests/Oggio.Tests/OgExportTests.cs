// Acceptance Test
// Traces to: L2-255
// Description: Export every stored listing from one consistent view, only transfer fields, without disturbing existing files.
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Oggio.Domain;
using Oggio.Infrastructure;
using Oggio.Infrastructure.Transfer;
namespace Oggio.Tests;

public sealed class OgExportTests : IDisposable
{
    private readonly TransferSite site = new();
    public void Dispose() => site.Dispose();
    private static DateTimeOffset Now => TransferSite.Now;
    private const string One = "https://one.example.org/calendar";
    private const string Two = "https://two.example.org/calendar";

    private async Task Seed(Func<FamilyDb, Task> seed)
    {
        await using var db = site.Db();
        await seed(db);
        await db.SaveChangesAsync();
    }

    private JsonElement[] Export(out string text)
    {
        var path = site.File("events.json");
        var result = site.Og("events", "export", "--local", "--output", path);
        Assert.Equal((0, true), (result.Exit, File.Exists(path)));
        text = File.ReadAllText(path);
        var valid = site.Og("events", "validate", "--input", path);
        Assert.Equal((0, ""), (valid.Exit, valid.Error));
        return JsonDocument.Parse(text).RootElement.GetProperty("feeds").EnumerateArray().ToArray();
    }

    private static string[] Titles(JsonElement feed) =>
        feed.GetProperty("Listings").EnumerateArray().Select(x => x.GetProperty("Title").GetString()!).ToArray();

    [Fact]
    public async Task L2_255_1_EveryStoredListingIsExportedBeforeCatalogueFiltering()
    {
        await Seed(db =>
        {
            db.Add(TransferSite.Row(One, new(One, Now.AddDays(-40), null, null,
                [TransferSite.Listing("Expired", Now.AddDays(-39)), TransferSite.Listing("Unverified"), TransferSite.Listing("Shared")])));
            db.Add(TransferSite.Row(Two, new(Two, Now.AddHours(-1), null, null, [TransferSite.Listing("Shared")])));
            // A first failed fetch leaves a marker with no listings.
            db.Add(new FeedRow { Id = "https://failed.example.org/calendar", Data = "null" });
            db.Add(new TransferSourceRow { Id = One, Url = One, Format = "ical", Revision = Guid.NewGuid() });
            return Task.CompletedTask;
        });

        var feeds = Export(out _);
        Assert.Equal([One, Two], feeds.Select(f => f.GetProperty("Source").GetString()));
        Assert.Equal(["Expired", "Unverified", "Shared"], Titles(feeds[0]));
        Assert.Equal(["Shared"], Titles(feeds[1]));
        Assert.Equal("ical", feeds[0].GetProperty("Format").GetString());
        Assert.Equal(JsonValueKind.Null, feeds[1].GetProperty("Format").ValueKind);
        Assert.Equal(Now.AddDays(-40), feeds[0].GetProperty("CheckedAt").GetDateTimeOffset());
    }

    [Fact]
    public async Task L2_255_1_AnAddressAlreadyReplacedIsNotRevived()
    {
        const string current = "https://moved.example.org/c?v=2", former = "https://moved.example.org/c?v=1";
        const string pending = "https://pending.example.org/c?v=2", waiting = "https://pending.example.org/c?v=1";
        await Seed(db =>
        {
            db.Add(TransferSite.Approved(current, formerly: former));
            db.Add(TransferSite.Approved(pending, formerly: waiting));
            db.Add(TransferSite.Row(current, new(current, Now.AddHours(-1), null, null, [TransferSite.Listing("Kept")])));
            db.Add(TransferSite.Row(former, new(former, Now.AddHours(-30), null, null,
                    [TransferSite.Listing("Kept"), TransferSite.Listing("Retired by the publisher")]),
                new ImportedBlock(former, Now.AddHours(-2), null, [TransferSite.Listing("Imported")])));
            // Nothing has been fetched from this new address yet, so the former snapshot is still current.
            db.Add(TransferSite.Row(waiting, new(waiting, Now.AddHours(-1), null, null, [TransferSite.Listing("Waiting")])));
            return Task.CompletedTask;
        });

        var titles = Export(out _).SelectMany(Titles).Order();
        Assert.Equal(["Imported", "Kept", "Waiting"], titles);
        var preview = site.Og("events", "import", "--local", "--input", site.File("events.json"), "--dry-run", "--json");
        using var summary = JsonDocument.Parse(preview.Out);
        var counts = summary.RootElement.GetProperty("counts");
        Assert.Equal(0, counts.GetProperty("proposed").GetProperty("added").GetInt64());
        Assert.Equal(0, counts.GetProperty("older").GetInt64());
    }

    [Fact]
    public async Task L2_255_1_ImportedFactsReplaceTheirPublisherCopyAndKeepTheirOwnAge()
    {
        var newer = TransferSite.Listing("Changed", price: 5);
        await Seed(db =>
        {
            db.Add(TransferSite.Row(One, new(One, Now.AddHours(-30), null, null,
                    [TransferSite.Listing("Changed"), TransferSite.Listing("Kept")]),
                new ImportedBlock(One, Now.AddHours(-2), null, [newer]),
                new ImportedBlock(One, Now.AddHours(-49), Now.AddHours(-50), [TransferSite.Listing("Old import")])));
            return Task.CompletedTask;
        });

        var feeds = Export(out _);
        Assert.Equal(3, feeds.Length);
        var byAge = feeds.ToDictionary(f => f.GetProperty("CheckedAt").GetDateTimeOffset());
        Assert.Equal(["Kept"], Titles(byAge[Now.AddHours(-30)]));
        Assert.Equal(5, byAge[Now.AddHours(-2)].GetProperty("Listings")[0].GetProperty("Price").GetDecimal());
        Assert.Equal(Now.AddHours(-50), byAge[Now.AddHours(-49)].GetProperty("GeneratedAt").GetDateTimeOffset());
    }

    [Fact]
    public async Task L2_255_1_LinkedCalendarPageEvidenceTravelsWithItsListing()
    {
        var checkedAt = Now.AddHours(-3);
        await Seed(db =>
        {
            var details = new DetailChecks(new() { ["/events/walks"] = checkedAt.AddMinutes(-5) }, 0, 0)
            {
                Validators = new() { ["/events/walks"] = new("id", "tag", null) { AudienceUntil = Now.AddDays(2) } }
            };
            db.Add(TransferSite.Row(One, new FeedSnapshot(One, checkedAt, null, null, [TransferSite.Listing("Walk")]) { Details = details }));
            return Task.CompletedTask;
        });

        var listing = Export(out var text)[0].GetProperty("Listings")[0];
        Assert.Equal(checkedAt.AddMinutes(-5), listing.GetProperty("DetailCheckedAt").GetDateTimeOffset());
        Assert.Equal(Now.AddDays(2), listing.GetProperty("AudienceUntil").GetDateTimeOffset());
        Assert.DoesNotContain("tag", text);
    }

    [Fact]
    public async Task L2_255_3_OnlyTransferFieldsLeaveTheDatabase()
    {
        await Seed(db =>
        {
            var row = TransferSite.Row(One, new FeedSnapshot(One, Now, "SECRET-tag", Now, [TransferSite.Listing("Walk")])
                { Mapping = "SECRET-mapping" });
            row.Health = """{"Note":"SECRET-health"}""";
            db.Add(row);
            db.Add(new FamilyRow { Id = "family", Data = "SECRET-family", Version = Guid.NewGuid() });
            db.Add(new AdminDocument { Id = "secret", Data = "SECRET-admin" });
            return Task.CompletedTask;
        });

        Export(out var text);
        Assert.DoesNotContain("SECRET", text);
        Assert.Equal(["schemaVersion", "feeds"], JsonDocument.Parse(text).RootElement.EnumerateObject().Select(p => p.Name));
    }

    [Fact]
    public void L2_255_2_AnEmptyDatabaseMakesAValidFileWithNoEvents()
    {
        Assert.Empty(Export(out var text));
        Assert.Equal("""{"schemaVersion":1,"feeds":[]}""", text);
    }

    private void AssertNothingWritten(int exit, string path, string? expected = null)
    {
        Assert.Equal(4, exit);
        Assert.Equal(expected, File.Exists(path) ? File.ReadAllText(path) : null);
        Assert.Empty(Directory.GetFiles(site.Folder, "*.tmp"));
    }

    [Fact]
    public void L2_255_2_AnExistingFileIsNeverReplaced()
    {
        var path = site.File("events.json");
        File.WriteAllText(path, "mine");
        AssertNothingWritten(site.Og("events", "export", "--local", "--output", path).Exit, path, "mine");
    }

    [Fact]
    public async Task L2_255_2_AnUnreadableSnapshotStopsTheExportAndNamesNoContent()
    {
        await Seed(db =>
        {
            db.Add(new FeedRow { Id = One, Data = "{SECRET" });
            return Task.CompletedTask;
        });
        var path = site.File("events.json");
        var result = site.Og("events", "export", "--local", "--output", path);
        AssertNothingWritten(result.Exit, path);
        Assert.Contains("unreadable", result.Error);
        Assert.DoesNotContain("SECRET", result.Error);
    }

    [Fact]
    public async Task L2_255_2_AnInterruptedOrCancelledWriteLeavesNoFile()
    {
        await Seed(db =>
        {
            db.Add(TransferSite.Row(One, new(One, Now, null, null, [TransferSite.Listing("Walk")])));
            db.Add(TransferSite.Row(Two, new(Two, Now, null, null, [TransferSite.Listing("Swim")])));
            return Task.CompletedTask;
        });
        var path = site.File("events.json");
        var feeds = 0;
        site.Fault = point =>
        {
            if (point == "export.feed" && ++feeds == 2) throw new IOException("Disk full.");
        };
        AssertNothingWritten(site.Og("events", "export", "--local", "--output", path).Exit, path);

        using var cancel = new CancellationTokenSource();
        site.Cancel = cancel.Token;
        site.Fault = point =>
        {
            if (point == "export.feed") cancel.Cancel();
        };
        AssertNothingWritten(site.Og("events", "export", "--local", "--output", path).Exit, path);
    }

    [Fact]
    public async Task L2_255_1_AFileCreatedWhileExportingIsKept()
    {
        await Seed(db =>
        {
            db.Add(TransferSite.Row(One, new(One, Now, null, null, [])));
            return Task.CompletedTask;
        });
        var path = site.File("events.json");
        site.Fault = point =>
        {
            if (point == "export.feed") File.WriteAllText(path, "theirs");
        };
        AssertNothingWritten(site.Og("events", "export", "--local", "--output", path).Exit, path, "theirs");
    }

    [Fact]
    public async Task L2_255_1_TheSummaryCountsWhatWasPublished()
    {
        await Seed(db =>
        {
            db.Add(TransferSite.Row(One, new(One, Now, null, null, [TransferSite.Listing("Walk"), TransferSite.Listing("Swim")])));
            return Task.CompletedTask;
        });
        var result = site.Og("events", "export", "--local", "--output", site.File("events.json"), "--json");
        using var summary = JsonDocument.Parse(result.Out);
        Assert.Equal("export", summary.RootElement.GetProperty("operation").GetString());
        Assert.Equal("local", summary.RootElement.GetProperty("target").GetString());
        Assert.Equal(2, summary.RootElement.GetProperty("counts").GetProperty("written").GetInt64());
    }

    // GitHub Actions supplies a disposable SQL Server.
    [Fact]
    public async Task L2_255_1_ProductionExportsThroughTheViewsFromOneSnapshot()
    {
        if (Environment.GetEnvironmentVariable("OGGIO_TEST_SQL") is not { Length: > 0 }) return;
        await using var server = await TestSqlServer.Create();
        await server.Execute(File.ReadAllText(TestSqlServer.Repository("infra/transfer-roles.sql")));
        await using (var db = server.Db())
        {
            db.Add(TransferSite.Row(One, new(One, Now, null, null, [TransferSite.Listing("Walk")])));
            db.Add(new TransferSourceRow { Id = One, Url = One, Format = "ical", Revision = Guid.NewGuid() });
            await db.SaveChangesAsync();
        }
        site.Server = server.ConnectionString;
        var path = site.File("production.json");
        var result = site.Og("events", "export", "--production", "--output", path);
        Assert.Equal(0, result.Exit);
        var feed = JsonDocument.Parse(File.ReadAllText(path)).RootElement.GetProperty("feeds")[0];
        Assert.Equal("ical", feed.GetProperty("Format").GetString());
        Assert.Equal(["Walk"], Titles(feed));
    }
}
