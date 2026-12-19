using System.Globalization;

namespace Oggio.Domain;

// Date-only releases never become timed Listings, even internally.
public sealed record Film(int Id, string Title, string Certificate, int Runtime, DateOnly Release,
    string Poster, string Genres, string Overview, string? RatingSource = null, bool Expected = false)
{
    public static int Rank(string? certificate) => certificate switch
    {
        "G" => 0, "PG" => 1, "14A" => 2, "18A" => 3, _ => -1
    };

    public bool On(DateOnly day, string window)
    {
        var elapsed = day.DayNumber - Release.DayNumber;
        var sunday = (7 - (int)Release.DayOfWeek) % 7;
        return elapsed == 0 || elapsed > 0 && window switch
        {
            "first-weekend" => elapsed >= sunday - 1 && elapsed <= sunday,
            "whole-run" => elapsed < 21,
            _ => false
        };
    }
}

public sealed record FilmSettings(string Ceiling = "14A", string Window = "release-day",
    bool Search = true, bool Enabled = true)
{
    [System.Text.Json.Serialization.JsonIgnore]
    public bool Valid => Film.Rank(Ceiling) >= 0 && Window is "release-day" or "first-weekend" or "whole-run";

    public Film[] Match(IEnumerable<Film> releases, Household family, DateOnly day)
    {
        if (!Enabled || !Valid || !FilmCatalogue.Interested(family)) return [];
        var ceiling = CeilingFor(family, out _);
        return [.. releases.Where(f => Film.Rank(f.Certificate) is var rank && rank >= 0 && rank <= ceiling
            && f.On(day, Window)).OrderByDescending(f => f.Release)];
    }

    /// <summary>L2-317: films that open after today. Most have no Canadian rating until shortly before they open.</summary>
    public Film[] Ahead(IEnumerable<Film> releases, Household family, DateOnly day)
    {
        if (!Enabled || !Valid) return [];
        var ceiling = CeilingFor(family, out var youngest);
        return [.. releases.Where(f => f.Release > day && !family.Personal.HidesFilm(f.Id)
            && (f.Certificate == "" ? youngest >= 14 || !f.Genres.Contains("Horror", StringComparison.OrdinalIgnoreCase)
                : Film.Rank(f.Certificate) is var rank && rank >= 0 && rank <= ceiling))
            .OrderBy(f => f.Release).ThenBy(f => f.Title, StringComparer.Ordinal)];
    }

    /// <summary>Whether a film has a Canadian rating that this household's ages allow (L2-414 criterion 2).</summary>
    public bool Allows(Film film, Household family) =>
        Film.Rank(film.Certificate) is var rank && rank >= 0 && rank <= CeilingFor(family, out _);

    private int CeilingFor(Household family, out int youngest)
    {
        youngest = family.Answers.Where(a => a.Key.StartsWith("child", StringComparison.Ordinal)
            && a.Key.EndsWith("-age", StringComparison.Ordinal))
            .Select(a => int.Parse(a.Value[0], CultureInfo.InvariantCulture)).DefaultIfEmpty(18).Min();
        return Math.Min(Film.Rank(Ceiling), youngest >= 18 ? 3 : youngest >= 14 ? 2 : 1);
    }
}

/// <param name="Days">How far ahead this snapshot looked. Older snapshots have no value.</param>
public sealed record FilmCatalogue(DateTimeOffset CheckedAt, FilmSettings Settings, Film[] Releases, int Days = 0)
{
    /// <summary>How many days ahead Oggio looks for films.</summary>
    public const int Horizon = 365;

    // L2-306: choosing Films on Personalisation counts as interest, and turning it off removes films.
    public static bool Interested(Household family) => family.Personal.WantsFilms && (family.Personal.AsksForFilms ||
        family.Answers.Any(a => a.Key.EndsWith("-interests", StringComparison.Ordinal) && a.Value.Contains("Films")));

    // Films stay however long ago they were read (L2-390). A read stamped ahead of this clock waits for its time.
    private bool Read(DateTimeOffset now) => now >= CheckedAt;

    public Film[] For(Household family, DateOnly day, DateTimeOffset now) =>
        Read(now) ? Settings.Match(Releases, family, day) : [];

    public Film[] Ahead(Household family, DateOnly day, DateTimeOffset now) =>
        Read(now) ? Settings.Ahead(Releases, family, day) : [];
}
