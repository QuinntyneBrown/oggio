using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using Oggio.Domain;
namespace Oggio.Infrastructure.Transfer;

/// <summary>
/// A comparable form of what a listing says. Case and spacing of the occurrence's name and venue, time
/// offsets, number scale and property order make no difference. Every other fact does.
/// </summary>
public static class ListingFacts
{
    public static string Of(Listing item, DateTimeOffset? generatedAt)
    {
        var key = Verification.Key(item);
        var node = JsonSerializer.SerializeToNode(item with { Title = key.Item1, Venue = key.Item3 })!;
        return Normal(node)!.ToJsonString() + generatedAt?.UtcDateTime.ToString("O", CultureInfo.InvariantCulture);
    }

    private static JsonNode? Normal(JsonNode? node)
    {
        switch (node)
        {
            case JsonObject members:
                return new JsonObject(members.OrderBy(m => m.Key, StringComparer.Ordinal)
                    .Select(m => KeyValuePair.Create(m.Key, Normal(m.Value))));
            case JsonArray items:
                return new JsonArray(items.Select(Normal).ToArray());
            case JsonValue value when value.GetValueKind() == JsonValueKind.Number:
                return decimal.TryParse(value.ToJsonString(), NumberStyles.Float, CultureInfo.InvariantCulture, out var number)
                    ? JsonValue.Create(number.ToString("G29", CultureInfo.InvariantCulture)) : value.DeepClone();
            case JsonValue value when value.GetValueKind() == JsonValueKind.String:
                var text = value.GetValue<string>();
                return text.Length > 18 && text[4] == '-' && text[10] == 'T' &&
                    DateTimeOffset.TryParse(text, CultureInfo.InvariantCulture, DateTimeStyles.None, out var time)
                        ? JsonValue.Create(time.UtcDateTime.ToString("O", CultureInfo.InvariantCulture)) : value.DeepClone();
            default:
                return node?.DeepClone();
        }
    }
}
