using System.Text.Json;

namespace Oggio.Domain;

/// <summary>
/// Optional facts staff add beside an event (L2-304). Each is stored by key, apart from the event, so that a new
/// kind of detail needs no change to the event itself. Whatever is absent is left off the event's page.
/// </summary>
public sealed record EventDetails(string? Summary = null, string[]? About = null, string[]? GoodToKnow = null,
    string? Ages = null, string? PriceNote = null, string? Address = null, string? Organiser = null,
    IReadOnlyDictionary<string, string>? GettingThere = null)
{
    /// <summary><c>sold-out</c> or <c>cancelled</c>. The page shows it as the event's state, not among the details.</summary>
    [System.Text.Json.Serialization.JsonIgnore]
    public string? Status { get; init; }

    [System.Text.Json.Serialization.JsonIgnore]
    public bool Empty => (Summary, Ages, PriceNote, Address, Organiser, Status) == default &&
        About == null && GoodToKnow == null && GettingThere == null;
}

/// <summary>The keys the server knows, with the shape and limits of each (L2-304).</summary>
public static class DetailKeys
{
    private sealed record Shape(int Limit, int Items = 0, string[]? Fields = null, string[]? Choices = null);

    public static readonly string[] Ways = ["car", "transit", "bike", "walk"];
    public static readonly string[] Statuses = ["sold-out", "cancelled"];

    private static readonly Dictionary<string, Shape> Known = new()
    {
        ["summary"] = new(200),
        ["about"] = new(600, Items: 4),
        ["goodToKnow"] = new(80, Items: 8),
        ["ages"] = new(40),
        ["priceNote"] = new(120),
        ["address"] = new(120),
        ["organiser"] = new(80),
        ["gettingThere"] = new(120, Fields: Ways),
        ["status"] = new(0, Choices: Statuses)
    };

    public static IEnumerable<string> All => Known.Keys;

    /// <summary>
    /// The value as it should be stored, or what is wrong with it. A null value with no problem means there is
    /// nothing left to store and the key should be removed.
    /// </summary>
    public static (string? Value, string? Problem) Check(string key, JsonElement value)
    {
        if (!Known.TryGetValue(key, out var shape)) return (null, "This detail is not known.");
        if (value.ValueKind is JsonValueKind.Null or JsonValueKind.Undefined) return (null, null);
        if (shape.Choices != null)
        {
            if (value.ValueKind != JsonValueKind.String) return (null, "Choose one of the listed values.");
            var choice = value.GetString()!.Trim();
            return choice.Length == 0 ? (null, null)
                : shape.Choices.Contains(choice) ? (JsonSerializer.Serialize(choice), null) : (null, "Choose one of the listed values.");
        }
        if (shape.Fields != null)
        {
            if (value.ValueKind != JsonValueKind.Object) return (null, "Send one note for each way of travelling.");
            var notes = new SortedDictionary<string, string>(StringComparer.Ordinal);
            foreach (var field in value.EnumerateObject())
            {
                if (!shape.Fields.Contains(field.Name)) return (null, $"“{field.Name}” is not a way of travelling.");
                if (Text(field.Value, shape.Limit, out var note) is { } problem) return (null, problem);
                if (note != null) notes[field.Name] = note;
            }
            return (notes.Count == 0 ? null : JsonSerializer.Serialize(notes), null);
        }
        if (shape.Items > 0)
        {
            if (value.ValueKind != JsonValueKind.Array) return (null, "Send a list.");
            var lines = new List<string>();
            foreach (var entry in value.EnumerateArray())
            {
                if (Text(entry, shape.Limit, out var line) is { } problem) return (null, problem);
                if (line != null) lines.Add(line);
            }
            return lines.Count > shape.Items ? (null, $"Keep to {shape.Items} at most.")
                : (lines.Count == 0 ? null : JsonSerializer.Serialize(lines), null);
        }
        return Text(value, shape.Limit, out var text) is { } wrong ? (null, wrong) : (text == null ? null : JsonSerializer.Serialize(text), null);
    }

    private static string? Text(JsonElement value, int limit, out string? text)
    {
        text = null;
        if (value.ValueKind is JsonValueKind.Null) return null;
        if (value.ValueKind != JsonValueKind.String) return "Send text.";
        var trimmed = value.GetString()!.Trim();
        if (trimmed.Length == 0) return null;
        if (trimmed.Length > limit) return $"Keep this to {limit} characters.";
        if (trimmed.Any(char.IsControl)) return "Use plain text on one line.";
        if (trimmed.Contains("://", StringComparison.Ordinal) || trimmed.Contains("www.", StringComparison.OrdinalIgnoreCase))
            return "Leave web addresses out.";
        text = trimmed;
        return null;
    }

    /// <summary>The stored rows of one event in their typed form. A key or value this release does not know is skipped.</summary>
    public static EventDetails Read(IEnumerable<KeyValuePair<string, string>> rows)
    {
        var details = new EventDetails();
        foreach (var (key, json) in rows)
        {
            try
            {
                using var document = JsonDocument.Parse(json);
                // Checking again on the way out keeps a value an older or newer release stored from reaching a page.
                if (Check(key, document.RootElement) is not ({ } stored, null)) continue;
                details = key switch
                {
                    "summary" => details with { Summary = JsonSerializer.Deserialize<string>(stored) },
                    "about" => details with { About = JsonSerializer.Deserialize<string[]>(stored) },
                    "goodToKnow" => details with { GoodToKnow = JsonSerializer.Deserialize<string[]>(stored) },
                    "ages" => details with { Ages = JsonSerializer.Deserialize<string>(stored) },
                    "priceNote" => details with { PriceNote = JsonSerializer.Deserialize<string>(stored) },
                    "address" => details with { Address = JsonSerializer.Deserialize<string>(stored) },
                    "organiser" => details with { Organiser = JsonSerializer.Deserialize<string>(stored) },
                    "gettingThere" => details with { GettingThere = JsonSerializer.Deserialize<Dictionary<string, string>>(stored) },
                    "status" => details with { Status = JsonSerializer.Deserialize<string>(stored) },
                    _ => details
                };
            }
            catch (JsonException)
            {
                // An unreadable value is treated as absent.
            }
        }
        return details;
    }
}
