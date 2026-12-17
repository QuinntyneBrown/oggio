using System.Data.Common;
using Microsoft.Data.SqlClient;
using Microsoft.Data.Sqlite;
namespace Oggio.Cli;

/// <summary>The one database an operator chose, open and checked. There is no fallback to another.</summary>
internal sealed record Target(string Name, DbConnection Connection) : IAsyncDisposable
{
    public bool Production => Name == "production";
    public ValueTask DisposeAsync() => Connection.DisposeAsync();
}

internal sealed class TargetException(int exit, string message) : Exception(message)
{
    public int Exit { get; } = exit;
}

internal static class TargetResolver
{
    /// <param name="probe">More objects the command needs, checked before it reads or writes anything.</param>
    public static Target Open(bool production, bool write, CliEnvironment environment, TextWriter error, string? probe = null) =>
        production ? Production(environment, error, probe) : Local(write, environment, error, probe);

    private static Target Local(bool write, CliEnvironment environment, TextWriter error, string? probe)
    {
        var path = environment.Configuration("LocalDatabase") is { Length: > 0 } chosen ? chosen
            : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "oggio.db");
        path = Path.GetFullPath(path);
        if (!File.Exists(path))
            throw new TargetException(ExitCodes.Failed, $"There is no local database at {path}. Start Oggio or run ingest first.");
        var connection = new SqliteConnection(new SqliteConnectionStringBuilder
        {
            DataSource = path, Pooling = false, Mode = write ? SqliteOpenMode.ReadWrite : SqliteOpenMode.ReadOnly
        }.ToString());
        error.WriteLine($"Target: local database {path}");
        return Checked(new("local", connection), "SELECT Imported, Revision FROM Feeds LIMIT 0; SELECT Published FROM TransferSources LIMIT 0" +
            (probe == null ? "" : "; " + probe));
    }

    private static Target Production(CliEnvironment environment, TextWriter error, string? probe)
    {
        var builder = Encrypted(environment.Configuration("ConnectionStrings:Sql"));
        DbConnection connection;
        try { connection = environment.Production(builder); }
        catch (Exception failure) { throw Failure(failure); }
        error.WriteLine($"Target: production database {builder.InitialCatalog} on {builder.DataSource}");
        return Checked(new("production", connection),
            "SELECT TOP 0 Imported, Revision FROM dbo.TransferFeeds; SELECT TOP 0 Published FROM dbo.TransferSourceDirectory" +
            (probe == null ? "" : "; " + probe));
    }

    // Only the server and database names are taken from the configuration. Messages never repeat it.
    private static SqlConnectionStringBuilder Encrypted(string? configured)
    {
        const string help = "Set ConnectionStrings__Sql to \"Server=tcp:<name>.database.windows.net,1433;Database=oggio\".";
        SqlConnectionStringBuilder given;
        try { given = new(configured ?? ""); }
        catch (Exception failure) when (failure is ArgumentException or FormatException or KeyNotFoundException)
        {
            throw new TargetException(ExitCodes.Usage, "The production connection string could not be read. " + help);
        }
        if (given.UserID.Length > 0 || given.Password.Length > 0 || given.Authentication != SqlAuthenticationMethod.NotSpecified &&
            given.Authentication != SqlAuthenticationMethod.ActiveDirectoryDefault)
            throw new TargetException(ExitCodes.Usage, "og signs in with your Microsoft Entra identity. Remove credentials from ConnectionStrings__Sql.");
        var server = given.DataSource.StartsWith("tcp:", StringComparison.OrdinalIgnoreCase) ? given.DataSource[4..] : given.DataSource;
        var comma = server.IndexOf(',');
        if (comma >= 0) server = server[comma..] == ",1433" ? server[..comma] : "";
        if (!server.EndsWith(".database.windows.net", StringComparison.OrdinalIgnoreCase) || given.InitialCatalog.Length == 0)
            throw new TargetException(ExitCodes.Usage, "Production must be an Azure SQL database. " + help);
        return new()
        {
            DataSource = given.DataSource, InitialCatalog = given.InitialCatalog, Encrypt = SqlConnectionEncryptOption.Strict,
            TrustServerCertificate = false, Authentication = SqlAuthenticationMethod.ActiveDirectoryDefault,
            ConnectTimeout = 30, ApplicationName = "og"
        };
    }

    private static Target Checked(Target target, string probe)
    {
        try
        {
            target.Connection.Open();
            using var command = target.Connection.CreateCommand();
            command.CommandText = probe;
            command.ExecuteNonQuery();
            return target;
        }
        catch (Exception failure)
        {
            target.Connection.Dispose();
            throw Failure(failure);
        }
    }

    /// <summary>Turns a database failure into a message that holds no server detail.</summary>
    public static TargetException Failure(Exception failure)
    {
        for (Exception? cause = failure; cause != null; cause = cause.InnerException)
        {
            if (cause.GetType().Name.Contains("Authentication", StringComparison.Ordinal) ||
                cause is SqlException { Number: 229 or 262 or 916 or 4060 or 18456 or 18470 or 40615 })
                return new(ExitCodes.Refused, "You are not authorized for this database. Sign in with az login and ask for a transfer or image role.");
            // SQLite reports a missing table or column as error 1, and SQL Server as 207 or 208.
            if (cause is SqliteException { SqliteErrorCode: 1 } or SqlException { Number: 207 or 208 })
                return new(ExitCodes.Failed, "The database is older than this version of og. Deploy or start the current Oggio first.");
        }
        return new(ExitCodes.Failed, "The database could not be reached or read.");
    }
}
