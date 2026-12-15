using System.Text.Json;
using Oggio.Application.Discovery;
using Oggio.Domain;

namespace Oggio.Infrastructure.Discovery;

public sealed class OttawaCalendarAdapter : IEventAdapter
{
    public string Format => "613cal";
    internal static readonly CalendarArea Area = new(44, 47, -78, -74);

    public IEnumerable<Listing> Parse(Source source, string content) => Read(source, content).Listings;

    public (IEnumerable<Listing> Listings, DateTimeOffset? GeneratedAt) Read(Source source, string content)
    {
        using var document = JsonDocument.Parse(content);
        var root = document.RootElement;
        var events = root.GetProperty("events");
        if (root.GetProperty("schema_version").GetInt32() != 1 || !root.Instant("generated_at", out var stamp) ||
            root.GetProperty("count").GetInt32() != events.GetArrayLength())
            throw new InvalidDataException("Unexpected 613cal feed.");

        return (Events(source, events).ToArray(), stamp);
    }

    private static IEnumerable<Listing> Events(Source source, JsonElement events)
    {
        foreach (var row in events.EnumerateArray())
        {
            var name = row.Field("title");
            var url = row.Field("url");
            var age = row.Field("age_group");
            var category = row.Field("genre");
            if (row.Field("all_day") != "False" || row.Field("recurrence_kind") != "single" ||
                row.Field("status") is not (null or "scheduled") || Attendance.Unavailable(name) ||
                category is "conference" or "nightlife" || age is not ("family_friendly" or "all_ages" or "adults") ||
                !Facts.PublicLink(url) || !row.Coordinate("latitude", out var lat) || !row.Coordinate("longitude", out var lon) ||
                !Area.Contains(lat, lon) || !row.Instant("starts_at", out var start)) continue;

            var unknown = !row.TryGetProperty("ends_at", out var finish) || finish.ValueKind == JsonValueKind.Null;
            DateTimeOffset? end = unknown ? Facts.NextMidnight(start, source.Zone) :
                row.Instant("ends_at", out var time) ? time : null;

            var adults = age == "adults" || Attendance.AdultOnly(name!);
            if (Facts.Make(source, name, row.Field("venue_name"), url, start, end, lat, lon, Price(row),
                min: adults ? 18 : 0, unknownEnd: unknown) is { } item)
                yield return item with
                {
                    Provider = "613cal",
                    Category = row.Field("genre_label") is { Length: <= 60 } label ? label : null,
                    Audience = adults ? "Adults · check age limit" : age == "family_friendly" ? "Family friendly" : "All ages"
                };
        }
    }

    private static decimal? Price(JsonElement row)
    {
        if (row.Field("is_paid") == "False") return 0;
        // A range or a starting price is not a confirmed ticket price.
        if (row.Field("is_paid") == "True" && row.Field("currency") == "CAD" &&
            row.TryGetProperty("price_min", out var low) && low.ValueKind == JsonValueKind.Number &&
            row.TryGetProperty("price_max", out var high) && high.ValueKind == JsonValueKind.Number &&
            low.TryGetDecimal(out var min) && high.TryGetDecimal(out var max) && min == max && min > 0) return min;
        return null;
    }
}
