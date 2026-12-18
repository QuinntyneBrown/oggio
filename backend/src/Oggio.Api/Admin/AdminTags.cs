using System.Globalization;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Oggio.Domain;
using Oggio.Infrastructure;
using Oggio.Infrastructure.Discovery;

namespace Oggio.Api;

/// <summary>
/// A tag in use, how many items of each kind carry it, its colour and meaning (L2-400), and who first added it and
/// when (L2-398).
/// </summary>
public sealed record TagCount(string Tag, int Events, int Restaurants, int Films, string Colour = TagRules.Sand, string Meaning = "",
    string AddedBy = "", DateTimeOffset? AddedAt = null)
{
    public int Total => Events + Restaurants + Films;
}

/// <summary>An event, a restaurant or a film that carries tags, as the Tags page lists it.</summary>
public sealed record TaggedItem(string Kind, string Id, string Title, string Line, string[] Tags, string? Picture);

/// <summary>
/// L2-392: staff tag events, restaurants and films, and find them by tag. Tags are for Oggio Admin only, so nothing
/// here is reachable from the public host.
/// </summary>
public sealed class AdminTags(FamilyDb db, AdminCatalogue catalogue, ItemTagStore store)
{
    /// <summary>The item's ID as tags are stored under it, or null when no such item exists.</summary>
    public async Task<string?> Find(string kind, string id, CancellationToken token)
    {
        switch (kind)
        {
            case TagRules.Event:
                return (await catalogue.Listed(token)).Any(item => item.Id == id) ? id : null;
            case TagRules.Restaurant:
                return Guid.TryParse(id, out var restaurant) && await db.Restaurants.AnyAsync(row => row.Id == restaurant, token)
                    ? ItemTagStore.Id(restaurant) : null;
            case TagRules.Film:
                return int.TryParse(id, NumberStyles.None, CultureInfo.InvariantCulture, out var number)
                    && (await Films(token)).Any(film => film.Id == number) ? FilmId(number) : null;
            default:
                return null;
        }
    }

    /// <summary>Every tag in use, most used first and then by name (criterion 1).</summary>
    public async Task<TagCount[]> InUse(CancellationToken token)
    {
        var first = new Dictionary<string, string>(StringComparer.Ordinal);
        var counts = new Dictionary<string, int[]>(StringComparer.Ordinal);
        foreach (var item in await Tagged(token))
            foreach (var tag in item.Tags)
            {
                var key = TagRules.Key(tag);
                first.TryAdd(key, tag);
                if (!counts.TryGetValue(key, out var count)) counts[key] = count = new int[3];
                count[Array.IndexOf(TagRules.Kinds, item.Kind)]++;
            }
        if (counts.Count == 0) return [];
        var styles = await store.Styles(token);
        var firsts = await store.Firsts(token);
        return [.. counts.Select(pair =>
            {
                var style = styles.GetValueOrDefault(pair.Key);
                var added = firsts.GetValueOrDefault(pair.Key);
                return new TagCount(first[pair.Key], pair.Value[0], pair.Value[1], pair.Value[2], style?.Colour ?? TagRules.Sand, style?.Meaning ?? "",
                    added?.AddedBy ?? "", added == null ? null : new DateTimeOffset(added.AddedTicks, TimeSpan.Zero));
            })
            .OrderByDescending(tag => tag.Total).ThenBy(tag => tag.Tag, StringComparer.OrdinalIgnoreCase)];
    }

    /// <summary>
    /// The tagged items that carry every one of <paramref name="tags"/>, or at least one with <paramref name="any"/>,
    /// and none of <paramref name="without"/> (criterion 4). With no tags, every tagged item.
    /// </summary>
    public async Task<TaggedItem[]> Items(string[] tags, bool any, string[] without, CancellationToken token)
    {
        var wanted = tags.Select(tag => TagRules.Key(TagRules.Clean(tag))).Distinct().ToArray();
        var refused = without.Select(tag => TagRules.Key(TagRules.Clean(tag))).ToHashSet(StringComparer.Ordinal);
        return [.. (await Tagged(token)).Where(item =>
        {
            var carried = item.Tags.Select(TagRules.Key).ToHashSet(StringComparer.Ordinal);
            if (carried.Overlaps(refused)) return false;
            return wanted.Length == 0 || (any ? wanted.Any(carried.Contains) : wanted.All(carried.Contains));
        })];
    }

