using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Oggio.Domain;
using Oggio.Infrastructure;

namespace Oggio.Api;

/// <summary>What a restaurant card needs (L2-375 criterion 1). No status, editor or draft detail.</summary>
public sealed record RestaurantCard(string Slug, string Name, string Cuisine, string Summary, string Area, int? PriceRange, bool OpenNow)
{
    /// <summary>The cover photo, or absent when the restaurant has none (L2-377 criterion 3).</summary>
    public RestaurantPicture? Cover { get; init; }

    /// <summary>"until 15:00", "Opens today at 11:30", "Closed today"; empty when there is nothing to add (L2-385).</summary>
    public string Note { get; init; } = "";
}

public sealed record RestaurantPicture(string Src, string Alt, [property: System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)] bool? Illustration);

public sealed record RestaurantPage(string Slug, string Name, string Cuisine, string Summary, string Description, string Address,
    double? Latitude, double? Longitude, string Area, string TimeZone, int? PriceRange, string Website, string Phone, string BookingLink,
    string[] FamilyDetails, string[] DietaryOptions, OpeningDay[] Hours, bool OpenNow)
{
    public RestaurantPicture[] Photos { get; init; } = [];

    /// <summary>"until 15:00", "Opens today at 11:30", "Closed today"; empty when there is nothing to add (L2-386).</summary>
    public string Note { get; init; } = "";
}

