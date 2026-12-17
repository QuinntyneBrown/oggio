// Acceptance Test
// Traces to: L2-104, L2-171, L2-188, L2-194, L2-218, L2-291, L2-318
// Description: Verify migration coverage, additive push storage and repeatable SQL Server migrations.
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.DependencyInjection;
using Oggio.Infrastructure;
using Oggio.Api.Email;

namespace Oggio.Tests;

public class MigrationTests
{
    [Fact]
    public void PushSubscriptionsAreAnAdditiveSqlServerMigration()
    {
        // Script generation checks the SQL Server branch without connecting to a database.
        using var services = Services("Server=localhost;Database=OggioScript;Integrated Security=True");
        using var scope = services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<FamilyDb>();
        var script = db.GetService<IMigrator>().GenerateScript("EventScores", "PushSubscriptions",
            MigrationsSqlGenerationOptions.Idempotent);
        Assert.Contains("CREATE TABLE [PushSubscriptions]", script);
        Assert.Contains("FOREIGN KEY ([SessionId]) REFERENCES [AccountSessions] ([Id]) ON DELETE CASCADE", script);
        Assert.Contains("[Endpoint] nvarchar(512)", script);
        Assert.DoesNotContain("DROP TABLE", script);
        Assert.DoesNotContain("ALTER TABLE", script);
    }

    // L2-318: Azure SQL keeps each event's vector in its native type, so it can compare them itself.
    [Fact]
    public void EventEmbeddingsAreNativeVectorsInSqlServer()
    {
        using var services = Services("Server=localhost;Database=OggioScript;Integrated Security=True");
        using var scope = services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<FamilyDb>();
        var script = db.GetService<IMigrator>().GenerateScript("EventImageCommands", "EventEmbeddings",
            MigrationsSqlGenerationOptions.Idempotent);
        Assert.Contains("CREATE TABLE [EventEmbeddings]", script);
        Assert.Contains("[Vector] vector(1536) NOT NULL", script);
        Assert.Contains("[TextHash] nvarchar(64) NOT NULL", script);
        Assert.DoesNotContain("ALTER TABLE", script);
        Assert.DoesNotContain("DROP TABLE", script);
    }

    // L2-318 criterion 6: Azure SQL filters and orders by cosine distance itself, and returns only the nearest.
    [Fact]
    public void TheNearestEventsAreFoundInSqlServer()
    {
        using var services = Services("Server=localhost;Database=OggioScript;Integrated Security=True");
        using var scope = services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<FamilyDb>();
        var sql = Oggio.Infrastructure.Recommendations.EventVectorStore.InSql(db, new float[1536],
            new(DateTimeOffset.UnixEpoch, 43.65, -79.38, 25, 100)).ToQueryString();
        Assert.Contains("VECTOR_DISTANCE('cosine', [e].[Vector], @", sql);
        Assert.Contains("SELECT TOP(@", sql);
        Assert.Contains("[e].[StartTicks] >", sql);
        Assert.Contains("[e].[Latitude] >=", sql);
        Assert.Matches(@"ORDER BY VECTOR_DISTANCE\('cosine'", sql);
    }

    [Fact]
    public void MailSlotsAddOnlyANumberAndTimestampToSqlServer()
    {
        using var services = Services("Server=localhost;Database=OggioScript;Integrated Security=True");
        using var scope = services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<FamilyDb>();
        var script = db.GetService<IMigrator>().GenerateScript("DeletionKeys", "MailSlots",
            MigrationsSqlGenerationOptions.Idempotent);
        Assert.Contains("CREATE TABLE [MailSlots]", script);
        Assert.Contains("[UsedAtTicks] bigint", script);
        Assert.Contains("INSERT INTO [MailSlots]", script);
        Assert.DoesNotContain("ALTER TABLE", script);
        Assert.DoesNotContain("DROP TABLE", script);
    }

