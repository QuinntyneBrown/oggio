using Oggio.Application.Discovery;
using Oggio.Application.Outings;

namespace Oggio.Infrastructure.Discovery;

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
        bool Needed(Source source)
        {
            // Only reviewed readers that enforce the map can be excluded.
            // Never extrapolate from yesterday's locations or a region name.
            if (source.Venues.Count == 0 || source.NewVenues != null || source.Format is not
                ("rss" or "library-ical" or "toronto-library" or "toronto-drop-in" or "artsdata" or
                "local-program" or "local-venue" or "local-centre" or "local-drop-in" or "local-schema" or
                "local-classes" or "local-weekly" or "local-roundup" or "local-imis" or "local-timetable" or "local-daily" or
                "local-accordion" or "local-season"))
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
