using System.Text.Json;
namespace Oggio.Infrastructure.Transfer;

/// <summary>Streams a version 1 event file. Only the fields written here can leave a database.</summary>
public sealed class TransferWriter : IDisposable
{
    private readonly Utf8JsonWriter json;
    public long Listings { get; private set; }
    public long Feeds { get; private set; }

    public TransferWriter(Stream output)
    {
        json = new(output);
        json.WriteStartObject();
        json.WriteNumber("schemaVersion", 1);
        json.WriteStartArray("feeds");
    }

    private readonly Dictionary<string, Dictionary<string, string>> details = [];

    public void ReadDetails(System.Data.Common.DbTransaction transaction, bool production)
    {
        using var command = transaction.Connection!.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = "SELECT EventId, [Key], [Value] FROM " + (production ? "dbo.TransferEventDetails" : "EventDetails");
        using var reader = command.ExecuteReader();
        while (reader.Read())
        {
            var id = reader.GetString(0);
            var fields = EventFields.Fields([new() { EventId = id, Key = reader.GetString(1), Value = reader.GetString(2) }]);
            if (fields.Count == 0) continue;
            if (!details.TryGetValue(id, out var values)) details[id] = values = [];
            values.Add(reader.GetString(1), fields.Values.Single());
        }
    }

    public void Write(ImportedBlock block, string? format)
    {
        json.WriteStartObject();
        json.WriteString("Source", block.Source);
        json.WriteString("Format", format);
        json.WriteString("CheckedAt", block.CheckedAt);
        if (block.GeneratedAt is { } generated) json.WriteString("GeneratedAt", generated);
        json.WriteStartArray("Listings");
        foreach (var listing in block.Listings)
        {
            if (details.Count > 0 && details.TryGetValue(Domain.Verification.EventId(listing), out var fields))
            {
                var node = JsonSerializer.SerializeToNode(listing with { OriginalOccurrence = null })!;
                node["Details"] = JsonSerializer.SerializeToNode(fields);
                node.WriteTo(json);
            }
            else JsonSerializer.Serialize(json, listing.OriginalOccurrence == null ? listing : listing with { OriginalOccurrence = null });
            Listings++;
            if (json.BytesPending > 64 * 1024) json.Flush();
        }
        json.WriteEndArray();
        json.WriteEndObject();
        json.Flush();
        Feeds++;
    }

    public void Finish()
    {
        json.WriteEndArray();
        json.WriteEndObject();
        json.Flush();
        // The caller closes and publishes the file next.
        json.Dispose();
    }

    public void Dispose() => json.Dispose();
}
