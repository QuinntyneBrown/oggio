using Oggio.Domain;

namespace Oggio.Application.Outings;

/// <summary>One film by its number, from wherever Today would have shown it (L2-288).</summary>
public static class ListedFilms
{
    /// <summary>How long after it opens a film can still be shared: the longest window Today uses.</summary>
    private const int Days = 21;

    private static DateOnly Today(DateTimeOffset now) =>
        DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(now, TimeZoneInfo.FindSystemTimeZoneById("America/Vancouver")).DateTime);

    public static bool Visible(Film film, DateTimeOffset now) => Today(now) < film.Release.AddDays(Days).AddMonths(1);

    public static async Task<Film[]> Published(IListings listings, DateTimeOffset now, CancellationToken token)
    {
        // A connected feed owns publication even when paused, empty or stale, as on Today.
        var catalogue = await listings.Films(token);
        return catalogue == null ? ReviewedFilms.Openings
            : catalogue.Settings.Enabled && Verification.Fresh(catalogue.CheckedAt, now) ? catalogue.Releases : [];
    }

    /// <summary>The film, and whether its run is over. Null when it is not listed.</summary>
    public static async Task<(Film Film, bool Over)?> Find(IListings listings, int id, DateTimeOffset now, CancellationToken token)
    {
        var films = await Published(listings, now, token);
        if (Array.Find(films, x => x.Id == id) is not { } film) return null;
        return (film, Today(now).DayNumber - film.Release.DayNumber >= Days);
    }
}
