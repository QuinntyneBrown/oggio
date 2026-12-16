using System.Data;
using System.Data.Common;
namespace Oggio.Infrastructure.Transfer;

/// <summary>A source as the destination directory describes it.</summary>
public sealed record DirectorySource(string Id, string Url, string? FormerUrl, string Format, bool Active, bool Approved,
    bool Published, Guid Revision);

/// <summary>
/// Reads transfer data with plain queries, inside the caller's transaction. Production reads go through
/// views, the only objects an operator role may select.
/// </summary>
public static class TransferReader
{
    public static string Feeds(bool production) => production ? "dbo.TransferFeeds" : "Feeds";
    public static string Sources(bool production) => production ? "dbo.TransferSourceDirectory" : "TransferSources";

    /// <summary>One consistent view for a whole export or comparison.</summary>
    public static DbTransaction Snapshot(DbConnection connection, bool production) => production
        ? connection.BeginTransaction(IsolationLevel.Snapshot)
        : ((Microsoft.Data.Sqlite.SqliteConnection)connection).BeginTransaction(deferred: true);

    public static IEnumerable<FeedRow> Rows(DbConnection connection, DbTransaction transaction, bool production)
    {
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = $"SELECT Id, Data, CheckedAt, Imported, Revision FROM {Feeds(production)} ORDER BY Id";
        command.CommandTimeout = 120;
        using var reader = command.ExecuteReader();
        while (reader.Read()) yield return Row(reader);
    }

    public static FeedRow? Row(DbConnection connection, DbTransaction transaction, bool production, string id)
    {
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = $"SELECT Id, Data, CheckedAt, Imported, Revision FROM {Feeds(production)} WHERE Id = @id";
        command.CommandTimeout = 120;
        var parameter = command.CreateParameter();
        parameter.ParameterName = "@id";
        parameter.Value = id;
        command.Parameters.Add(parameter);
        using var reader = command.ExecuteReader();
        return reader.Read() ? Row(reader) : null;
    }

    private static FeedRow Row(DbDataReader reader) => new()
    {
        Id = reader.GetString(0),
        Data = reader.GetString(1),
        CheckedAt = reader.IsDBNull(2) ? null : reader.GetFieldValue<DateTimeOffset>(2),
        Imported = reader.IsDBNull(3) ? null : reader.GetString(3),
        Revision = reader.GetGuid(4)
    };

    // A commit keeps what it rechecks, including a missing key, locked until it ends.
    private static string Lock(bool production, bool locked) => production && locked ? " WITH (UPDLOCK, HOLDLOCK)" : "";

    public static Guid? Revision(DbConnection connection, DbTransaction transaction, bool production, string id)
    {
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = $"SELECT Revision FROM {Feeds(production)}{Lock(production, true)} WHERE Id = @id";
        command.CommandTimeout = 120;
        var parameter = command.CreateParameter();
        parameter.ParameterName = "@id";
        parameter.Value = id;
        command.Parameters.Add(parameter);
        using var reader = command.ExecuteReader();
        return reader.Read() ? reader.GetGuid(0) : null;
    }

    public static DirectorySource[] Directory(DbConnection connection, DbTransaction transaction, bool production, bool locked = false)
    {
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = $"SELECT Id, Url, FormerUrl, Format, Active, Approved, Published, Revision FROM {Sources(production)}{Lock(production, locked)}";
        using var reader = command.ExecuteReader();
        var sources = new List<DirectorySource>();
        while (reader.Read())
            sources.Add(new(reader.GetString(0), reader.GetString(1), reader.IsDBNull(2) ? null : reader.GetString(2),
                reader.GetString(3), reader.GetBoolean(4), reader.GetBoolean(5), reader.GetBoolean(6), reader.GetGuid(7)));
        return [.. sources];
    }
}
