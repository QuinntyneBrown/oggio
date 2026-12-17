using System.Text;
using System.Text.Json;

namespace Oggio.Api.Admin;

// L2-267: the server's reading of an uploaded file. It reports what it finds and turns nothing away.
public static class ImportFile
{
    /// <summary>A longer file is kept without being read, so one upload cannot exhaust the server's memory.</summary>
    public const int ReadLimit = 50 * 1024 * 1024;

    public const string Unread = "It’s kept, but no events could be read from it.";

    public static Dictionary<string, Dictionary<string, string>> Details(byte[] bytes)
    {
        using var reader = new StreamReader(new MemoryStream(bytes), Encoding.UTF8);
        using var doc = JsonDocument.Parse(reader.ReadToEnd(), new() { AllowTrailingCommas = true, CommentHandling = JsonCommentHandling.Skip });
        var root = doc.RootElement;
        var result = new Dictionary<string, Dictionary<string, string>>();
        if (root.ValueKind == JsonValueKind.Object && root.TryGetProperty("events", out var events)) root = events;
        if (root.ValueKind == JsonValueKind.Array)
        {
            foreach (var item in root.EnumerateArray())
            {
                if (item.ValueKind != JsonValueKind.Object || !item.TryGetProperty("details", out var fields)) continue;
                if (!item.TryGetProperty("eventId", out var id) || id.ValueKind != JsonValueKind.String) throw new JsonException();
                Add(id.GetString()!, fields);
            }
        }
        else if (root.ValueKind == JsonValueKind.Object && root.TryGetProperty("feeds", out var feeds) && feeds.ValueKind == JsonValueKind.Array)
        {
            foreach (var feed in feeds.EnumerateArray())
            {
                if (feed.ValueKind != JsonValueKind.Object || !feed.TryGetProperty("Listings", out var listings) ||
                    listings.ValueKind != JsonValueKind.Array) throw new JsonException();
                foreach (var item in listings.EnumerateArray())
                {
                    if (item.ValueKind != JsonValueKind.Object || !item.TryGetProperty("Details", out var fields)) continue;
                    var listing = item.Deserialize<Domain.Listing>();
                    if (listing?.Title == null || listing.Venue == null) throw new JsonException();
                    Add(Domain.Verification.EventId(listing), fields);
                }
            }
        }
        return result;

        void Add(string id, JsonElement fields)
        {
            if (id.Length is 0 or > 64 || fields.ValueKind != JsonValueKind.Object) throw new JsonException();
            if (!result.TryGetValue(id, out var values)) result[id] = values = [];
            foreach (var field in fields.EnumerateObject())
            {
                if (field.Value.ValueKind != JsonValueKind.String || field.Value.GetString()?.Trim() is not { Length: > 0 } value ||
                    !Infrastructure.EventFields.Valid(field.Name, value) ||
                    values.TryGetValue(field.Name, out var previous) && previous != value) throw new JsonException();
                values[field.Name] = value;
            }
        }
    }

    public static (int? Rows, string? Note) Read(byte[] bytes)
    {
        // Follows a byte order mark, so UTF-16 files are read too. Other text is taken as UTF-8.
        using var reader = new StreamReader(new MemoryStream(bytes), Encoding.UTF8);
        try
        {
            using var document = JsonDocument.Parse(reader.ReadToEnd(), new JsonDocumentOptions
            {
                AllowTrailingCommas = true, CommentHandling = JsonCommentHandling.Skip, MaxDepth = 1000
            });
            var root = document.RootElement;
            if (root.ValueKind == JsonValueKind.Object && root.TryGetProperty("events", out var inner) &&
                inner.ValueKind == JsonValueKind.Array)
                root = inner;
            // Anything else that is valid JSON counts as one event.
            return (root.ValueKind == JsonValueKind.Array ? root.GetArrayLength() : 1, null);
        }
        catch (JsonException)
        {
            return (null, Unread);
        }
    }
}
