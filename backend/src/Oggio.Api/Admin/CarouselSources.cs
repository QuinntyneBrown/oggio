using System.Globalization;
using Microsoft.EntityFrameworkCore;
using Oggio.Application;
using Oggio.Application.Collections;
using Oggio.Domain;
using Oggio.Infrastructure;

namespace Oggio.Api;

/// <summary>A film in a carousel: what <c>GET /api/films</c> gives for it, and nothing staff-only (L2-414 criterion 6).</summary>
public sealed record CarouselFilm(int Id, string Title, string Certificate, int Runtime, DateOnly Release, string Poster, string Genres, string Overview)
{
    // A film is always Culture for Today's vibe chips (L2-415 criterion 3).
    public string[] Vibes => ["culture"];

    internal static CarouselFilm From(Film film) =>
        new(film.Id, film.Title, film.Certificate, film.Runtime, film.Release, film.Poster, film.Genres, film.Overview);
}

/// <summary>A card of a carousel as Oggio Admin previews it: an event, a film or a restaurant (L2-412 criterion 8).</summary>
public sealed record PreviewItem(string Kind, string Id, string Title, string Line, string? Picture);

/// <summary>
/// What a carousel from tags (L2-412) or from a query (L2-413) chooses: events, films and restaurants, each in its own
/// order. Today and the Admin preview read it the same way, and only the household differs.
/// </summary>
public sealed class CarouselSources(CollectionEvents rules, EventSources sources, IListings listings, ItemTagStore tags,
    FamilyDb db, PublicRestaurants restaurants, TimeProvider clock)
{
    /// <summary>How long after it opens a film still shows (L2-414 criterion 2).</summary>
    private const int FilmDays = 20;
    // Facts a film or a restaurant does not have, so a test on one matches only a test for null (L2-413 criterion 8).
    private static readonly string[] FilmLacks = ["venue", "organiser", "city", "startTime", "age", "minAge", "maxAge", "activity", "price", "score", "verified"];
    private static readonly string[] PlaceLacks = ["venue", "organiser", "date", "startTime", "age", "minAge", "maxAge", "activity", "price", "score", "verified"];

    internal sealed record Place(Guid Id, RestaurantCard Card);
    internal sealed record Found(string[] Events, Film[] Films, Place[] Restaurants)
    {
        public static readonly Found None = new([], [], []);
    }

    /// <summary>
    /// What the carousel chooses. <paramref name="film"/> says whether a film may show to whoever sees it.
    /// </summary>
    /// <exception cref="RuleProblemException">The query cannot be read.</exception>
    internal async Task<Found> Read(CarouselDraft draft, Func<Film, FilmSettings, bool> film, CancellationToken token)
    {
        var rule = CollectionRule.Parse(draft.SourceRule());
        var shows = draft.Shows ?? [];
        var open = await rules.Read(sources, token);
        return new(shows.Contains("events") ? await open.Chosen(rule, token) : [],
            shows.Contains("films") ? await Films(rule, open.Today, film, token) : [],
            shows.Contains("restaurants") ? await Restaurants(rule, open.Today, token) : []);
    }

    // Films with a Canadian rating that opened at most 20 days ago or have yet to open, soonest first.
    private async Task<Film[]> Films(CollectionRule rule, string day, Func<Film, FilmSettings, bool> allowed, CancellationToken token)
    {
        var catalogue = await listings.Films(token);
        if (catalogue is not { Settings.Enabled: true } || catalogue.CheckedAt > clock.GetUtcNow()) return [];
        var today = DateOnly.ParseExact(day, "yyyy-MM-dd", CultureInfo.InvariantCulture);
        var tagged = await tags.Of(TagRules.Film, token);
        return [.. catalogue.Releases
            .Where(f => Film.Rank(f.Certificate) >= 0 && today.DayNumber - f.Release.DayNumber <= FilmDays && allowed(f, catalogue.Settings))
            .Where(f => rule.Matches(new(AdminTags.FilmId(f.Id), f.Title, "", "", "", [], null,
                f.Release.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture), "", null, 0, 0, null, false)
            {
                Tags = tagged.GetValueOrDefault(AdminTags.FilmId(f.Id)) ?? [], Lacks = FilmLacks,
                Categories = f.Genres.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            }, day))
            .OrderBy(f => f.Release).ThenBy(f => f.Title, StringComparer.Ordinal).ThenBy(f => f.Id)];
    }

    // Published restaurants, by name. A draft, a closed or a removed one never shows.
    private async Task<Place[]> Restaurants(CollectionRule rule, string day, CancellationToken token)
    {
        var rows = await db.Restaurants.AsNoTracking().Where(x => x.Status == RestaurantRules.Published)
            .Select(x => new { x.Id, x.Slug, x.Name, x.Area, x.Cuisine }).ToListAsync(token);
        if (rows.Count == 0) return [];
        var tagged = await tags.Of(TagRules.Restaurant, token);
        var chosen = rows.Where(x => rule.Matches(new(ItemTagStore.Id(x.Id), x.Name, "", "", x.Area, [], x.Cuisine, "", "", null, 0, 0, null, false)
            {
                Tags = tagged.GetValueOrDefault(ItemTagStore.Id(x.Id)) ?? [], Lacks = PlaceLacks
            }, day))
            .OrderBy(x => x.Name, StringComparer.OrdinalIgnoreCase).ThenBy(x => x.Id).ToList();
        var cards = (await restaurants.ByIds(chosen.Select(x => x.Id.ToString("N")), token)).ToDictionary(x => x.Slug);
        return [.. chosen.Where(x => cards.ContainsKey(x.Slug)).Select(x => new Place(x.Id, cards[x.Slug]))];
    }

    /// <summary>How many of each kind the first <paramref name="limit"/> of the combined order hold.</summary>
    internal static Found Take(Found found, int limit)
    {
        var (events, films, places) = CarouselTurns.Share(found.Events.Length, found.Films.Length, found.Restaurants.Length, limit);
        return new([.. found.Events.Take(events)], [.. found.Films.Take(films)], [.. found.Restaurants.Take(places)]);
    }

    /// <summary>"4 events, 1 film and 2 restaurants", naming each kind the carousel shows.</summary>
    internal static string Counted(CarouselDraft draft, Found found, out bool one)
    {
        var shows = draft.Shows ?? [];
        var parts = new List<(int Count, string Noun)>();
        if (shows.Contains("events")) parts.Add((found.Events.Length, "event"));
        if (shows.Contains("films")) parts.Add((found.Films.Length, "film"));
        if (shows.Contains("restaurants")) parts.Add((found.Restaurants.Length, "restaurant"));
        one = parts is [(1, _)];
        var words = parts.Select(x => $"{x.Count} {x.Noun}{(x.Count == 1 ? "" : "s")}").ToArray();
        return words.Length == 1 ? words[0] : string.Join(", ", words[..^1]) + " and " + words[^1];
    }

    /// <summary>The line under a film in the Admin preview: "PG · 1h 52m · Opens Fri, Dec 25" or "· In theatres".</summary>
    internal static string FilmLine(Film film, DateOnly today) => string.Join(" · ", new[]
    {
        film.Certificate, film.Runtime > 0 ? $"{film.Runtime / 60}h {film.Runtime % 60:00}m" : "",
        film.Release > today ? "Opens " + film.Release.ToString("ddd, MMM d", CultureInfo.InvariantCulture) : "In theatres"
    }.Where(part => part.Length > 0));

    /// <summary>The line under a restaurant in the Admin preview: "Thai · Riverside · $$".</summary>
    internal static string PlaceLine(RestaurantCard card) => string.Join(" · ", new[]
    {
        card.Cuisine, card.Area, card.PriceRange is > 0 and var price ? new string('$', price) : ""
    }.Where(part => part.Length > 0));
}
