using System.Text.Json;
using Oggio.Domain;

namespace Oggio.Infrastructure;

// Local Overture transportation segments. Coordinates only locate a
// connector on its line. The connector ID establishes a junction.
internal sealed class WalkwayReader
{
    private sealed record Feature(string Type, Shape Geometry, Segment Properties);
    private sealed record Shape(string Type, double[][] Coordinates);
    private sealed record Segment(string Subtype, string Class, Anchor[] Connectors,
        Access[]? AccessRestrictions = null, Flags[]? RoadFlags = null, JsonElement[]? ProhibitedTransitions = null);
    private sealed record Anchor(string ConnectorId, double At);
    private sealed record Flags(string[] Values);
    private sealed record Access(string AccessType, JsonElement? When = null, double[]? Between = null);

    private static readonly JsonSerializerOptions Settings = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
        AllowDuplicateProperties = false, RespectNullableAnnotations = true, RespectRequiredConstructorParameters = true
    };

    internal sealed class Junction(Place point)
    {
        public Place Point { get; } = point;
        public List<(Junction Neighbour, double Km)> Links { get; } = [];
    }

    private readonly Dictionary<string, Junction> nodes = [];
    private static ArgumentException Invalid() => new("Invalid or incomplete walking map. Use a local segment GeoJSON sequence.");

    internal static Junction[] Read(IEnumerable<string> lines)
    {
        var graph = new WalkwayReader();
        long size = 0;
        try
        {
            foreach (var line in lines)
            {
                if (line.Length > 2_000_000 || (size += line.Length) > 128_000_000)
                    throw new ArgumentException("Use a smaller neighbourhood extract for the walking map.");
                if (string.IsNullOrWhiteSpace(line)) continue;
                var feature = JsonSerializer.Deserialize<Feature>(line.TrimStart('\u001e'), Settings);
                if (feature is not { Type: "Feature", Geometry.Type: "LineString" }) throw Invalid();
                if (Walkable(feature.Properties)) graph.Add(feature.Geometry.Coordinates, feature.Properties.Connectors);
            }
        }
        catch (JsonException) { throw Invalid(); }
        if (graph.nodes.Count == 0) throw Invalid();
        return graph.nodes.Values.ToArray();
    }

    private static bool Walkable(Segment segment)
    {
        if (segment.Subtype != "road" || segment.Class is not ("footway" or "pedestrian" or "path" or "cycleway") ||
            segment.ProhibitedTransitions is { Length: > 0 } ||
            segment.RoadFlags?.Any(f => f == null ||
                f.Values.Any(v => v is not ("is_bridge" or "is_tunnel" or "is_covered"))) == true) return false;
        var pedestrian = segment.Class != "cycleway";
        foreach (var rule in segment.AccessRestrictions ?? [])
        {
            if (rule == null) return false;
            if (rule.When is { } conditions)
            {
                if (conditions.ValueKind != JsonValueKind.Object) return false;
                if (conditions.TryGetProperty("mode", out var modes) && modes.ValueKind != JsonValueKind.Null)
                {
                    if (modes.ValueKind != JsonValueKind.Array || modes.GetArrayLength() == 0 ||
                        modes.EnumerateArray().Any(m => m.ValueKind != JsonValueKind.String)) return false;
                    if (!modes.EnumerateArray().Any(m => m.ValueEquals("foot"))) continue;
                    if (rule.Between == null) pedestrian = true;
                }
                // This estimate has no user credentials or departure time.
                if (conditions.EnumerateObject().Any(p => p.Name != "mode" && p.Value.ValueKind != JsonValueKind.Null))
                    return false;
            }
            if (rule.AccessType is not ("allowed" or "designated")) return false;
        }
        return pedestrian;
    }

    private static Place Point(double[] coordinate) => coordinate is [>= -180 and <= 180, >= -90 and <= 90, ..]
        ? new(coordinate[1], coordinate[0], "UTC") : throw Invalid();

    private Junction Get(string id, Place point)
    {
        if (string.IsNullOrWhiteSpace(id) || id.Length > 128) throw Invalid();
        if (!nodes.TryGetValue(id, out var node)) nodes.Add(id, node = new(point));
        // Allow a few metres of rounding when interpolating the same
        // connector on two differently shaped lines.
        else if (point.KilometresTo(node.Point.Latitude, node.Point.Longitude) > 0.005) throw Invalid();
        return node;
    }

    private void Add(double[][] coordinates, Anchor[] anchors)
    {
        if (coordinates.Length < 2 || anchors.Length < 2 || anchors[0]?.At != 0 || anchors[^1]?.At != 1) throw Invalid();
        var points = Array.ConvertAll(coordinates, Point);
        var length = new double[points.Length];
        for (var i = 1; i < points.Length; i++)
        {
            var next = points[i];
            length[i] = length[i - 1] + points[i - 1].KilometresTo(next.Latitude, next.Longitude);
        }
        if (length[^1] <= 0) throw Invalid();
        int segment = 1;
        var previous = Get(anchors[0].ConnectorId, points[0]);
        double travelled = 0;
        foreach (var anchor in anchors.Skip(1))
        {
            if (anchor == null || anchor.At is not (> 0 and <= 1)) throw Invalid();
            var at = length[^1] * anchor.At;
            if (at <= travelled) throw Invalid();
            while (length[segment] < at) segment++;
            var ratio = (at - length[segment - 1]) / (length[segment] - length[segment - 1]);
            var from = points[segment - 1];
            var to = points[segment];
            var node = Get(anchor.ConnectorId, new(
                from.Latitude + ratio * (to.Latitude - from.Latitude),
                from.Longitude + ratio * (to.Longitude - from.Longitude), "UTC"));
            previous.Links.Add((node, at - travelled));
            node.Links.Add((previous, at - travelled));
            previous = node;
            travelled = at;
        }
    }
}
