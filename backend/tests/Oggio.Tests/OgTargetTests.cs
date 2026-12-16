// Acceptance Test
// Traces to: L2-257, L2-260, L2-261
// Description: Choose exactly one database before any access, and reach production only by Entra over encrypted Azure SQL.
using Microsoft.Data.SqlClient;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Oggio.Cli;
using Oggio.Infrastructure;
namespace Oggio.Tests;

public sealed class OgTargetTests : IDisposable
{
    private const string Azure = "Server=tcp:oggio-abc.database.windows.net,1433;Database=oggio";
    private readonly string folder = Directory.CreateTempSubdirectory("og-target-").FullName;
    private readonly List<SqlConnectionStringBuilder> opened = [];
    public void Dispose()
    {
        SqliteConnection.ClearAllPools();
        Directory.Delete(folder, true);
    }

    private string Database => Path.Combine(folder, "oggio.db");

    private (int Exit, string Out, string Error) Og(string? sql, params string[] args) => Run(name => name switch
    {
        "ConnectionStrings:Sql" => sql,
        "LocalDatabase" => Database,
        _ => null
    }, args);

    private (int Exit, string Out, string Error) Run(Func<string, string?> configuration, string[] args)
    {
        var output = new StringWriter();
        var error = new StringWriter();
        var environment = new CliEnvironment(configuration)
        {
            Production = builder =>
            {
                opened.Add(builder);
                throw new IOException("No Azure in tests.");
            }
        };
        return (CliHost.Run(args, output, error, environment), output.ToString(), error.ToString());
    }

    [Theory]
    [InlineData("events", "export", "--output", "a.json")]
    [InlineData("events", "export", "--local", "--production", "--output", "a.json")]
    [InlineData("events", "import", "--input", "a.json")]
    [InlineData("events", "import", "--local", "--production", "--input", "a.json", "--confirm")]
    [InlineData("events", "import", "--local", "--input", "a.json", "--dry-run", "--confirm")]
    public void L2_257_3_MissingOrConflictingFlagsFailBeforeAnyAccess(params string[] args)
    {
        var result = Run(_ => throw new InvalidOperationException("Read configuration."), args);
        Assert.Equal(2, result.Exit);
        Assert.Contains("og --help", result.Error);
    }

    [Fact]
    public void L2_261_2_AProductionWriteNeedsConfirmBeforeAnyAccess()
    {
        var result = Run(_ => throw new InvalidOperationException("Read configuration."),
            ["events", "import", "--production", "--input", "a.json"]);
        Assert.Equal(3, result.Exit);
        Assert.Contains("--confirm", result.Error);
    }

    [Theory]
    [InlineData("export", "--output")]
    [InlineData("import", "--input")]
    public void L2_257_3_AMissingLocalDatabaseIsReportedAndNeverCreated(string command, string file)
    {
        var result = Og(null, "events", command, "--local", file, Path.Combine(folder, "a.json"));
        Assert.Equal(4, result.Exit);
        Assert.False(File.Exists(Database));
        Assert.Empty(opened);
    }

    [Fact]
    public void L2_261_1_ProductionUsesEntraOverEncryptedSqlWithoutCredentials()
    {
        var result = Og(Azure + ";Command Timeout=5", "events", "export", "--production", "--output", "a.json");
        Assert.Equal(4, result.Exit);
        var builder = Assert.Single(opened);
        Assert.Equal("tcp:oggio-abc.database.windows.net,1433", builder.DataSource);
        Assert.Equal("oggio", builder.InitialCatalog);
        Assert.Equal(SqlConnectionEncryptOption.Strict, builder.Encrypt);
        Assert.False(builder.TrustServerCertificate);
        Assert.Equal(SqlAuthenticationMethod.ActiveDirectoryDefault, builder.Authentication);
        Assert.Equal("", builder.UserID);
        Assert.Equal("", builder.Password);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("Server=tcp:oggio-abc.database.windows.net;Database=oggio;User Id=sa;Password=SECRET")]
    [InlineData("Server=tcp:oggio-abc.database.windows.net;Database=oggio;Authentication=Active Directory Password")]
    [InlineData("Server=localhost;Database=oggio")]
    [InlineData("Server=database.windows.net.example.org;Database=oggio")]
    [InlineData("Server=tcp:oggio-abc.database.windows.net")]
    [InlineData("SECRET")]
    public void L2_261_1_EmbeddedCredentialsAndOtherServersAreRefused(string? sql)
    {
        var result = Og(sql, "events", "export", "--production", "--output", "a.json");
        Assert.Equal(2, result.Exit);
        Assert.Empty(opened);
        Assert.DoesNotContain("SECRET", result.Error + result.Out);
    }

    [Fact]
    public void L2_261_2_TheChosenDatabaseIsNamedOnStandardError()
    {
        TestDatabase.Create(Database);
        var local = Og(null, "events", "export", "--local", "--output", Path.Combine(folder, "a.json"));
        Assert.Contains("local database", local.Error);
        Assert.Contains(Database, local.Error);
        Assert.DoesNotContain("database", local.Out);
    }

    [Fact]
    public void L2_257_1_ADatabaseOlderThanTheToolIsRejected()
    {
        using (var db = new FamilyDb(new DbContextOptionsBuilder<FamilyDb>()
                   .UseSqlite(new SqliteConnectionStringBuilder { DataSource = Database, Pooling = false }.ToString()).Options))
            db.GetService<IMigrator>().Migrate("MailSlots");
        var result = Og(null, "events", "export", "--local", "--output", Path.Combine(folder, "a.json"));
        Assert.Equal(4, result.Exit);
        Assert.Contains("older than this version of og", result.Error);
    }
}
