using System.Text.Json;
namespace Oggio.Infrastructure;

public static class EventFields
{
    public static readonly string[] Keys = ["summary", "about", "goodToKnow", "car", "bus", "bike", "ages", "priceNote", "organiser", "status"];

    public static Dictionary<string, string> Fields(IEnumerable<EventDetailRow> rows)
    {
        var fields = new Dictionary<string, string>();
        foreach (var row in rows)
        {
            if (!Keys.Contains(row.Key)) continue;
            try
            {
                var value = JsonSerializer.Deserialize<string>(row.Value);
                if (!string.IsNullOrWhiteSpace(value) && Valid(row.Key, value)) fields[row.Key] = value;
            }
            catch (JsonException) { /* A malformed optional field must not hide the event. */ }
        }
        return fields;
    }

    public static bool Valid(string key, string value) => key switch
    {
        "status" => value is "sold-out" or "cancelled",
        "summary" => value.Length <= 400,
        "about" => value.Length <= 5000,
        "goodToKnow" or "car" or "bus" or "bike" => value.Length <= 1000,
        "ages" or "priceNote" or "organiser" => value.Length <= 160,
        _ => false
    };
}
