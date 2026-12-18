using System.Data;
using System.Data.Common;
using System.Text.Json;
using Oggio.Domain;
namespace Oggio.Infrastructure.Transfer;

/// <summary>Where the destination holds one event an operator asked to remove (L2-371).</summary>
/// <param name="ImportedFrom">The sources whose imported copies hold it.</param>
/// <param name="PublishedBy">The sources that publish it themselves, which would add it back on their next refresh.</param>
public sealed record RemovalFinding(string Id, string? Title, string[] ImportedFrom, string[] PublishedBy)
{
    public bool Exists => ImportedFrom.Length + PublishedBy.Length > 0;
    public bool Removable => ImportedFrom.Length > 0 && PublishedBy.Length == 0;
}

/// <summary>
/// Removes imported listings, whether an operator created them or imported a file. A source rewrites its own
/// listings on every refresh, so only an event that no source publishes can be removed for good.
/// </summary>
public static class EventRemoval
{
    public static RemovalFinding[] Find(DbConnection connection, bool production, IReadOnlyCollection<string> ids)
    {
        var imported = ids.ToDictionary(id => id, _ => new List<string>(), StringComparer.Ordinal);
        var published = ids.ToDictionary(id => id, _ => new List<string>(), StringComparer.Ordinal);
        var titles = new Dictionary<string, string>(StringComparer.Ordinal);
        using var transaction = TransferReader.Snapshot(connection, production);
        foreach (var row in TransferReader.Rows(connection, transaction, production))
        {
            foreach (var block in EffectiveFeed.Imported(row) ?? [])
                foreach (var item in block.Listings)
                    if (imported.TryGetValue(Verification.EventId(item), out var from))
                    {
                        from.Add(block.Source);
                        titles[Verification.EventId(item)] = item.Title;
                    }
            if (row.Data != "null" && EffectiveFeed.Publisher(row) is { } publisher)
                foreach (var item in publisher.Listings)
                    if (published.TryGetValue(Verification.EventId(item), out var by))
                    {
                        by.Add(publisher.Source);
                        titles.TryAdd(Verification.EventId(item), item.Title);
                    }
        }
        transaction.Commit();
        return [.. ids.Select(id => new RemovalFinding(id, titles.GetValueOrDefault(id),
            [.. imported[id].Distinct()], [.. published[id].Distinct()]))];
    }

    /// <summary>Takes the events out of every imported block in one transaction. Returns how many listings went.</summary>
    public static int Apply(DbConnection connection, bool production, IReadOnlySet<string> ids, CancellationToken cancel,
        Action<string>? fault = null)
    {
        // SQLite takes its write lock as the transaction begins.
        using var transaction = production ? connection.BeginTransaction(IsolationLevel.Serializable) : connection.BeginTransaction();
        var directory = TransferReader.Directory(connection, transaction, production, locked: true).ToDictionary(source => source.Id);
        var removed = 0;
        foreach (var row in TransferReader.Rows(connection, transaction, production).ToList())
        {
            cancel.ThrowIfCancellationRequested();
            if (EffectiveFeed.Imported(row) is not { Length: > 0 } blocks) continue;
            var kept = blocks.Select(block => block with
            {
                Listings = [.. block.Listings.Where(item => !ids.Contains(Verification.EventId(item)))]
            }).ToArray();
            var gone = blocks.Sum(block => block.Listings.Length) - kept.Sum(block => block.Listings.Length);
            if (gone == 0) continue;
            removed += gone;
            var json = JsonSerializer.Serialize(kept.Where(block => block.Listings.Length > 0).ToArray());
            if (production)
            {
                if (!directory.TryGetValue(row.Id, out var source)) throw new ConcurrentChangeException();
                using var call = Command(connection, transaction, "dbo.ApplyEventImport",
                    ("@Id", row.Id), ("@Url", source.Url), ("@Imported", json), ("@FormerId", null));
                call.CommandType = CommandType.StoredProcedure;
                call.ExecuteNonQuery();
            }
            else
            {
                using var write = Command(connection, transaction,
                    "UPDATE Feeds SET Imported = @imported, Revision = @revision WHERE Id = @id AND Revision = @expected",
                    ("@id", row.Id), ("@imported", json), ("@revision", Guid.NewGuid().ToString().ToUpperInvariant()),
                    ("@expected", row.Revision.ToString().ToUpperInvariant()));
                if (write.ExecuteNonQuery() == 0) throw new ConcurrentChangeException();
            }
            fault?.Invoke("remove.write");
        }
        cancel.ThrowIfCancellationRequested();
        try
        {
            transaction.Commit();
        }
        catch (Exception failure)
        {
            throw new CommitUnknownException(failure);
        }
        return removed;
    }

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
