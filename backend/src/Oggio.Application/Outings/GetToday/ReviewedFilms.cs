using Oggio.Domain;

namespace Oggio.Application.Outings;

// Reviewed Canadian openings, independent of TMDB. See docs/sources.md for the
// release evidence. Negative provincial IDs cannot collide with TMDB links.
public static class ReviewedFilms
{
    private const string Alberta = "https://www.alberta.ca/search-movie-ratings.aspx?fid=";
    private static readonly FilmSettings Settings = new(Window: "whole-run");
    internal static readonly Film[] Openings =
    [
        new(-33906, "Flavia Girl Detective", "PG", 96, new(2026, 12, 4), "/images/flavia.svg",
            "Mystery", "A young sleuth puts her chemistry skills to work when a mystery lands in her garden.", Alberta + "33906"),
        new(-33933, "Ink", "14A", 116, new(2026, 12, 11), "/images/ink.svg",
            "Drama", "A group of journalists takes on the established British press. Contains coarse language and nudity.", Alberta + "33933"),
        new(-33856, "Dune: Part Three", "PG", 150, new(2026, 12, 18), "/images/dune-three.svg",
            "Science fiction", "Years into his reign, Paul faces a conspiracy against his empire. Contains violence.", Alberta + "33856")
    ];

    public static Film[] For(Household family, DateOnly day) => Settings.Match(Openings, family, day);
    public static Film[] Ahead(Household family, DateOnly day) => Settings.Ahead(Openings, family, day);
}
