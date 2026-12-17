using System.Globalization;

namespace Oggio.Domain;

// Date-only releases never become timed Listings, even internally.
public sealed record Film(int Id, string Title, string Certificate, int Runtime, DateOnly Release,
    string Poster, string Genres, string Overview, string? RatingSource = null)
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
        var youngest = family.Answers.Where(a => a.Key.StartsWith("child", StringComparison.Ordinal)
            && a.Key.EndsWith("-age", StringComparison.Ordinal))
            .Select(a => int.Parse(a.Value[0], CultureInfo.InvariantCulture)).DefaultIfEmpty(18).Min();
        var ceiling = Math.Min(Film.Rank(Ceiling), youngest >= 18 ? 3 : youngest >= 14 ? 2 : 1);
        return [.. releases.Where(f => Film.Rank(f.Certificate) is var rank && rank >= 0 && rank <= ceiling
            && f.On(day, Window)).OrderByDescending(f => f.Release)];
    }
}

public sealed record FilmCatalogue(DateTimeOffset CheckedAt, FilmSettings Settings, Film[] Releases)
{
    // L2-306: choosing Films on Personalisation counts as interest, and turning it off removes films.
    public static bool Interested(Household family) => family.Personal.WantsFilms && (family.Personal.AsksForFilms ||
        family.Answers.Any(a => a.Key.EndsWith("-interests", StringComparison.Ordinal) && a.Value.Contains("Films")));

    public Film[] For(Household family, DateOnly day, DateTimeOffset now)
    {
        if (now < CheckedAt || now - CheckedAt >= TimeSpan.FromHours(48)) return [];
        return Settings.Match(Releases, family, day);
    }
}
