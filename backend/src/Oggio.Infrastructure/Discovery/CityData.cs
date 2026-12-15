using System.Text.Json;

namespace Oggio.Infrastructure.Discovery;

internal static class CityData
{
    // Keep the configured endpoint, resource and column selection intact.
    // Only add complete local calendar dates. CKAN accepts a list as an OR.
    public static Uri Dates(Uri endpoint, string field, DateOnly first, int count)
    {
        var dates = Enumerable.Range(0, count).Select(first.AddDays).ToArray();
        var filter = JsonSerializer.Serialize(new Dictionary<string, DateOnly[]> { [field] = dates });
        return new(endpoint.AbsoluteUri + (endpoint.Query.Length == 0 ? "?" : "&") +
            "filters=" + Uri.EscapeDataString(filter));
    }

    // CKAN's lists format sends each field name just once. Resolve by name so that a
    // publisher-side column reorder can never make an age or start time change meaning.
    internal readonly record struct Row(JsonElement Data, Dictionary<string, int>? Columns)
    {
        public string? Field(string key)
        {
            if (Columns == null) return Data.Field(key);
            if (!Columns.TryGetValue(key, out var index)) return null;
            var field = Data[index];
            return field.ValueKind is JsonValueKind.String or JsonValueKind.Number or JsonValueKind.True or JsonValueKind.False
                ? field.ToString().Trim() : null;
        }
    }

    public static IEnumerable<Row> Records(JsonDocument document, params string[] required)
    {
        var root = document.RootElement;
        if (!root.GetProperty("success").GetBoolean()) throw new InvalidDataException("Calendar unavailable.");
        var result = root.GetProperty("result");
        var records = result.GetProperty("records");
        if (result.GetProperty("total").GetInt32() != records.GetArrayLength() ||
            result.TryGetProperty("total_was_estimated", out var estimated) && estimated.GetBoolean())
            throw new InvalidDataException("The city schedule is incomplete.");

        Dictionary<string, int>? columns = null;
        if (result.Field("records_format") == "lists")
        {
            columns = [];
            foreach (var field in result.GetProperty("fields").EnumerateArray())
                if (field.Field("id") is not { Length: > 0 } id || !columns.TryAdd(id, columns.Count))
                    throw new InvalidDataException("Unexpected calendar columns.");
            if (!required.All(columns.ContainsKey))
                throw new InvalidDataException("Missing calendar columns.");
        }
        foreach (var record in records.EnumerateArray())
        {
            if (columns == null ? record.ValueKind != JsonValueKind.Object :
                record.ValueKind != JsonValueKind.Array || record.GetArrayLength() != columns.Count)
                throw new InvalidDataException("Incomplete calendar row.");
            yield return new(record, columns);
        }
    }
}
