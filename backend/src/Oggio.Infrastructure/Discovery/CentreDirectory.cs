using Oggio.Application.Discovery;
using Oggio.Domain;

namespace Oggio.Infrastructure.Discovery;

public sealed partial class CentreAdapter
{
    // A directory may suffix the activity with the operator while the
    // centre uses a branch. Link the two *after* freshness and verification
    // checks, without transferring verification or guessing a public name.
    internal static Listing[] JoinDirectory(Registry registry, Listing[] listings)
    {
        var pairs = new List<(Listing Centre, Listing Board)>();
        var conflicts = new List<(Listing Centre, Listing Board)>();
        foreach (var source in registry.Sources)
        {
            if (!source.Approved || source.Format != "local-centre" || source.Venues.Count != 1 ||
                source.Programmes is not [{ Qualifier: { } provider, MaxAge: var maximum }]) continue;
            var venue = source.Venues.Single().Key;
            var boards = registry.Sources.Where(s => s.Approved && s.Format == "local-drop-in" &&
                    s.Venues.GetValueOrDefault(venue)?.Street != null && s.Url.Host != source.Url.Host)
                .Select(s => s.Url.AbsoluteUri).ToHashSet(StringComparer.Ordinal);
            if (boards.Count == 0) continue;
            var candidates = listings.Where(e => e.Url != "" && e.Venue == venue && (e.MaxAge == 0 || e.MaxAge == maximum) && e is { MinAge: 0,
                ChildRequired: true, Price: 0, UnknownEnd: false, StartConflict: null, OrganizerUrl: null,
                Corroboration: null, Sources: 1 }).ToArray();
            var directory = candidates.Where(e => e.Category == "Early years play" &&
                    boards.Contains(e.Url.Split('#')[0]) && e.Provider == new Uri(e.Url).Host).ToArray();
            var centre = candidates.Where(e => e.Provider == venue && new Uri(e.Url).Host == source.Url.Host).ToArray();
            var zone = TimeZoneInfo.FindSystemTimeZoneById(source.Zone);
            string Expected(Listing e) => $"{Subject(e.Title, venue)} ({provider})";
            DateTime Day(Listing e) => TimeZoneInfo.ConvertTime(e.Start, zone).Date;
            var byDay = directory.ToLookup(e => (e.Title, Day(e)));
            var offered = centre.ToLookup(e => (Expected(e), Day(e)));
            foreach (var e in centre)
            {
                var key = (Expected(e), Day(e));
                var sameDay = byDay[key];
                var mapped = sameDay.Where(d => d.MaxAge == e.MaxAge &&
                    d.Latitude == e.Latitude && d.Longitude == e.Longitude).ToArray();
                var match = mapped.Where(d => d.Start == e.Start && d.End == e.End).ToArray();
                if (match is [var agreed]) pairs.Add((e, agreed));
                // If both sources show one session of equal duration but
                // disagree on the clock, show the operator's time with a
                // warning. Never turn the discrepancy into a second visit.
                else if (mapped is [var other] && sameDay.Count() == 1 && offered[key].Count() == 1 &&
                    e.Start != other.Start && e.End - e.Start == other.End - other.Start)
                    conflicts.Add((e, other));
            }
        }
        if (pairs.Count == 0 && conflicts.Count == 0) return listings;
        var confirmed = pairs.GroupBy(p => p.Board).Where(g => g.Count() == 1)
            .ToDictionary(g => g.Key, g => g.Single().Centre);
        var included = confirmed.Values.ToHashSet();
        var review = new Dictionary<Listing, ScheduleConflict>();
        foreach (var group in conflicts.GroupBy(p => p.Board))
        {
            if (confirmed.ContainsKey(group.Key) || group.ToArray() is not [var candidate]) continue;
            included.Add(candidate.Board);
            review[candidate.Centre] = new(candidate.Board.Url, candidate.Board.Start);
        }
        return listings.Where(e => !included.Contains(e))
            .Select(e => review.TryGetValue(e, out var conflict)
                ? e with { StartConflict = conflict, VerifiedAt = null }
                : confirmed.TryGetValue(e, out var centre)
                ? e with { Sources = 2, OrganizerUrl = centre.Url, Corroboration = new(centre.Url, centre.Title) }
                : e).ToArray();
    }
}
