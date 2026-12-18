using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Oggio.Domain;
using Oggio.Infrastructure;

namespace Oggio.Api;

/// <summary>What a restaurant card needs (L2-375 criterion 1). No status, editor or draft detail.</summary>
public sealed record RestaurantCard(string Slug, string Name, string Cuisine, string Summary, string Area, int? PriceRange, bool OpenNow);

public sealed record RestaurantPage(string Slug, string Name, string Cuisine, string Summary, string Description, string Address,
    double? Latitude, double? Longitude, string Area, string TimeZone, int? PriceRange, string Website, string Phone, string BookingLink,
    string[] FamilyDetails, string[] DietaryOptions, OpeningDay[] Hours, bool OpenNow);

/// <summary>L2-375, L2-376: published restaurants for anyone. A draft, an unpublished or a closed restaurant is absent.</summary>
public sealed class PublicRestaurants(FamilyDb db, TimeProvider clock)
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    public async Task<RestaurantCard[]> List(string? area, string? cuisine, int? price, bool openNow, CancellationToken token)
    {
        var rows = await db.Restaurants.AsNoTracking().Where(x => x.Status == RestaurantRules.Published).ToListAsync(token);
        var shown = rows.Where(x => string.IsNullOrWhiteSpace(area) || Same(x.Area, area))
            .Where(x => string.IsNullOrWhiteSpace(cuisine) || Same(x.Cuisine, cuisine))
            .Where(x => price is null || x.PriceRange == price)
            .Select(x => (Row: x, Open: Open(x)))
            .Where(x => !openNow || x.Open)
            .OrderBy(x => x.Row.Name, StringComparer.OrdinalIgnoreCase);
        return [.. shown.Select(x => new RestaurantCard(x.Row.Slug, x.Row.Name, x.Row.Cuisine, x.Row.Summary, x.Row.Area, x.Row.PriceRange, x.Open))];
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
            OpeningHours.Week(hours), Open(row));
    }

    private static bool Same(string a, string b) => string.Equals(a.Trim(), b.Trim(), StringComparison.OrdinalIgnoreCase);

    private static OpeningPeriod[] Hours(RestaurantRow row) => JsonSerializer.Deserialize<OpeningPeriod[]>(row.Hours, Json) ?? [];

    private bool Open(RestaurantRow row)
    {
        var zone = TimeZoneInfo.TryFindSystemTimeZoneById(row.TimeZone, out var found) ? found : TimeZoneInfo.Utc;
        return OpeningHours.IsOpen(Hours(row), TimeZoneInfo.ConvertTime(clock.GetUtcNow(), zone).DateTime);
    }
}
