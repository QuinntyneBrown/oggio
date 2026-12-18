using Oggio.Domain;

namespace Oggio.Application.Outings;

/// <summary>One film by its number, from wherever Today would have shown it (L2-288).</summary>
public static class ListedFilms
{
    /// <summary>How long after it opens a film can still be shared: the longest window Today uses.</summary>
    private const int Days = 21;

    /// <summary>The film, and whether its run is over. Null when it is not listed.</summary>
    public static async Task<(Film Film, bool Over)?> Find(IListings listings, int id, DateTimeOffset now, CancellationToken token)
    {
        // A connected feed owns publication even when paused or empty, as on Today. Its age hides nothing (L2-370).
        var catalogue = await listings.Films(token);
        var films = catalogue == null ? ReviewedFilms.Openings
            : catalogue.Settings.Enabled && catalogue.CheckedAt <= now ? catalogue.Releases : [];
        // A film without a Canadian rating cannot be shared yet.
        if (Array.Find(films, x => x.Id == id && Film.Rank(x.Certificate) >= 0) is not { } film) return null;
        // A release has a date and no time. It counts in the last of Canada's zones.
        var today = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(now, TimeZoneInfo.FindSystemTimeZoneById("America/Vancouver")).DateTime);
        return (film, today.DayNumber - film.Release.DayNumber >= Days);
    }
}
