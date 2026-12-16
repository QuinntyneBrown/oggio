using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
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

    public static void Create(string path) => File.WriteAllBytes(path, Migrated.Value);
}
