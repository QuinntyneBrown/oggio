using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using Oggio.Application.Collections;
namespace Oggio.Cli;

/// <summary>One collection of a collections file: what the editor edits, and the version it was exported at.</summary>
internal sealed record CollectionFileEntry(Guid Id, int Version, CollectionEdit Details);

/// <summary>
/// Reads and writes a collections file (L2-358 criterion 4, L2-359 criteria 1 and 2). Every entry is checked before
/// og opens a database, and a file with any problem changes nothing. The editor's own rules come later.
/// </summary>
internal static class CollectionFile
{
    public const int MaximumEntries = 100;
    private static readonly string[] Editable = ["id", "version", "name", "tagline", "intro", "slug", "hero", "events", "sections"];
    // An export also says how each collection stands, and which restaurants it holds (changed with og collections restaurants). An update ignores these.
    private static readonly string[] Standing = ["status", "goesLiveAt", "changesWaiting", "shown", "noPicture", "hasHero", "restaurantIds"];
    private static readonly string[] SectionKeys = ["kind", "title", "source", "query", "limit", "heading", "text", "eventId", "why"];

    public static void Write(Stream stream, IEnumerable<JsonObject> collections)
    {
        var document = new JsonObject { ["version"] = 1, ["collections"] = new JsonArray([.. collections]) };
        // Names and taglines stay readable, so that the file can be edited by hand.
        using var writer = new Utf8JsonWriter(stream, new JsonWriterOptions { Indented = true, Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping });
        document.WriteTo(writer);
    }

    /// <summary>A section as a file shows it: only the members of its own kind.</summary>
    public static JsonObject Section(CollectionSection section) => section.Kind switch
    {
        "carousel" when section.Source == "query" => new JsonObject
        {
            ["kind"] = section.Kind, ["title"] = section.Title, ["source"] = section.Source, ["query"] = section.Query, ["limit"] = section.Limit
        },
        "carousel" => new JsonObject { ["kind"] = section.Kind, ["title"] = section.Title, ["source"] = section.Source, ["limit"] = section.Limit },
        "featured" => new JsonObject { ["kind"] = section.Kind, ["eventId"] = section.EventId, ["why"] = section.Why },
        _ => new JsonObject { ["kind"] = section.Kind, ["heading"] = section.Heading, ["text"] = section.Text }
    };

    public static (CollectionFileEntry[] Entries, List<(string Path, string Code)> Problems) Read(string path)
    {
        var problems = new List<(string, string)>();
        JsonDocument document;
        try { document = JsonDocument.Parse(File.ReadAllBytes(path)); }
        catch (JsonException) { return ([], [("$", "notJson")]); }
        using (document)
        {
            var root = document.RootElement;
            if (root.ValueKind != JsonValueKind.Object) return ([], [("$", "notAnObject")]);
            if (!root.TryGetProperty("version", out var version) || version.ValueKind != JsonValueKind.Number ||
                !version.TryGetInt32(out var number) || number != 1)
                problems.Add(("$.version", "unsupportedVersion"));
            foreach (var property in root.EnumerateObject().Where(p => p.Name is not ("version" or "collections")))
                problems.Add(($"$.{property.Name}", "unknownField"));
            if (!root.TryGetProperty("collections", out var collections) || collections.ValueKind != JsonValueKind.Array)
                return ([], [.. problems, ("$.collections", "required")]);
            if (collections.GetArrayLength() is 0 or > MaximumEntries) problems.Add(("$.collections", "between1And100"));
            var entries = new List<CollectionFileEntry>();
            var seen = new HashSet<Guid>();
            var index = 0;
            foreach (var entry in collections.EnumerateArray())
            {
                var at = $"$.collections[{index++}]";
                if (entry.ValueKind != JsonValueKind.Object)
                {
                    problems.Add((at, "notAnObject"));
                    continue;
                }
                var before = problems.Count;
                foreach (var property in entry.EnumerateObject().Where(p => !Editable.Contains(p.Name) && !Standing.Contains(p.Name)))
                    problems.Add(($"{at}.{property.Name}", "unknownField"));
                var id = Guid.Empty;
                if (!entry.TryGetProperty("id", out var typedId)) problems.Add(($"{at}.id", "required"));
                else if (typedId.ValueKind != JsonValueKind.String || !Guid.TryParse(typedId.GetString(), out id)) problems.Add(($"{at}.id", "notAnId"));
                else if (!seen.Add(id)) problems.Add(($"{at}.id", "duplicate"));
                var exported = 0;
                if (!entry.TryGetProperty("version", out var typedVersion)) problems.Add(($"{at}.version", "required"));
                else if (typedVersion.ValueKind != JsonValueKind.Number || !typedVersion.TryGetInt32(out exported) || exported < 1)
                    problems.Add(($"{at}.version", "notAVersion"));
                var name = Text(entry, at, "name", problems, required: true);
                var tagline = Text(entry, at, "tagline", problems, required: true);
                var intro = Text(entry, at, "intro", problems, required: true);
                var slug = Text(entry, at, "slug", problems, required: true);
                var hero = Hero(entry, at, problems);
                var (mode, rule, events) = Events(entry, at, problems);
                var sections = Sections(entry, at, problems);
                if (problems.Count == before)
                    entries.Add(new(id, exported, new(name, tagline, intro, slug, hero, mode!, rule, events, sections)));
            }
            return (problems.Count == 0 ? [.. entries] : [], problems);
        }
    }

