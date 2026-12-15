using System.Text.Json;
using System.Text.Json.Serialization;
using Oggio.Domain;

namespace Oggio.Application.Outings;

// A meeting area is local input to a batch. Never add it to the shared
// catalogue, a URL or any of the listings written to the calendar.
internal static class FamilyOrigins
{
    private sealed record Area(string Home, double Latitude, double Longitude);

    private static readonly JsonSerializerOptions Settings = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        RespectNullableAnnotations = true, RespectRequiredConstructorParameters = true,
        AllowDuplicateProperties = false, UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow
    };

    internal static string Key(string name) => name.Replace(" ", "").ToUpperInvariant();

    internal static Dictionary<string, Place> Read(Stream json, Catalog catalog)
    {
        static ArgumentException Invalid() => new("Invalid origins file. Provide distinct supported areas and nearby coordinates.");
        try
        {
            var rows = JsonSerializer.Deserialize<Area[]>(json, Settings);
            if (rows is not { Length: > 0 }) throw Invalid();
            var points = new Dictionary<string, Place>();
            foreach (var row in rows)
            {
                if (row == null || string.IsNullOrWhiteSpace(row.Home) ||
                    Place.Find(row.Home, catalog) is not { } area ||
                    row.Latitude is not (>= -90 and <= 90) || row.Longitude is not (>= -180 and <= 180) ||
                    area.KilometresTo(row.Latitude, row.Longitude) > 50) throw Invalid();

                // Keep about a block of precision, inheriting the catalog's
                // time zone. A full postal code only changes that exact code.
                var point = new Place(Math.Round(row.Latitude, 3), Math.Round(row.Longitude, 3), area.Zone);
                if (!points.TryAdd(Key(row.Home), point)) throw Invalid();
            }
            return points;
        }
        catch (JsonException) { throw Invalid(); }
    }
}