    /// <summary>Every item that exists now and carries a tag: events by day, restaurants by name, then films by opening day.</summary>
    private async Task<TaggedItem[]> Tagged(CancellationToken token)
    {
        if (await store.NeverUsed(token)) return [];
        var rows = await db.ItemTags.AsNoTracking().ToListAsync(token);
        if (rows.Count == 0) return [];
        var tags = rows.GroupBy(row => (row.Kind, row.ItemId)).ToDictionary(group => group.Key, group => (string[])
            [.. group.OrderBy(row => row.AddedTicks).ThenBy(row => row.Key, StringComparer.Ordinal).Select(row => row.Label)]);
        var found = new List<TaggedItem>();

        if (tags.Keys.Any(key => key.Kind == TagRules.Event))
            foreach (var item in (await catalogue.Listed(token)).OrderBy(item => item.IsoDate, StringComparer.Ordinal)
                .ThenBy(item => item.Title, StringComparer.OrdinalIgnoreCase))
                if (tags.TryGetValue((TagRules.Event, item.Id), out var carried))
                    found.Add(new(TagRules.Event, item.Id, item.Title, $"{item.Day} {item.Date} · {item.Time} · {item.Venue}", carried,
                        item.Images.FirstOrDefault(image => image.Id == item.CoverId)?.Src));

        if (tags.Keys.Any(key => key.Kind == TagRules.Restaurant))
        {
            var covers = await db.RestaurantPhotos.AsNoTracking().Where(photo => photo.IsCover)
                .ToDictionaryAsync(photo => photo.RestaurantId, photo => photo.Id, token);
            var restaurants = await db.Restaurants.AsNoTracking()
                .Select(row => new { row.Id, row.Name, row.Cuisine, row.Area, row.PriceRange }).ToListAsync(token);
            foreach (var row in restaurants.OrderBy(row => row.Name, StringComparer.OrdinalIgnoreCase))
                if (tags.TryGetValue((TagRules.Restaurant, ItemTagStore.Id(row.Id)), out var carried))
                    found.Add(new(TagRules.Restaurant, ItemTagStore.Id(row.Id), row.Name, string.Join(" · ", new[]
                        {
                            row.Cuisine, row.Area, row.PriceRange is > 0 and var price ? new string('$', price) : ""
                        }.Where(part => part.Length > 0)), carried,
                        covers.TryGetValue(row.Id, out var cover) ? "/api/admin/photos/" + cover.ToString("N") : null));
        }

        if (tags.Keys.Any(key => key.Kind == TagRules.Film))
            foreach (var film in (await Films(token)).OrderBy(film => film.Release).ThenBy(film => film.Title, StringComparer.OrdinalIgnoreCase))
                if (tags.TryGetValue((TagRules.Film, FilmId(film.Id)), out var carried))
                    found.Add(new(TagRules.Film, FilmId(film.Id), film.Title, string.Join(" · ", new[]
                        {
                            film.Certificate, film.Runtime > 0 ? $"{film.Runtime / 60}h {film.Runtime % 60:00}m" : "",
                            "In theatres " + film.Release.ToString("ddd, MMM d", CultureInfo.InvariantCulture)
                        }.Where(part => part.Length > 0)), carried, film.Poster.Length > 0 ? film.Poster : null));
        return [.. found];
    }

    /// <summary>The films a tag can be put on: every one the film feed holds.</summary>
    private async Task<Film[]> Films(CancellationToken token) =>
        await db.AdminDocuments.AsNoTracking().Where(d => d.Id == FeedStore.FilmKey).Select(d => d.Data).SingleOrDefaultAsync(token) is { } data
            ? JsonSerializer.Deserialize<FilmCatalogue>(data)?.Releases ?? [] : [];

    public static string FilmId(int number) => number.ToString(CultureInfo.InvariantCulture);

    public Task<string[]> Of(string kind, string itemId, CancellationToken token) => store.Of(kind, itemId, token);
}
