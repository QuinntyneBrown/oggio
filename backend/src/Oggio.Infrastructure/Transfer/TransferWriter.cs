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
            JsonSerializer.Serialize(json, listing);
            Listings++;
            if (json.BytesPending > 64 * 1024) json.Flush();
        }
        json.WriteEndArray();
        json.WriteEndObject();
        json.Flush();
        Feeds++;
    }

    /// <summary>Ends the file. Staff's tags follow the feeds, by event ID, and are left out when there are none.</summary>
    public void Finish(IReadOnlyCollection<KeyValuePair<string, string[]>>? tags = null)
    {
        json.WriteEndArray();
        if (tags is { Count: > 0 })
        {
            json.WriteStartArray("tags");
            foreach (var (id, carried) in tags)
            {
                json.WriteStartObject();
                json.WriteString("event", id);
                json.WriteStartArray("tags");
                foreach (var tag in carried) json.WriteStringValue(tag);
                json.WriteEndArray();
                json.WriteEndObject();
            }
            json.WriteEndArray();
        }
        json.WriteEndObject();
        json.Flush();
        // The caller closes and publishes the file next.
        json.Dispose();
    }

    public void Dispose() => json.Dispose();
}
