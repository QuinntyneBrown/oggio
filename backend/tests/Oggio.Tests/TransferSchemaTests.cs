// Acceptance Test
// Traces to: L2-261, L2-264
// Description: Destination source approval is projected for transfers, every feed write moves its revision and operator roles reach only transfer data.
using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Oggio.Application.Discovery;
using Oggio.Domain;
using Oggio.Infrastructure;
using Oggio.Infrastructure.Discovery;
using Oggio.Infrastructure.Transfer;
namespace Oggio.Tests;

public sealed class TransferSchemaTests : IDisposable
{
    private static readonly DateTimeOffset Now = EventFile.Now;
    private readonly string folder = Directory.CreateTempSubdirectory("og-schema-").FullName;
    public void Dispose()
    {
        Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
        Directory.Delete(folder, true);
    }

    private ServiceProvider Local(Registry? registry = null)
    {
        var path = Path.Combine(folder, "oggio.db");
        TestDatabase.Create(path);
        var services = new ServiceCollection();
        services.AddOggioData(null, path, registry ?? new Registry([]));
        return services.BuildServiceProvider();
    }

    private static Source Built(string url, string format = "ical", bool approved = true, string? formerly = null) =>
        new("Toronto", format, new(url), "America/Toronto", approved, "https://example.org/terms", [])
        { Formerly = formerly == null ? null : new(formerly) };

    [Fact]
    public async Task L2_264_3_EveryFeedWriteMovesTheRevisionAndOnlyARefreshRetiresImports()
    {
        const string url = "https://one.example.org/calendar";
        await using var services = Local();
        await using var scope = services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<FamilyDb>();
        var store = scope.ServiceProvider.GetRequiredService<IFeedStore>();
        var monitor = scope.ServiceProvider.GetRequiredService<CalendarMonitor>();

        await monitor.Failure(Built(url), "Publisher unavailable", default);
        var row = await db.Feeds.SingleAsync();
        var first = row.Revision;
        Assert.NotEqual(Guid.Empty, first);
        row.Imported = "[]";
        await db.SaveChangesAsync();

        await store.Put(new(url, Now, null, null, []), default);
        db.ChangeTracker.Clear();
        var saved = await db.Feeds.SingleAsync();
        Assert.NotEqual(first, saved.Revision);
        // A complete publisher response replaces what was imported.
        Assert.Null(saved.Imported);
        saved.Imported = "[]";
        saved.Revision = Guid.NewGuid();
        await db.SaveChangesAsync();
        var second = saved.Revision;
        db.ChangeTracker.Clear();

        await monitor.Failure(Built(url), "Publisher unavailable", default);
        db.ChangeTracker.Clear();
        var failed = await db.Feeds.SingleAsync();
        Assert.NotEqual(second, failed.Revision);
        Assert.Equal("[]", failed.Imported);
    }

    [Fact]
    public async Task L2_261_3_TheDirectoryRecordsApprovalFormerAddressesAndPublicationGrants()
    {
        var registry = new Registry(
        [
            Built("https://a.example.org/c?v=2", formerly: "https://a.example.org/c?v=1"),
            Built("https://b.example.org/c", approved: false),
            Built("https://c.example.org/c", "local-program"),
            Built("https://d.example.org/c", "local-program")
        ]);
        await using var services = Local(registry);
        await using var scope = services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<FamilyDb>();
        await TransferPolicy.Sync(db, registry, ["https://c.example.org/c"], default);

        var rows = await db.TransferSources.AsNoTracking().ToDictionaryAsync(r => r.Url);
        Assert.Equal("https://a.example.org/c?v=1", rows["https://a.example.org/c?v=2"].FormerUrl);
        Assert.True(rows["https://a.example.org/c?v=2"] is { Active: true, Approved: true, Published: false });
        Assert.False(rows["https://b.example.org/c"].Approved);
        Assert.True(rows["https://c.example.org/c"].Published);
        Assert.False(rows["https://d.example.org/c"].Published);

        await TransferPolicy.Sync(db, registry, ["https://c.example.org/c"], default);
        Assert.Equal(rows["https://c.example.org/c"].Revision,
            (await db.TransferSources.AsNoTracking().SingleAsync(r => r.Url == "https://c.example.org/c")).Revision);

        // Revoking a grant, or removing a source, changes the revision.
        await TransferPolicy.Sync(db, new(registry.Sources[..3]), [], default);
        var after = await db.TransferSources.AsNoTracking().ToDictionaryAsync(r => r.Url);
        Assert.False(after["https://c.example.org/c"].Published);
        Assert.NotEqual(rows["https://c.example.org/c"].Revision, after["https://c.example.org/c"].Revision);
        Assert.False(after["https://d.example.org/c"].Active);
    }

