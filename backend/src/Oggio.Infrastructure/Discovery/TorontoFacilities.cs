using System.Text.Json;
using Oggio.Application.Discovery;
using Oggio.Domain;

namespace Oggio.Infrastructure.Discovery;

public sealed partial class TorontoAdapter : IFacilityCalendar
{
    public bool Applies(Listing item) =>
        item.Title.StartsWith("Leisure Skate", StringComparison.OrdinalIgnoreCase) ||
        item.Title.StartsWith("Shinny", StringComparison.OrdinalIgnoreCase) ||
        item.Title is "Figure Skating" or "Ice Breakdancing";

    public List<Listing> Annotate(List<Listing> items, FacilityGuide guide, string? indoor,
        string? notices, DateTimeOffset at)
    {
        var arenas = Indoor(indoor);
        var alerts = ReadNotices(notices);
        for (var i = 0; i < items.Count; i++)
        {
            var item = items[i];
            if (!Applies(item)) continue;
            // The adapter constructs this link from the source location id.
            var query = new Uri(item.Url).Query;
            if (!query.StartsWith("?id=", StringComparison.Ordinal) || !Key(query[4..])) continue;
            var id = query[4..];
            var status = alerts.GetValueOrDefault(id, Notice.Unknown);
            items[i] = item with
            {
                Facility = new(guide.Page.AbsoluteUri, arenas.Contains(id), status, status == Notice.Unknown ? null : at)
            };
        }
        return items;
    }

    private static bool Key(string? id) => id is { Length: > 0 and <= 12 } && id.All(char.IsAsciiDigit);

    private static HashSet<string> Indoor(string? data)
    {
        if (data == null) return [];
        try
        {
            using var doc = JsonDocument.Parse(data);
            var result = new HashSet<string>(StringComparer.Ordinal);
            foreach (var row in CityData.Records(doc, "locationid"))
            {
                var id = row.Field("locationid");
                if (!Key(id)) return [];
                result.Add(id!);
            }
            return result;
        }
        catch (Exception error) when (error is JsonException or InvalidDataException or InvalidOperationException
            or KeyNotFoundException or FormatException) { return []; }
    }

    private static Dictionary<string, Notice> ReadNotices(string? data)
    {
        if (data == null) return [];
        try
        {
            using var doc = JsonDocument.Parse(data);
            var result = new Dictionary<string, Notice>(StringComparer.Ordinal);
            if (doc.RootElement.ValueKind != JsonValueKind.Object ||
                !doc.RootElement.TryGetProperty("locations", out var sites) || sites.ValueKind != JsonValueKind.Object)
                return [];
            foreach (var site in sites.EnumerateObject())
            {
                if (!site.Name.StartsWith("id_", StringComparison.Ordinal) || !Key(site.Name[3..])) continue;
                var id = site.Name[3..];
                if (!result.TryAdd(id, ForLocation(id, site.Value))) result[id] = Notice.Unknown;
            }
            return result;
        }
        catch (JsonException) { return []; }
    }

    private static Notice ForLocation(string id, JsonElement entries)
    {
        if (entries.ValueKind != JsonValueKind.Array) return Notice.Unknown;
        var result = Notice.NoneListed;
        foreach (var row in entries.EnumerateArray())
        {
            if (row.ValueKind != JsonValueKind.Object || row.Field("LocationID") != id ||
                row.Field("Category") != "Skate") return Notice.Unknown;
            switch (row.Field("Status"))
            {
                case "0": result = Notice.ClosureReported; break;
                case "1": break;
                case "2":
                    if (result != Notice.ClosureReported) result = Notice.Alert;
                    break;
                default: return Notice.Unknown;
            }
        }
        return result;
    }
}
