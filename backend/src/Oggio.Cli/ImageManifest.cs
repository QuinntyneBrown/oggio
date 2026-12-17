using System.Text.Json;
namespace Oggio.Cli;

/// <summary>One line of an image manifest: an event and where its picture comes from.</summary>
internal sealed record ImageRequest(string Event, string Source, string? File, string? Alt, bool Cover, string? Template);

/// <summary>
/// Reads an image manifest (L2-347). Every entry is checked before og opens a database, and a manifest with
/// any problem changes nothing.
/// </summary>
internal static class ImageManifest
{
    public const int MaximumEntries = 500;
    private static readonly string[] Keys = ["event", "file", "source", "alt", "cover", "prompt"];

    public static (ImageRequest[] Requests, List<(string Path, string Code)> Problems) Read(string path)
    {
        var problems = new List<(string, string)>();
        JsonDocument document;
        try { document = JsonDocument.Parse(System.IO.File.ReadAllBytes(path)); }
        catch (JsonException) { return ([], [("$", "notJson")]); }
        using (document)
        {
            var root = document.RootElement;
            if (root.ValueKind != JsonValueKind.Object) return ([], [("$", "notAnObject")]);
            if (!root.TryGetProperty("version", out var version) || version.ValueKind != JsonValueKind.Number ||
                !version.TryGetInt32(out var number) || number != 1)
                problems.Add(("$.version", "unsupportedVersion"));
            foreach (var property in root.EnumerateObject().Where(p => p.Name is not ("version" or "images")))
                problems.Add(($"$.{property.Name}", "unknownField"));
            if (!root.TryGetProperty("images", out var images) || images.ValueKind != JsonValueKind.Array)
                return ([], [.. problems, ("$.images", "required")]);
            if (images.GetArrayLength() is 0 or > MaximumEntries) problems.Add(("$.images", "between1And500"));
            var folder = Path.GetDirectoryName(Path.GetFullPath(path))!;
            var requests = new List<ImageRequest>();
            var index = 0;
            foreach (var entry in images.EnumerateArray())
            {
                var at = $"$.images[{index++}]";
                if (entry.ValueKind != JsonValueKind.Object)
                {
                    problems.Add((at, "notAnObject"));
                    continue;
                }
                foreach (var property in entry.EnumerateObject().Where(p => !Keys.Contains(p.Name)))
                    problems.Add(($"{at}.{property.Name}", "unknownField"));
                string? Text(string name)
                {
                    if (!entry.TryGetProperty(name, out var value)) return null;
                    if (value.ValueKind == JsonValueKind.String && value.GetString()!.Trim() is { Length: > 0 } text) return text;
                    problems.Add(($"{at}.{name}", "notText"));
                    return null;
                }
                var id = Text("event");
                if (id == null && !entry.TryGetProperty("event", out _)) problems.Add(($"{at}.event", "required"));
                var file = Text("file");
                var source = Text("source");
                var alt = Text("alt");
                var prompt = Text("prompt");
                var cover = false;
                if (entry.TryGetProperty("cover", out var flag))
                {
                    if (flag.ValueKind is JsonValueKind.True or JsonValueKind.False) cover = flag.GetBoolean();
                    else problems.Add(($"{at}.cover", "notBoolean"));
                }
                if ((file == null) == (source == null)) problems.Add((at, "fileOrSource"));
                if (source is not (null or "listing" or "generate")) problems.Add(($"{at}.source", "listingOrGenerate"));
                if (file != null && alt == null && !entry.TryGetProperty("alt", out _)) problems.Add(($"{at}.alt", "required"));
                if (alt is { Length: > 140 }) problems.Add(($"{at}.alt", "atMost140"));
                if (prompt != null && source != "generate") problems.Add(($"{at}.prompt", "onlyWhenGenerating"));
                if (prompt != null && !EventImages.ValidTemplate(prompt)) problems.Add(($"{at}.prompt", "needsTitle"));
                var full = file == null ? null : Path.GetFullPath(Path.Combine(folder, file));
                if (full != null && !System.IO.File.Exists(full)) problems.Add(($"{at}.file", "notFound"));
                if (id != null && (file != null) != (source != null))
                    requests.Add(new(id, file != null ? "file" : source == "listing" ? "listing" : "generated", full, alt, cover, prompt));
            }
            return (problems.Count == 0 ? [.. requests] : [], problems);
        }
    }
}
