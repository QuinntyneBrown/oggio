using Oggio.Application;
using Oggio.Application.Outings;
using Oggio.Domain;
using static Oggio.Infrastructure.WalkwayReader;

namespace Oggio.Infrastructure;

public record WalkEstimate(int UsualMinutes, int? PathMinutes);

// Optional local planning check. Incomplete map coverage cannot establish
// that a venue is unreachable. A path can add time but never save time
// compared with the estimate used to select calendars for download.
public sealed class MappedWalks : ITravel
{
    private const double JoinKm = 0.1;
    private readonly ITravel usual;
    private readonly Dictionary<Place, int> limits;
    private readonly Junction[] map;
    private readonly Dictionary<(Place Home, double Latitude, double Longitude), int?> cache = [];
    private Place? current;
    private Dictionary<Junction, double> distances = [];

    private MappedWalks(Junction[] map, ITravel usual, Dictionary<Place, int> limits) =>
        (this.map, this.usual, this.limits) = (map, usual, limits);

    public static MappedWalks Read(IEnumerable<string> lines, ITravel usual, IEnumerable<FamilyQuery> queries)
    {
        var limits = queries.Where(q => q.LocalOrigin && q.Walk)
            .GroupBy(q => q.Origin).ToDictionary(g => g.Key, g => g.Max(q => q.Minutes));
        if (limits.Count == 0)
            throw new ArgumentException("A walking map needs a walking family with a local meeting point.");
        return new(WalkwayReader.Read(lines), usual, limits);
    }

    public int PlanBuffer(Place origin, string where, bool walk) => usual.PlanBuffer(origin, where, walk);

    public int Minutes(Place origin, Listing listing, bool walk)
    {
        if (!walk) return usual.Minutes(origin, listing, false);
        var estimate = Estimate(origin, listing);
        return Math.Max(estimate.UsualMinutes, estimate.PathMinutes ?? 0);
    }

    public WalkEstimate Estimate(Place origin, Listing listing)
    {
        var standard = usual.Minutes(origin, listing, true);
        if (!limits.TryGetValue(origin, out var limit) || standard > limit) return new(standard, null);
        var key = (origin, listing.Latitude, listing.Longitude);
        if (!cache.TryGetValue(key, out var minutes))
        {
            if (current != origin) From(origin);
            var km = double.PositiveInfinity;
            foreach (var (node, cost) in distances)
            {
                if (cost >= km) continue;
                var gap = node.Point.KilometresTo(listing.Latitude, listing.Longitude);
                if (gap <= JoinKm) km = Math.Min(km, cost + gap);
            }
            cache[key] = minutes = double.IsFinite(km) ? StraightLine.MinutesAlongPath(km) : null;
        }
        return new(standard, minutes);
    }

    // One shortest-path search per active area, with bounded gaps from
    // a rounded meeting point and to the mapped public venue.
    private void From(Place origin)
    {
        current = origin;
        distances.Clear();
        var queue = new PriorityQueue<Junction, double>();
        foreach (var node in map)
        {
            var km = origin.KilometresTo(node.Point.Latitude, node.Point.Longitude);
            if (km <= JoinKm) queue.Enqueue(node, km);
        }
        while (queue.TryDequeue(out var node, out var cost))
        {
            if (!distances.TryAdd(node, cost)) continue;
            foreach (var (next, km) in node.Links)
                if (!distances.ContainsKey(next)) queue.Enqueue(next, cost + km);
        }
    }
}
