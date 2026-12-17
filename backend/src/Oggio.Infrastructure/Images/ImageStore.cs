using System.Data;
using System.Data.Common;
using System.Text.Json;
using Oggio.Domain;
using Oggio.Infrastructure.Transfer;

namespace Oggio.Infrastructure.Images;

/// <summary>The Admin catalogue as og read it, with the version that a save must still find.</summary>
public sealed record CatalogueCopy(Catalogue State, Guid Version);

/// <summary>A photo og is about to add, encoded and checked.</summary>
public sealed record NewPhoto(Guid Id, EncodedPhoto Photo);

/// <summary>
/// Reads and writes Event Images for og (L2-349, L2-350). Locally it uses the tables. In production it reads
/// one view and writes through two procedures, the only objects the image writer role may use.
/// </summary>
public static class ImageStore
{
    public static string Probe(bool production) => production
        ? "SELECT TOP 0 Data, Version FROM dbo.ImageCatalogue"
        : "SELECT Data, Version FROM AdminDocuments LIMIT 0; SELECT Id FROM AdminPhotos LIMIT 0";

    public static CatalogueCopy Read(DbConnection connection, DbTransaction? transaction, bool production)
    {
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = production ? "SELECT Data, Version FROM dbo.ImageCatalogue"
            : "SELECT Data, Version FROM AdminDocuments WHERE Id = 'catalogue'";
        using var reader = command.ExecuteReader();
        // Oggio Admin creates the document with its first migration. An empty one has no edits yet.
        if (!reader.Read()) throw new InvalidDataException("The database has no Admin catalogue. Deploy or start the current Oggio first.");
        var state = JsonSerializer.Deserialize<Catalogue>(reader.GetString(0)) ?? new Catalogue();
        var version = reader.GetValue(1) switch
        {
            Guid guid => guid,
            string text => Guid.Parse(text),
            var other => throw new InvalidDataException($"Unexpected catalogue version {other.GetType().Name}.")
        };
        return new(state, version);
    }

    /// <summary>
    /// Adds the photos and saves the catalogue in one transaction. False when someone saved the catalogue
    /// after <paramref name="expected"/> was read; nothing is written then.
    /// </summary>
    public static bool Save(DbConnection connection, bool production, Catalogue state, Guid expected,
        IReadOnlyCollection<NewPhoto> photos, CancellationToken cancel, Action<string>? fault = null)
    {
        using var transaction = production ? connection.BeginTransaction(IsolationLevel.Serializable) : connection.BeginTransaction();
        foreach (var photo in photos)
        {
            cancel.ThrowIfCancellationRequested();
            using var add = Command(connection, transaction, production ? "dbo.AddEventImage"
                : "INSERT INTO AdminPhotos (Id, Bytes, ContentType) VALUES (@Id, @Bytes, @ContentType)",
                ("@Id", production ? photo.Id : photo.Id.ToString().ToUpperInvariant()), ("@Bytes", photo.Photo.Bytes),
                ("@ContentType", photo.Photo.ContentType));
            if (production) add.CommandType = CommandType.StoredProcedure;
            add.ExecuteNonQuery();
        }
        fault?.Invoke("images.photos");
        var next = Guid.NewGuid();
        var data = JsonSerializer.Serialize(state);
        int saved;
        if (production)
        {
            using var save = Command(connection, transaction, "dbo.SaveEventImages",
                ("@Data", data), ("@Expected", expected), ("@Version", next));
            save.CommandType = CommandType.StoredProcedure;
            saved = Convert.ToInt32(save.ExecuteScalar(), System.Globalization.CultureInfo.InvariantCulture);
        }
        else
        {
            using var save = Command(connection, transaction,
                "UPDATE AdminDocuments SET Data = @Data, Version = @Version WHERE Id = 'catalogue' AND Version = @Expected",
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

    /// <summary>The events og can give images to: every listing that has not ended, by its catalogue ID.</summary>
    public static IReadOnlyDictionary<string, Listing> Events(DbConnection connection, bool production, DateTimeOffset now)
    {
        using var transaction = TransferReader.Snapshot(connection, production);
        var events = new Dictionary<string, Listing>(StringComparer.Ordinal);
        foreach (var row in TransferReader.Rows(connection, transaction, production))
            foreach (var block in EffectiveFeed.Blocks(row) ?? [])
                foreach (var listing in block.Listings.Where(item => item.End > now).OrderBy(item => item.Start))
                    events.TryAdd(Verification.EventId(listing), listing);
        transaction.Commit();
        return events;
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
