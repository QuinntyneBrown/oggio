using System.Data;
using System.Data.Common;
using System.Globalization;
using System.Text.Json;
using Oggio.Application.Collections;
using Oggio.Infrastructure.Transfer;

namespace Oggio.Infrastructure.Collections;

/// <summary>
/// Saves what og changed in collections (L2-359). Locally it updates the document. In production it writes through
/// <c>dbo.SaveCollectionEdits</c>, which keeps what families see as it is, or through <c>dbo.PublishCollections</c>,
/// which only the collection publisher may run (L2-362).
/// </summary>
public static class CollectionEditStore
{
    public const string Publish = "dbo.PublishCollections";

    /// <summary>
    /// Saves the collections over the version og read. False when someone saved them after
    /// <paramref name="expected"/> was read, or when the procedure refuses the change. Nothing is written then.
    /// </summary>
    /// <param name="publish">Whether the change makes a draft live or sets when it goes live.</param>
    public static bool Save(DbConnection connection, bool production, CollectionBook book, Guid expected, bool publish,
        CancellationToken cancel)
    {
        using var transaction = production ? connection.BeginTransaction(IsolationLevel.Serializable) : connection.BeginTransaction();
        var next = Guid.NewGuid();
        var data = JsonSerializer.Serialize(book);
        int saved;
        using (var save = connection.CreateCommand())
        {
            save.Transaction = transaction;
            save.CommandTimeout = 120;
            if (production)
            {
                save.CommandText = publish ? Publish : "dbo.SaveCollectionEdits";
                save.CommandType = CommandType.StoredProcedure;
                Add(save, "@Data", data);
                Add(save, "@Expected", expected);
                Add(save, "@Version", next);
                saved = Convert.ToInt32(save.ExecuteScalar(), CultureInfo.InvariantCulture);
            }
            else
            {
                save.CommandText = $"UPDATE AdminDocuments SET Data = @Data, Version = @Version WHERE Id = '{CollectionStore.Id}' AND Version = @Expected";
                Add(save, "@Data", data);
                Add(save, "@Version", next.ToString().ToUpperInvariant());
                Add(save, "@Expected", expected.ToString().ToUpperInvariant());
                saved = save.ExecuteNonQuery();
            }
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

    /// <summary>Whether the operator may run a production procedure. Locally there are no roles, so anyone may.</summary>
    public static bool May(DbConnection connection, bool production, string procedure)
    {
        if (!production) return true;
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT HAS_PERMS_BY_NAME(@Name, 'OBJECT', 'EXECUTE')";
        Add(command, "@Name", procedure);
        return command.ExecuteScalar() is int allowed && allowed == 1;
    }

    private static void Add(DbCommand command, string name, object value)
    {
        var parameter = command.CreateParameter();
        parameter.ParameterName = name;
        parameter.Value = value;
        command.Parameters.Add(parameter);
    }
}