    [Fact]
    public void SharesAddThreeTablesToSqlServerAndChangeNoOther()
    {
        using var services = Services("Server=localhost;Database=OggioScript;Integrated Security=True");
        using var scope = services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<FamilyDb>();
        var script = db.GetService<IMigrator>().GenerateScript("ImportUploads", "Shares",
            MigrationsSqlGenerationOptions.Idempotent);
        foreach (var table in new[] { "ShareContacts", "Shares", "ShareStops" })
            Assert.Contains($"CREATE TABLE [{table}]", script);
        // L2-291.7: contacts and queued emails cannot outlive their account.
        Assert.Contains("[FK_ShareContacts_Accounts_AccountId] FOREIGN KEY ([AccountId]) REFERENCES [Accounts] ([Id]) ON DELETE CASCADE", script);
        Assert.Contains("[FK_Shares_Accounts_AccountId] FOREIGN KEY ([AccountId]) REFERENCES [Accounts] ([Id]) ON DELETE CASCADE", script);
        // L2-290.7: a stop for every sender outlives them all, and holds no address.
        Assert.DoesNotContain("FK_ShareStops", script);
        Assert.Contains("[AddressHash] nvarchar(64) NOT NULL", script);
        Assert.DoesNotContain("ALTER TABLE", script);
        Assert.DoesNotContain("DROP TABLE", script);
    }

    [Fact]
    public void CollectionSubscriptionsAddTwoTablesToSqlServerAndChangeNoOther()
    {
        using var services = Services("Server=localhost;Database=OggioScript;Integrated Security=True");
        using var scope = services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<FamilyDb>();
        var script = db.GetService<IMigrator>().GenerateScript("EventEmbeddings", "CollectionSubscriptions",
            MigrationsSqlGenerationOptions.Idempotent);
        foreach (var table in new[] { "CollectionSubscriptions", "CollectionSends" })
            Assert.Contains($"CREATE TABLE [{table}]", script);
        // L2-340.3: nothing about an email outlives the address it went to.
        Assert.Contains("FOREIGN KEY ([SubscriptionId]) REFERENCES [CollectionSubscriptions] ([Id]) ON DELETE CASCADE", script);
        Assert.Contains("[Email] nvarchar(254) NOT NULL", script);
        Assert.Contains("[Date] date NOT NULL", script);
        Assert.DoesNotContain(" TEXT", script);
        Assert.DoesNotContain("ALTER TABLE", script);
        Assert.DoesNotContain("DROP TABLE", script);
    }

    [Fact]
    public void CollectionUpdatesAddTwoTablesToSqlServerAndChangeNoOther()
    {
        using var services = Services("Server=localhost;Database=OggioScript;Integrated Security=True");
        using var scope = services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<FamilyDb>();
        var script = db.GetService<IMigrator>().GenerateScript("CollectionSubscriptions", "CollectionUpdates",
            MigrationsSqlGenerationOptions.Idempotent);
        foreach (var table in new[] { "CollectionMembers", "CollectionMailings" })
            Assert.Contains($"CREATE TABLE [{table}]", script);
        // L2-337.3: two servers cannot plan one day twice.
        Assert.Contains("PRIMARY KEY ([CollectionId], [Date])", script);
        Assert.Contains("[EventId] nvarchar(64) NOT NULL", script);
        Assert.DoesNotContain(" TEXT", script);
        Assert.DoesNotContain("ALTER TABLE", script);
        Assert.DoesNotContain("DROP TABLE", script);
    }

    [Fact]
    public void EveryModelChangeHasAMigration()
    {
        using var services = Services(null);
        using var scope = services.CreateScope();
        Assert.False(scope.ServiceProvider.GetRequiredService<FamilyDb>().Database.HasPendingModelChanges());
    }

    [Fact]
    public async Task TheOfflineRecoveryDatabaseCannotServeFamiliesOrBecomeItsOwnSource()
    {
        const string restored = "Server=localhost;Database=oggio-restored;Integrated Security=True";
        Assert.Throws<InvalidOperationException>(() => Services(restored));
        await Assert.ThrowsAsync<InvalidOperationException>(() => DeletionRecovery.RestoreCopy(restored, default));
    }

