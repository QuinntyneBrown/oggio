using System.Data;
using System.Data.Common;
using System.Globalization;
using System.Text.Json;
using Oggio.Application.Collections;
using Oggio.Infrastructure.Images;
using Oggio.Infrastructure.Transfer;

namespace Oggio.Infrastructure.Collections;

/// <summary>The collections document as og read it, with the version that a save must still find.</summary>
public sealed record CollectionsCopy(CollectionBook Book, Guid Version);

/// <summary>
/// Reads collections and saves a generated hero for og (L2-357). Locally it uses the tables. In production it
/// reads one view and writes through two procedures, the only objects the collection writer role may use.
/// </summary>
public static class CollectionHeroStore
{
    public static string Probe(bool production) => production
        ? "SELECT TOP 0 Data, Version FROM dbo.CollectionBook"
        : "SELECT Data, Version FROM AdminDocuments LIMIT 0; SELECT Id FROM AdminPhotos LIMIT 0";

    /// <summary>The collections, or null before Oggio Admin saved the first.</summary>
    public static CollectionsCopy? Read(DbConnection connection, bool production)
    {
        using var command = connection.CreateCommand();
        command.CommandText = production ? "SELECT Data, Version FROM dbo.CollectionBook"
            : $"SELECT Data, Version FROM AdminDocuments WHERE Id = '{CollectionStore.Id}'";
        using var reader = command.ExecuteReader();
        if (!reader.Read()) return null;
        var book = JsonSerializer.Deserialize<CollectionBook>(reader.GetString(0)) ?? new CollectionBook();
        var version = reader.GetValue(1) switch
        {
            Guid guid => guid,
            string text => Guid.Parse(text),
            var other => throw new InvalidDataException($"Unexpected collections version {other.GetType().Name}.")
        };
        return new(book, version);
    }

    /// <summary>
    /// Adds the photo and saves the collections in one transaction. False when someone saved them after
    /// <paramref name="expected"/> was read; nothing is written then.
    /// </summary>
    public static bool Save(DbConnection connection, bool production, CollectionBook book, Guid expected, NewPhoto photo,
        CancellationToken cancel)
    {
        using var transaction = production ? connection.BeginTransaction(IsolationLevel.Serializable) : connection.BeginTransaction();
        using (var add = Command(connection, transaction, production ? "dbo.AddCollectionHero"
                   : "INSERT INTO AdminPhotos (Id, Bytes, ContentType) VALUES (@Id, @Bytes, @ContentType)",
                   ("@Id", production ? photo.Id : photo.Id.ToString().ToUpperInvariant()), ("@Bytes", photo.Photo.Bytes),
                   ("@ContentType", photo.Photo.ContentType)))
        {
            if (production) add.CommandType = CommandType.StoredProcedure;
            add.ExecuteNonQuery();
        }
        var next = Guid.NewGuid();
        var data = JsonSerializer.Serialize(book);
        int saved;
        if (production)
        {
            using var save = Command(connection, transaction, "dbo.SaveCollectionHero",
                ("@Data", data), ("@Expected", expected), ("@Version", next));
            save.CommandType = CommandType.StoredProcedure;
            saved = Convert.ToInt32(save.ExecuteScalar(), CultureInfo.InvariantCulture);
        }
        else
        {
            using var save = Command(connection, transaction,
                $"UPDATE AdminDocuments SET Data = @Data, Version = @Version WHERE Id = '{CollectionStore.Id}' AND Version = @Expected",
                ("@Data", data), ("@Version", next.ToString().ToUpperInvariant()),
                ("@Expected", expected.ToString().ToUpperInvariant()));
            saved = save.ExecuteNonQuery();
        }
        if (saved != 1)
        {
            transaction.Rollback();
            return false;
        }
        cancel.ThrowIfCancellationRequested();
        try { transaction.Commit(); }
        catch (Exception failure) { throw new CommitUnknownException(failure); }
        return true;
    }

    private static DbCommand Command(DbConnection connection, DbTransaction transaction, string text,
        params (string Name, object Value)[] values)
    {
        var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = text;
        command.CommandTimeout = 120;
        foreach (var (name, value) in values)
        {
            var parameter = command.CreateParameter();
            parameter.ParameterName = name;
            parameter.Value = value;
            command.Parameters.Add(parameter);
        }
        return command;
    }
}
