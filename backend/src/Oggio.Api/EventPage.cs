using System.Text.RegularExpressions;
using Oggio.Domain;
using Oggio.Infrastructure;
using System.Text.Json;

namespace Oggio.Api;

public static class EventPage
{
    public static string Slug(Listing item)
    {
        var words = Regex.Replace((item.Title + "-" + item.Venue).ToLowerInvariant(), "[^a-z0-9]+", "-");
        return words[..Math.Min(words.Length, 90)].Trim('-') + "-" + Verification.EventId(item)[..Verification.ShortId];
    }

    public static bool Visible(Listing item, DateTimeOffset now) => now < item.End.AddMonths(1);

    internal static Dictionary<string, string> Fields(IEnumerable<EventDetailRow> rows)
    {
        var fields = new Dictionary<string, string>();
        foreach (var row in rows)
        {
            if (!Valid(row.Key, "") && row.Key != "status") continue;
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
