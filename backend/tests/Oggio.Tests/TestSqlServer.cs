using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Oggio.Infrastructure;
namespace Oggio.Tests;

/// <summary>A migrated, disposable database on the SQL Server named by OGGIO_TEST_SQL.</summary>
internal sealed class TestSqlServer : IAsyncDisposable
{
    private readonly SqlConnection connection;
    public string ConnectionString { get; }

    private TestSqlServer(string connectionString) => (ConnectionString, connection) = (connectionString, new(connectionString));

    public FamilyDb Db() => new(new DbContextOptionsBuilder<FamilyDb>().UseSqlServer(ConnectionString)
        .ConfigureWarnings(w => w.Ignore(Microsoft.EntityFrameworkCore.Diagnostics.RelationalEventId.PendingModelChangesWarning)).Options);

    public static async Task<TestSqlServer> Create()
    {
        var server = Environment.GetEnvironmentVariable("OGGIO_TEST_SQL")!;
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
        var database = new TestSqlServer(new SqlConnectionStringBuilder(server)
            { InitialCatalog = "oggio_" + Guid.NewGuid().ToString("N"), Pooling = false }.ConnectionString);
        await using (var db = database.Db()) await db.Database.MigrateAsync();
        await database.connection.OpenAsync();
        return database;
    }

    public async Task Execute(string sql)
    {
        foreach (var batch in System.Text.RegularExpressions.Regex.Split(sql, @"(?m)^GO\s*$"))
        {
            if (string.IsNullOrWhiteSpace(batch)) continue;
            await using var command = connection.CreateCommand();
            command.CommandText = batch;
            await command.ExecuteNonQueryAsync();
        }
    }

    public static string Repository(string file)
    {
        var folder = new DirectoryInfo(AppContext.BaseDirectory);
        while (!File.Exists(Path.Combine(folder!.FullName, "global.json"))) folder = folder.Parent;
        return Path.Combine(folder.FullName, file);
    }

    public async ValueTask DisposeAsync()
    {
        await connection.DisposeAsync();
        await using var db = Db();
        await db.Database.EnsureDeletedAsync();
    }
}