    [Fact]
    public async Task L2_261_3_ManagedCalendarChangesUpdateTheDirectoryInTheSameSave()
    {
        await using var site = new AdminApiTests.Site(extend: b => b.ConfigureServices(s => s.AddSingleton<IFetcher>(new Publisher())));
        using var browser = site.Browser();
        await site.SignIn(browser, "owner@example.org");
        var mapping = new CalendarMapping("https://managed.example.org/calendar", "Managed", "Toronto", "America/Toronto",
            "ical", "Pool", 43, -79, "Managed", "https://managed.example.org/terms", "Public calendar");

        var approved = await browser.PostAsJsonAsync("/api/admin/jobs/sources",
            new { id = (string?)null, version = 0, mapping, action = "approve", permission = true });
        Assert.Equal(HttpStatusCode.OK, approved.StatusCode);
        using var scope = site.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<FamilyDb>();
        var row = await db.TransferSources.AsNoTracking().SingleAsync(r => r.Url == mapping.Url);
        Assert.True(row is { Active: true, Approved: true, Published: false, Managed: true });

        var revision = (await ManagedSources.Read(db, default))[0];
        var paused = await browser.PostAsJsonAsync("/api/admin/jobs/sources",
            new { id = revision.Id, version = revision.Version, mapping, action = "pause", permission = true });
        Assert.Equal(HttpStatusCode.OK, paused.StatusCode);
        var after = await db.TransferSources.AsNoTracking().SingleAsync(r => r.Url == mapping.Url);
        Assert.False(after.Active);
        Assert.NotEqual(row.Revision, after.Revision);
    }

    private sealed class Publisher : IFetcher
    {
        public Task<Download?> Read(Source source, FeedSnapshot? previous, CancellationToken token) =>
            Task.FromResult<Download?>(new("BEGIN:VCALENDAR\r\nVERSION:2.0\r\nBEGIN:VEVENT\r\nUID:1\r\n" +
                "DTSTART:20271221T170000Z\r\nDTEND:20271221T190000Z\r\nSUMMARY:Family swim\r\nLOCATION:Pool\r\n" +
                "END:VEVENT\r\nEND:VCALENDAR"));
    }

    // GitHub Actions supplies a disposable SQL Server.
    [Fact]
    public async Task L2_261_1_OperatorRolesReachTransferDataOnly()
    {
        if (Environment.GetEnvironmentVariable("OGGIO_TEST_SQL") is not { Length: > 0 }) return;
        await using var database = await TestSqlServer.Create();
        await database.Execute(File.ReadAllText(TestSqlServer.Repository("infra/transfer-roles.sql")));
        await database.Execute("CREATE USER reader WITHOUT LOGIN; ALTER ROLE oggio_transfer_reader ADD MEMBER reader;" +
            "CREATE USER writer WITHOUT LOGIN; ALTER ROLE oggio_transfer_writer ADD MEMBER writer;");
        foreach (var user in new[] { "reader", "writer" })
        {
            await database.Execute($"EXECUTE AS USER = '{user}'; SELECT TOP 1 * FROM dbo.TransferFeeds; SELECT TOP 1 * FROM dbo.TransferSourceDirectory; REVERT");
            foreach (var denied in new[] { "SELECT * FROM dbo.Families", "SELECT * FROM dbo.AdminDocuments", "SELECT * FROM dbo.Feeds",
                         "UPDATE dbo.TransferSources SET Published = 1", "INSERT INTO dbo.Feeds(Id, Data) VALUES ('x', 'null')",
                         "CREATE TABLE dbo.Extra(x int)" })
            {
                var refused = await Assert.ThrowsAsync<SqlException>(() => database.Execute($"EXECUTE AS USER = '{user}'; {denied}"));
                Assert.Contains(refused.Number, new[] { 229, 262, 2760 });
                await database.Execute("IF USER_NAME() <> 'dbo' REVERT");
            }
        }
    }
}
