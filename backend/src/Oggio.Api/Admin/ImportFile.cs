using System.Text;
using System.Text.Json;

namespace Oggio.Api.Admin;

// L2-267: the server's reading of an uploaded file. It reports what it finds and turns nothing away.
public static class ImportFile
{
    /// <summary>A longer file is kept without being read, so one upload cannot exhaust the server's memory.</summary>
    public const int ReadLimit = 50 * 1024 * 1024;

    public const string Unread = "It’s kept, but no events could be read from it.";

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