/// <summary>L2-375, L2-376: published restaurants for anyone. A draft, an unpublished or a closed restaurant is absent.</summary>
public sealed class PublicRestaurants(FamilyDb db, TimeProvider clock, IConfiguration settings)
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    public async Task<RestaurantCard[]> List(string? area, string? cuisine, int? price, bool openNow, string? family, CancellationToken token)
    {
        var needed = (family ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        var rows = await db.Restaurants.AsNoTracking().Where(x => x.Status == RestaurantRules.Published).ToListAsync(token);
        var shown = rows.Where(x => string.IsNullOrWhiteSpace(area) || Same(x.Area, area))
            .Where(x => string.IsNullOrWhiteSpace(cuisine) || Same(x.Cuisine, cuisine))
            .Where(x => price is null || x.PriceRange == price)
            .Where(x => needed.Length == 0 || HasAll(x, needed))
            .Select(x => (Row: x, Open: Open(x)))
            .Where(x => !openNow || x.Open)
            .OrderBy(x => x.Row.Name, StringComparer.OrdinalIgnoreCase);
        var chosen = shown.ToList();
        var ids = chosen.Select(x => x.Row.Id).ToList();
        var covers = (await db.RestaurantPhotos.AsNoTracking().Where(x => x.IsCover && ids.Contains(x.RestaurantId)).ToListAsync(token))
            .ToDictionary(x => x.RestaurantId);
        return [.. chosen.Select(x => new RestaurantCard(x.Row.Slug, x.Row.Name, x.Row.Cuisine, x.Row.Summary, x.Row.Area, x.Row.PriceRange, x.Open)
            { Cover = covers.TryGetValue(x.Row.Id, out var cover) ? Picture(x.Row.Slug, cover) : null, Note = Say(x.Row) })];
    }

    /// <summary>L2-385: every family detail asked for is one the restaurant lists.</summary>
    private static bool HasAll(RestaurantRow row, string[] needed)
    {
        var has = JsonSerializer.Deserialize<string[]>(row.FamilyDetails, Json) ?? [];
        return needed.All(want => has.Contains(want, StringComparer.OrdinalIgnoreCase));
    }

    /// <summary>L2-383: the published restaurants among these ids, in the order given. A removed, closed or draft one is left out.</summary>
    public async Task<RestaurantCard[]> ByIds(IEnumerable<string> ids, CancellationToken token)
    {
        var wanted = ids.Select(x => Guid.TryParseExact(x, "N", out var id) ? id : (Guid?)null).Where(x => x != null).Select(x => x!.Value).Distinct().ToList();
        if (wanted.Count == 0) return [];
        var rows = (await db.Restaurants.AsNoTracking().Where(x => x.Status == RestaurantRules.Published && wanted.Contains(x.Id)).ToListAsync(token)).ToDictionary(x => x.Id);
        var covers = (await db.RestaurantPhotos.AsNoTracking().Where(x => x.IsCover && wanted.Contains(x.RestaurantId)).ToListAsync(token)).ToDictionary(x => x.RestaurantId);
        return [.. wanted.Where(rows.ContainsKey).Select(id => (Row: rows[id], Open: Open(rows[id])))
            .Select(x => new RestaurantCard(x.Row.Slug, x.Row.Name, x.Row.Cuisine, x.Row.Summary, x.Row.Area, x.Row.PriceRange, x.Open)
            { Cover = covers.TryGetValue(x.Row.Id, out var cover) ? Picture(x.Row.Slug, cover) : null, Note = Say(x.Row) })];
    }

    public const int MostInFeeds = 6;
    private const string FeedDocument = "restaurant-feed";

    /// <summary>
    /// L2-389 criterion 7: how many restaurants a feed shows. What an owner saved in Oggio Admin wins; until then the
    /// <c>Restaurants:Feed:Count</c> setting says. Never below 0 or above 6; 0 is off.
    /// </summary>
    public async Task<int> FeedCount(CancellationToken token)
    {
        var saved = await db.AdminDocuments.AsNoTracking().SingleOrDefaultAsync(x => x.Id == FeedDocument, token);
        var count = saved is null ? settings.GetValue<int?>("Restaurants:Feed:Count") ?? 0
            : JsonSerializer.Deserialize<FeedSetting>(saved.Data, Json)?.Count ?? 0;
        return Math.Clamp(count, 0, MostInFeeds);
    }

    public async Task SetFeedCount(int count, CancellationToken token)
    {
        var data = JsonSerializer.Serialize(new FeedSetting(count), Json);
        var saved = await db.AdminDocuments.SingleOrDefaultAsync(x => x.Id == FeedDocument, token);
        if (saved is null) db.AdminDocuments.Add(new() { Id = FeedDocument, Data = data, Version = Guid.NewGuid() });
        else
        {
            saved.Data = data;
            saved.Version = Guid.NewGuid();
        }
        await db.SaveChangesAsync(token);
    }

    private sealed record FeedSetting(int Count);

    /// <summary>
    /// L2-389: a few places to eat for a feed. Open ones come first, and the choice among them changes each day in Toronto
    /// (the same day gives the same answer, so a reload never reshuffles). Only published restaurants are read.
    /// </summary>
    public async Task<RestaurantCard[]> Feed(string? area, int count, CancellationToken token)
    {
        if (count <= 0) return [];
        var day = TimeZoneInfo.ConvertTime(clock.GetUtcNow(), TimeZoneInfo.FindSystemTimeZoneById("America/Toronto")).ToString("yyyy-MM-dd");
        var rows = (await db.Restaurants.AsNoTracking().Where(x => x.Status == RestaurantRules.Published).ToListAsync(token))
            .Where(x => string.IsNullOrWhiteSpace(area) || Same(x.Area, area))
            .Select(x => (Row: x, Open: Open(x)))
            .OrderByDescending(x => x.Open)
            .ThenBy(x => Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(day + x.Row.Slug))), StringComparer.Ordinal)
            .Take(Math.Min(count, MostInFeeds)).ToList();
        var ids = rows.Select(x => x.Row.Id).ToList();
        var covers = (await db.RestaurantPhotos.AsNoTracking().Where(x => x.IsCover && ids.Contains(x.RestaurantId)).ToListAsync(token))
            .ToDictionary(x => x.RestaurantId);
        return [.. rows.Select(x => new RestaurantCard(x.Row.Slug, x.Row.Name, x.Row.Cuisine, x.Row.Summary, x.Row.Area, x.Row.PriceRange, x.Open)
            { Cover = covers.TryGetValue(x.Row.Id, out var cover) ? Picture(x.Row.Slug, cover) : null, Note = Say(x.Row) })];
    }

    public async Task<RestaurantPage?> One(string slug, CancellationToken token)
    {
        // An old address belongs to the restaurant that had it and never to a later one (L2-376 criterion 2).
        var id = await db.RestaurantSlugs.AsNoTracking().Where(x => x.Slug == slug).Select(x => (Guid?)x.RestaurantId).SingleOrDefaultAsync(token);
        if (id is null) return null;
        var row = await db.Restaurants.AsNoTracking().SingleOrDefaultAsync(x => x.Id == id && x.Status == RestaurantRules.Published, token);
        if (row is null) return null;
        var hours = Hours(row);
        return new(row.Slug, row.Name, row.Cuisine, row.Summary, row.Description, row.Address, row.Latitude, row.Longitude, row.Area,
            row.TimeZone, row.PriceRange, row.Website, row.Phone, row.BookingLink,
            JsonSerializer.Deserialize<string[]>(row.FamilyDetails, Json) ?? [], JsonSerializer.Deserialize<string[]>(row.DietaryOptions, Json) ?? [],
            OpeningHours.Week(hours), Open(row))
        {
            Note = Say(row),
            Photos = [.. (await db.RestaurantPhotos.AsNoTracking().Where(x => x.RestaurantId == row.Id).ToListAsync(token))
                .OrderByDescending(x => x.IsCover).ThenBy(x => x.Position).Select(x => Picture(row.Slug, x))]
        };
    }

    /// <summary>L2-377 criterion 4: a photo comes only from Oggio's own address.</summary>
    public async Task<AdminPhoto?> Photo(string slug, Guid photoId, CancellationToken token)
    {
        var page = await One(slug, token);
        if (page is null) return null;
        var id = await db.RestaurantSlugs.AsNoTracking().Where(x => x.Slug == slug).Select(x => x.RestaurantId).SingleAsync(token);
        return await db.RestaurantPhotos.AnyAsync(x => x.Id == photoId && x.RestaurantId == id, token)
            ? await db.AdminPhotos.AsNoTracking().SingleOrDefaultAsync(x => x.Id == photoId, token) : null;
    }

    private static RestaurantPicture Picture(string slug, RestaurantPhotoRow photo) =>
        new($"/api/restaurants/{slug}/photos/{photo.Id:N}", photo.Alt, photo.Origin == "generated" ? true : null);

    private static bool Same(string a, string b) => string.Equals(a.Trim(), b.Trim(), StringComparison.OrdinalIgnoreCase);

    private static OpeningPeriod[] Hours(RestaurantRow row) => JsonSerializer.Deserialize<OpeningPeriod[]>(row.Hours, Json) ?? [];

    private string Say(RestaurantRow row)
    {
        var zone = TimeZoneInfo.TryFindSystemTimeZoneById(row.TimeZone, out var found) ? found : TimeZoneInfo.Utc;
        return OpeningHours.Note(Hours(row), TimeZoneInfo.ConvertTime(clock.GetUtcNow(), zone).DateTime);
    }

    private bool Open(RestaurantRow row)
    {
        var zone = TimeZoneInfo.TryFindSystemTimeZoneById(row.TimeZone, out var found) ? found : TimeZoneInfo.Utc;
        return OpeningHours.IsOpen(Hours(row), TimeZoneInfo.ConvertTime(clock.GetUtcNow(), zone).DateTime);
    }
}
