using Oggio.Application.Discovery;
using Oggio.Application.Outings;
using Oggio.Domain;

namespace Oggio.Infrastructure.Discovery;

// A region enforced by a reader, including feeds without a venue list.
// The closest point on a globe need not be the nearest corner on a map.
internal readonly record struct CalendarArea(double South, double North, double West, double East)
{
    public bool Contains(double latitude, double longitude) =>
        latitude >= South && latitude <= North && longitude >= West && longitude <= East;

    public double LowerBound(Place origin)
    {
        // Each axis independently gives a lower bound in the haversine
        // formula. At the most poleward latitude the longitude term is
        // smallest. Check both edges to account for the date line.
        var latitude = origin.KilometresTo(Math.Clamp(origin.Latitude, South, North), origin.Longitude);
        if (origin.Longitude >= West && origin.Longitude <= East) return latitude;
        var poleward = Math.Max(Math.Abs(origin.Latitude), Math.Max(Math.Abs(South), Math.Abs(North)));
        var point = origin with { Latitude = poleward };
        var longitude = Math.Min(point.KilometresTo(poleward, West), point.KilometresTo(poleward, East));
        return Math.Max(latitude, longitude);
    }
}

// Optional local refresh filter. A feed is a unit of work, even if only
// one household can reach one of its venues. Never rewrite its request.
public static class CalendarReach
{
    public static Source[] Select(IEnumerable<Source> sources, IEnumerable<FamilyQuery> families)
    {
        var limits = families.GroupBy(f => (f.Origin, f.Walk))
            .Select(g => (g.Key.Origin, g.Key.Walk, Minutes: g.Max(f => f.Minutes))).ToArray();
        if (limits.Length == 0) throw new ArgumentException("No families to plan for.");

        // A publisher may supply a coordinate just inside the mapped
        // tolerance. Subtract the longest possible detour in both axes
        // before rounding. On the travel model's sphere a degree is <112 km.
        const double margin = 2 * 112 * Source.CoordinateTolerance;
        bool Reachable(CalendarArea area) => limits.Any(g =>
            StraightLine.Minutes(Math.Max(0, area.LowerBound(g.Origin) - margin), g.Walk) <= g.Minutes);
        bool Needed(Source source)
        {
            // Only reviewed readers that enforce a map or a boundary can
            // be excluded. Never extrapolate from yesterday's locations.
            if (source.Format == "613cal") return Reachable(OttawaCalendarAdapter.Area);
            if (source.Format == "shared-events") return Reachable(SharedEventsAdapter.Area);
            if (source.NewVenues is { } locations)
            {
                if (!locations.Valid || source.Format is not ("local-venue" or "local-schema" or
                    "local-kakiout" or "local-month")) return true;
                if (Reachable(new(locations.South, locations.North, locations.West, locations.East))) return true;
                // An explicitly mapped venue can be outside the new-venue area.
            }
            else if (source.Venues.Count == 0 || source.Format is not
                ("rss" or "library-ical" or "toronto-library" or "toronto-drop-in" or "artsdata" or
                "local-program" or "local-venue" or "local-centre" or "local-drop-in" or "local-schema" or
                "local-classes" or "local-weekly" or "local-roundup" or "local-imis" or "local-timetable" or "local-daily" or
                "local-accordion" or "local-season" or "local-news"))
                return true;
            foreach (var venue in source.Venues.Values)
                foreach (var (origin, walk, minutes) in limits)
                {
                    var nearest = origin.KilometresTo(venue.Latitude, venue.Longitude) - margin;
                    if (StraightLine.Minutes(Math.Max(0, nearest), walk) <= minutes) return true;
                }
            return false;
        }
        return sources.Where(Needed).ToArray();
    }
}
