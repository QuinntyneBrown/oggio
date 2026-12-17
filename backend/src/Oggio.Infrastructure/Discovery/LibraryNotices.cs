using Oggio.Domain;

namespace Oggio.Infrastructure.Discovery;

public sealed partial class LibraryAdapter
{
    private const string Publisher = "Toronto Public Library";
    internal const string Notice = "Library notice";
    internal static bool IsBranch(string venue) =>
        venue.StartsWith("Public Library - ", StringComparison.OrdinalIgnoreCase) &&
        venue.EndsWith(" Branch", StringComparison.OrdinalIgnoreCase);

    // A tourism listing can corroborate a library programme but cannot
    // reopen registration, expand its age band or verify its availability.
    // Only attach a link after both sources pass freshness checks.
    internal static Listing[] AttachNotices(Listing[] listings)
    {
        static bool Supplement(Listing e) => e is { Provider: "Destination Toronto", Category: Notice };
        var notices = listings.Where(Supplement).ToArray();
        if (notices.Length == 0) return listings;
        var sessions = listings.Where(e => e is { Provider: Publisher, UnknownEnd: false, StartConflict: null,
            Corroboration: null, Sources: 1 }).ToLookup(e => (e.Start, e.End));
        var pairs = new List<(Listing Session, Listing Notice)>();
        foreach (var notice in notices)
        {
            if (notice is not { UnknownEnd: false, StartConflict: null, Sources: 1 }) continue;
            var matches = sessions[(notice.Start, notice.End)].Where(item => SameProgramme(item, notice)).Take(2).ToArray();
            if (matches is [var session]) pairs.Add((session, notice));
        }
        var unique = pairs.GroupBy(p => p.Session).Where(g => g.Count() == 1)
            .ToDictionary(g => g.Key, g => g.Single().Notice);
        return listings.Where(e => !Supplement(e)).Select(e => unique.TryGetValue(e, out var notice)
            ? e with { Corroboration = new(notice.Url, notice.Title) }
            : e).ToArray();
    }

    private static bool SameProgramme(Listing item, Listing notice)
    {
        const string suffix = " Library";
        const StringComparison comparison = StringComparison.OrdinalIgnoreCase;
        if (item.Url == "" || notice.Url == "" || !item.Venue.EndsWith(suffix, comparison) ||
            !notice.Venue.Equals($"Public Library - {item.Venue[..^suffix.Length]} Branch", comparison) ||
            Math.Abs(item.Latitude - notice.Latitude) > 0.0003 ||
            Math.Abs(item.Longitude - notice.Longitude) > 0.0003 ||
            new Uri(item.Url).Host == new Uri(notice.Url).Host) return false;
        // The directory may append a branch to the heading and omit a subtitle.
        var location = " at " + item.Venue;
        var title = notice.Title.EndsWith(location, comparison) ? notice.Title[..^location.Length] : notice.Title;
        return item.Title.Equals(title, comparison) ||
            title.Split(' ', StringSplitOptions.RemoveEmptyEntries).Length >= 4 && item.Title.StartsWith(title + ": ", comparison);
    }
}
