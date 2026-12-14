using System.Text.Json;

namespace Oggio.Infrastructure.Discovery;

internal static class EventJson
{
    public static string? Field(this JsonElement row, string key) =>
        row.ValueKind == JsonValueKind.Object && row.TryGetProperty(key, out var field) &&
        field.ValueKind is JsonValueKind.String or JsonValueKind.Number or JsonValueKind.True or JsonValueKind.False
            ? field.ToString().Trim() : null;

    public static bool Coordinate(this JsonElement geo, string key, out double value)
    {
        value = 0;
        return geo.ValueKind == JsonValueKind.Object && geo.TryGetProperty(key, out var element) &&
            element.ValueKind == JsonValueKind.Number && element.TryGetDouble(out value);
    }

    public static bool Instant(this JsonElement row, string field, out DateTimeOffset instant)
    {
        instant = default;
        return row.TryGetProperty(field, out var at) && at.ValueKind == JsonValueKind.String &&
            at.GetString() is { Length: >= 17 } text && (text.EndsWith('Z') || text[^6] is '+' or '-') &&
            at.TryGetDateTimeOffset(out instant);
    }
}