    private static string? Text(JsonElement parent, string at, string name, List<(string, string)> problems, bool required = false)
    {
        if (!parent.TryGetProperty(name, out var value))
        {
            if (required) problems.Add(($"{at}.{name}", "required"));
            return null;
        }
        if (value.ValueKind == JsonValueKind.String) return value.GetString();
        // An export writes a field that does not apply as null.
        if (value.ValueKind == JsonValueKind.Null && !required) return null;
        problems.Add(($"{at}.{name}", "notText"));
        return null;
    }

    private static void Unknown(JsonElement parent, string at, string[] known, List<(string, string)> problems)
    {
        foreach (var property in parent.EnumerateObject().Where(p => !known.Contains(p.Name)))
            problems.Add(($"{at}.{property.Name}", "unknownField"));
    }

    // A missing hero is a mistake. No hero is written as null.
    private static HeroImage? Hero(JsonElement entry, string at, List<(string, string)> problems)
    {
        at += ".hero";
        if (!entry.TryGetProperty("hero", out var hero))
        {
            problems.Add((at, "required"));
            return null;
        }
        if (hero.ValueKind == JsonValueKind.Null) return null;
        if (hero.ValueKind != JsonValueKind.Object)
        {
            problems.Add((at, "notAnObject"));
            return null;
        }
        Unknown(hero, at, ["photoId", "alt", "focus"], problems);
        var photo = Text(hero, at, "photoId", problems, required: true);
        var alt = Text(hero, at, "alt", problems, required: true);
        var focus = Text(hero, at, "focus", problems, required: true);
        return photo == null || alt == null || focus == null ? null : new(photo, alt, focus);
    }

    private static (string? Mode, string Rule, string[] EventIds) Events(JsonElement entry, string at, List<(string, string)> problems)
    {
        at += ".events";
        if (!entry.TryGetProperty("events", out var events))
        {
            problems.Add((at, "required"));
            return (null, "", []);
        }
        if (events.ValueKind != JsonValueKind.Object)
        {
            problems.Add((at, "notAnObject"));
            return (null, "", []);
        }
        Unknown(events, at, ["mode", "rule", "eventIds"], problems);
        var mode = Text(events, at, "mode", problems, required: true);
        var rule = Text(events, at, "rule", problems) ?? "";
        var ids = new List<string>();
        if (events.TryGetProperty("eventIds", out var typed))
        {
            if (typed.ValueKind != JsonValueKind.Array) problems.Add(($"{at}.eventIds", "notAList"));
            else
            {
                var index = 0;
                foreach (var id in typed.EnumerateArray())
                {
                    if (id.ValueKind == JsonValueKind.String) ids.Add(id.GetString()!);
                    else problems.Add(($"{at}.eventIds[{index}]", "notText"));
                    index++;
                }
            }
        }
        return (mode, rule, [.. ids]);
    }

    private static CollectionSection?[] Sections(JsonElement entry, string at, List<(string, string)> problems)
    {
        at += ".sections";
        if (!entry.TryGetProperty("sections", out var sections))
        {
            problems.Add((at, "required"));
            return [];
        }
        if (sections.ValueKind != JsonValueKind.Array)
        {
            problems.Add((at, "notAList"));
            return [];
        }
        var read = new List<CollectionSection?>();
        var index = 0;
        foreach (var section in sections.EnumerateArray())
        {
            var here = $"{at}[{index++}]";
            if (section.ValueKind != JsonValueKind.Object)
            {
                problems.Add((here, "notAnObject"));
                continue;
            }
            Unknown(section, here, SectionKeys, problems);
            var kind = Text(section, here, "kind", problems, required: true);
            var limit = 12;
            if (section.TryGetProperty("limit", out var typed) && (typed.ValueKind != JsonValueKind.Number || !typed.TryGetInt32(out limit)))
                problems.Add(($"{here}.limit", "notANumber"));
            if (kind == null) continue;
            read.Add(new(kind)
            {
                Title = Text(section, here, "title", problems) ?? "", Source = Text(section, here, "source", problems) ?? "self",
                Query = Text(section, here, "query", problems) ?? "", Limit = limit,
                Heading = Text(section, here, "heading", problems) ?? "", Text = Text(section, here, "text", problems) ?? "",
                EventId = Text(section, here, "eventId", problems) ?? "", Why = Text(section, here, "why", problems) ?? ""
            });
        }
        return [.. read];
    }
}
