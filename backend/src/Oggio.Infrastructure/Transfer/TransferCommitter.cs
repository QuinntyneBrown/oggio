using System.Data;
using System.Data.Common;
namespace Oggio.Infrastructure.Transfer;

/// <summary>A compared source or the source directory changed, so the plan no longer describes the destination.</summary>
public sealed class ConcurrentChangeException() : Exception("A compared source changed.");

/// <summary>The commit was requested and no answer came back. The transfer may or may not have applied.</summary>
public sealed class CommitUnknownException(Exception cause) : Exception("The commit outcome is unknown.", cause);

/// <summary>
/// Applies a sealed plan in one transaction. It first proves, under write locks, that everything compared is
/// unchanged, and only then writes.
/// </summary>
public static class TransferCommitter
{
    public static void Apply(StagedFile input, ImportPlan plan, DbConnection connection, bool production,
        CancellationToken cancel, Action<string>? fault = null)
    {
        // SQLite takes its write lock as the transaction begins.
        using var transaction = production ? connection.BeginTransaction(IsolationLevel.Serializable) : connection.BeginTransaction();
        if (ImportPlanner.Fingerprint(TransferReader.Directory(connection, transaction, production, locked: true)) != plan.Directory)
            throw new ConcurrentChangeException();

        // One order for every import, so two of them cannot deadlock.
        var expected = plan.Sources.SelectMany(s => new[] { (s.Id, s.Revision), (Id: s.FormerId!, Revision: s.FormerRevision) })
            .Where(key => key.Id != null).OrderBy(key => key.Id, StringComparer.Ordinal);
        foreach (var (id, revision) in expected)
            if (TransferReader.Revision(connection, transaction, production, id) != revision) throw new ConcurrentChangeException();

        foreach (var source in plan.Sources.Where(s => s.Changed).OrderBy(s => s.Id, StringComparer.Ordinal))
        {
            cancel.ThrowIfCancellationRequested();
            var former = source.FormerRevision == null ? null : source.FormerId;
            if (production) Call(connection, transaction, source, input.Planned(source.Url), former);
            else Write(connection, transaction, source, input.Planned(source.Url), former);
            fault?.Invoke("import.write");
        }

        foreach (var (id, fields) in input.Details())
        {
            cancel.ThrowIfCancellationRequested();
            foreach (var (key, value) in fields)
            {
                using var insert = Command(connection, transaction, production
                    ? "EXEC dbo.AddEventDetail @id, @key, @value"
                    : """
                      INSERT INTO EventDetails (EventId, [Key], Value, Version, History)
                      SELECT @id, @key, @value, COALESCE((SELECT Version FROM EventDetails WHERE EventId=@id LIMIT 1), @version), ''
                      ON CONFLICT (EventId, [Key]) DO NOTHING
                      """, ("@id", id), ("@key", key), ("@value", System.Text.Json.JsonSerializer.Serialize(value)), ("@version", NewRevision()));
                insert.ExecuteNonQuery();
            }
        }
        cancel.ThrowIfCancellationRequested();
        try
        {
            transaction.Commit();
            fault?.Invoke("import.committed");
        }
        catch (Exception failure)
        {
            throw new CommitUnknownException(failure);
        }
    }

    private static void Call(DbConnection connection, DbTransaction transaction, ComparedSource source, string imported, string? former)
    {
        using var command = Command(connection, transaction, "dbo.ApplyEventImport",
            ("@Id", source.Id), ("@Url", source.Url), ("@Imported", imported), ("@FormerId", former));
        command.CommandType = CommandType.StoredProcedure;
        command.ExecuteNonQuery();
    }

    private static void Write(DbConnection connection, DbTransaction transaction, ComparedSource source, string imported, string? former)
    {
        using var upsert = Command(connection, transaction,
            "INSERT INTO Feeds (Id, Data, Imported, Revision) VALUES (@id, 'null', @imported, @revision) " +
            "ON CONFLICT (Id) DO UPDATE SET Imported = excluded.Imported, Revision = excluded.Revision",
            ("@id", source.Id), ("@imported", imported), ("@revision", NewRevision()));
        upsert.ExecuteNonQuery();
        if (former == null) return;
        using var clear = Command(connection, transaction,
            "UPDATE Feeds SET Imported = NULL, Revision = @revision WHERE Id = @id AND Imported IS NOT NULL",
            ("@id", former), ("@revision", NewRevision()));
        clear.ExecuteNonQuery();
    }

    // The text form Entity Framework writes to SQLite.
    private static string NewRevision() => Guid.NewGuid().ToString().ToUpperInvariant();

    private static DbCommand Command(DbConnection connection, DbTransaction transaction, string text,
        params (string Name, object? Value)[] values)
    {
        var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = text;
        command.CommandTimeout = 120;
        foreach (var (name, value) in values)
        {
            var parameter = command.CreateParameter();
            parameter.ParameterName = name;
            parameter.Value = value ?? DBNull.Value;
            command.Parameters.Add(parameter);
        }
        return command;
    }
}
