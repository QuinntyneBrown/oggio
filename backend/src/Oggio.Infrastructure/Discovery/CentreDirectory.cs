using Oggio.Application.Discovery;
using Oggio.Domain;

namespace Oggio.Infrastructure.Discovery;

public sealed partial class CentreCalendar
{
    // A directory may suffix the activity with the operator while the
    // centre uses a branch. Link the two *after* freshness and verification
    // checks, without transferring verification or guessing a public name.
    internal static Listing[] JoinDirectory(Registry registry, Listing[] listings)
    {
        var pairs = new List<(Listing Centre, Listing Board)>();
        foreach (var source in registry.Sources)
        {
            if (!source.Approved || source.Format != "local-centre" || source.Venues.Count != 1 ||
                source.Programmes is not [{ Qualifier: { } provider }]) continue;
            var venue = source.Venues.Single().Key;
            var boards = registry.Sources.Where(s => s.Approved && s.Format == "local-drop-in" &&
                    s.Venues.GetValueOrDefault(venue)?.Street != null && s.Url.Host != source.Url.Host)
                .Select(s => s.Url.AbsoluteUri).ToHashSet(StringComparer.Ordinal);
            if (boards.Count == 0) continue;
            var candidates = listings.Where(e => e.Venue == venue && e is { MinAge: 0, MaxAge: 0,
                ChildRequired: true, Price: 0, UnknownEnd: false, StartConflict: null, OrganizerUrl: null,
                Corroboration: null, Sources: 1 }).ToArray();
            var directory = candidates.Where(e => e.Category == "Early years play" &&
                    boards.Contains(e.Url.Split('#')[0]) && e.Provider == new Uri(e.Url).Host)
                .ToLookup(e => (e.Title, e.Start, e.End, e.Latitude, e.Longitude));
            foreach (var e in candidates.Where(e => e.Provider == venue && new Uri(e.Url).Host == source.Url.Host))
            {
                var expected = $"{Subject(e.Title, venue)} ({provider})";
                var match = directory[(expected, e.Start, e.End, e.Latitude, e.Longitude)];
                if (match.Count() == 1) pairs.Add((e, match.Single()));
            }
        }
        if (pairs.Count == 0) return listings;
        var confirmed = pairs.GroupBy(p => p.Board).Where(g => g.Count() == 1)
            .ToDictionary(g => g.Key, g => g.Single().Centre);
        var included = confirmed.Values.ToHashSet();
        return listings.Where(e => !included.Contains(e))
            .Select(e => confirmed.TryGetValue(e, out var centre)
                ? e with { Sources = 2, OrganizerUrl = centre.Url, Corroboration = new(centre.Url, centre.Title) }
                : e).ToArray();
    }
}
