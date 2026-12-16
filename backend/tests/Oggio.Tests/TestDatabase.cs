using System.Data.Common;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Oggio.Infrastructure;
namespace Oggio.Tests;

/// <summary>
/// Runs the migrations once for each test process and gives each test its own copy of the result.
/// <see cref="MigrationTests"/> still applies the migrations themselves.
/// </summary>
internal static class TestDatabase
{
    private static readonly Lazy<byte[]> Migrated = new(() =>
    {
        var path = Path.Combine(Path.GetTempPath(), $"oggio-template-{Guid.NewGuid():N}.db");
        try
        {
            // Closing the only connection writes the log back to the file, so the file is complete.
            using (var db = new FamilyDb(new DbContextOptionsBuilder<FamilyDb>()
                .UseSqlite(new SqliteConnectionStringBuilder { DataSource = path, Pooling = false }.ToString()).Options))
                db.Database.Migrate();
            return File.ReadAllBytes(path);
        }
        finally
        {
            File.Delete(path);
        }
    });

    /// <summary>
    /// Stops SQLite waiting for the disk after each commit. Only a power cut could lose the data, and
    /// these files last for one test. The wait took much of the suite's time on Windows.
    /// </summary>
    public static IServiceCollection AddFastTestDatabase(this IServiceCollection services) =>
        services.ConfigureDbContext<FamilyDb>(options => options.AddInterceptors(NoDiskSync));

    public static IInterceptor NoDiskSync { get; } = new NoDiskSyncInterceptor();

    private sealed class NoDiskSyncInterceptor : DbConnectionInterceptor
    {
        public override void ConnectionOpened(DbConnection connection, ConnectionEndEventData eventData) => Apply(connection);
        public override Task ConnectionOpenedAsync(DbConnection connection, ConnectionEndEventData eventData, CancellationToken cancellationToken = default)
        {
            Apply(connection);
            return Task.CompletedTask;
        }
        private static void Apply(DbConnection connection)
        {
            using var command = connection.CreateCommand();
            command.CommandText = "PRAGMA synchronous = OFF";
            command.ExecuteNonQuery();
        }
    }

    public static void Create(string path) => File.WriteAllBytes(path, Migrated.Value);
}