    // GitHub Actions supplies a disposable SQL Server.
    [Fact]
    public async Task SqlServerAcceptsTheMigrationsTwice()
    {
        if (Environment.GetEnvironmentVariable("OGGIO_TEST_SQL") is not { Length: > 0 } server) return;
        for (var attempt = 0; ; attempt++)
        {
            try
            {
                await using var probe = new SqlConnection(server);
                await probe.OpenAsync();
                break;
            }
            catch (SqlException) when (attempt < 60) { await Task.Delay(1000); }
        }
        var target = new SqlConnectionStringBuilder(server) { InitialCatalog = "oggio_" + Guid.NewGuid().ToString("N") };
        await using var services = Services(target.ConnectionString);
        for (var run = 0; run < 2; run++)
        {
            await using var scope = services.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<FamilyDb>();
            await db.Database.MigrateAsync();
            Assert.Empty(await db.Database.GetPendingMigrationsAsync());
            Assert.Equal(100, await db.MailSlots.CountAsync());
            var allowance = new MailAllowance(db, TimeProvider.System);
            Assert.True(await allowance.TryTake());
            Assert.Equal(run + 1, await db.MailSlots.CountAsync(x => x.UsedAtTicks > 0));
            db.Add(new FeedRow { Id = "feed-" + run, Data = "null", CheckedAt = DateTimeOffset.UtcNow });
            await db.SaveChangesAsync();
            Assert.Equal(run + 1, await db.Feeds.CountAsync());
        }
        // A large feed must not take seconds to read, even on a fast machine.
        await using (var scope = services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<FamilyDb>();
            db.Add(new FeedRow { Id = "large", Data = "null" + new string(' ', 12_000_000) });
            await db.SaveChangesAsync();
        }
        await using (var scope = services.CreateAsyncScope())
        {
            var started = System.Diagnostics.Stopwatch.GetTimestamp();
            var store = scope.ServiceProvider.GetRequiredService<Application.Discovery.IFeedStore>();
            Assert.Null(await store.Find("large", default));
            Assert.InRange(System.Diagnostics.Stopwatch.GetElapsedTime(started).TotalSeconds, 0, 2);
        }
        // Exercise the same two-database replay on the disposable SQL Server in CI.
        var copy = new SqlConnectionStringBuilder(target.ConnectionString) { InitialCatalog = target.InitialCatalog + "_copy" };
        await using (var migration = Services(copy.ConnectionString))
        await using (var scope = migration.CreateAsyncScope())
            await scope.ServiceProvider.GetRequiredService<FamilyDb>().Database.MigrateAsync();
        await using (var scope = services.CreateAsyncScope())
        await using (var restored = new FamilyDb(new DbContextOptionsBuilder<FamilyDb>().UseSqlServer(copy.ConnectionString).Options))
        {
            var source = scope.ServiceProvider.GetRequiredService<FamilyDb>();
            var at = DateTimeOffset.UtcNow;
            var id = Guid.NewGuid();
            restored.Accounts.Add(new AccountRow
            {
                Id = id, Email = "restored@example.test", Subject = "restored", Name = "Maya",
                CreatedAt = at.AddDays(-1), LastSignInAt = at.AddDays(-1),
            });
            await restored.SaveChangesAsync();
            restored.ChangeTracker.Clear();
            source.DeletionKeys.Add(DeletionKeyRow.ForAccount(id, at));
            await source.SaveChangesAsync();
            Assert.Equal(1, await DeletionRecovery.Replay(source, restored, at.AddHours(1), default));
            Assert.False(await restored.Accounts.AnyAsync());
            Assert.Equal(at, (await restored.DeletionKeys.SingleAsync()).DeletedAt);
            await restored.Database.EnsureDeletedAsync();
        }
        await using var last = services.CreateAsyncScope();
        await last.ServiceProvider.GetRequiredService<FamilyDb>().Database.EnsureDeletedAsync();
    }

    private static ServiceProvider Services(string? sql)
    {
        var services = new ServiceCollection();
        services.AddOggioData(sql, Path.Combine(Path.GetTempPath(), "oggio-model.db"));
        return services.BuildServiceProvider();
    }
}
