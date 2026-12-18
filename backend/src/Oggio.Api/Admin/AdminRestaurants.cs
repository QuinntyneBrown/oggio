using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Oggio.Domain;
using Oggio.Infrastructure;

namespace Oggio.Api;

public sealed record RestaurantRowView(Guid Id, string Slug, string Name, string Cuisine, string Area, int? PriceRange, string Status, DateTimeOffset UpdatedAt);

public sealed record RestaurantView(Guid Id, string Slug, string Status, string Name, string Cuisine, string Summary, string Description,
    string Address, double? Latitude, double? Longitude, string Area, string TimeZone, int? PriceRange, string Website, string Phone,
    string BookingLink, string[] FamilyDetails, string[] DietaryOptions, OpeningPeriod[] Hours, string UpdatedBy, DateTimeOffset UpdatedAt);

/// <summary>Something the editor must fix, one message each (L2-374 criterion 3).</summary>
public sealed class RestaurantProblems(IReadOnlyList<string> problems) : Exception("The restaurant has problems.")
{
    public IReadOnlyList<string> Problems { get; } = problems;
}

/// <summary>A draft that is not ready to publish (L2-374 criterion 4).</summary>
public sealed class RestaurantIncomplete(IReadOnlyList<string> missing) : Exception("The restaurant is missing details.")
{
    public IReadOnlyList<string> Missing { get; } = missing;
}

/// <summary>L2-373, L2-374: the Oggio team keeps restaurants.</summary>
public sealed class AdminRestaurants(FamilyDb db, AdminDirectory directory, TimeProvider clock)
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    public async Task<RestaurantRowView[]> List(CancellationToken token)
    {
        var rows = await db.Restaurants.AsNoTracking().ToListAsync(token);
        return [.. rows.OrderBy(x => x.Name, StringComparer.OrdinalIgnoreCase).Select(x => new RestaurantRowView(
            x.Id, x.Slug, x.Name, x.Cuisine, x.Area, x.PriceRange, x.Status, new DateTimeOffset(x.UpdatedTicks, TimeSpan.Zero)))];
    }

    public async Task<RestaurantView?> Read(Guid id, CancellationToken token) =>
        await db.Restaurants.AsNoTracking().SingleOrDefaultAsync(x => x.Id == id, token) is { } row ? View(row) : null;

    public async Task<RestaurantView> Create(RestaurantDetails details, CancellationToken token)
    {
        var problems = RestaurantRules.Problems(details);
        if (problems.Count > 0) throw new RestaurantProblems(problems);
        var slug = await Slug(details, null, token);
        var row = new RestaurantRow { Id = Guid.NewGuid(), Slug = slug, Name = details.Name!.Trim(), Status = RestaurantRules.Draft };
        Fill(row, details);
        db.Restaurants.Add(row);
        db.RestaurantSlugs.Add(new() { Slug = slug, RestaurantId = row.Id });
        await db.SaveChangesAsync(token);
        return View(row);
    }

    public async Task<RestaurantView?> Update(Guid id, RestaurantDetails details, CancellationToken token)
    {
        var row = await db.Restaurants.SingleOrDefaultAsync(x => x.Id == id, token);
        if (row is null) return null;
        var problems = RestaurantRules.Problems(details);
        if (problems.Count > 0) throw new RestaurantProblems(problems);
        var slug = string.IsNullOrWhiteSpace(details.Slug) ? row.Slug : await Slug(details, id, token);
        if (slug != row.Slug)
        {
            row.Slug = slug;
            // The old link stays in RestaurantSlugs, so it still opens this restaurant (L2-376 criterion 2).
            if (!await db.RestaurantSlugs.AnyAsync(x => x.Slug == slug, token)) db.RestaurantSlugs.Add(new() { Slug = slug, RestaurantId = id });
        }
        row.Name = details.Name!.Trim();
        Fill(row, details);
        await db.SaveChangesAsync(token);
        return View(row);
    }

    /// <summary>Moves a restaurant between draft, published and closed. Only a complete draft is published.</summary>
    public async Task<RestaurantView?> Change(Guid id, string status, CancellationToken token)
    {
        var row = await db.Restaurants.SingleOrDefaultAsync(x => x.Id == id, token);
        if (row is null) return null;
        if (status == RestaurantRules.Published)
        {
            var missing = RestaurantRules.Missing(Details(row));
            if (missing.Count > 0) throw new RestaurantIncomplete(missing);
        }
        row.Status = status;
        Stamp(row);
        await db.SaveChangesAsync(token);
        return View(row);
    }

    public async Task<bool> Remove(Guid id, CancellationToken token)
    {
        var row = await db.Restaurants.SingleOrDefaultAsync(x => x.Id == id, token);
        if (row is null) return false;
        db.Restaurants.Remove(row);
        await db.SaveChangesAsync(token);
        return true;
    }

    // A derived address takes the next free number. One the editor typed must be free, because another restaurant has used it.
    private async Task<string> Slug(RestaurantDetails details, Guid? own, CancellationToken token)
    {
        async Task<bool> Taken(string slug) => await db.RestaurantSlugs.AnyAsync(x => x.Slug == slug && x.RestaurantId != own, token);
        if (!string.IsNullOrWhiteSpace(details.Slug))
            return await Taken(details.Slug) ? throw new RestaurantProblems(["Another restaurant has used that link."]) : details.Slug;
        var stem = RestaurantRules.Slugify(details.Name!);
        if (stem.Length == 0) throw new RestaurantProblems(["The name needs letters or digits to make a link from."]);
        var slug = stem;
        for (var number = 2; await Taken(slug); number++) slug = $"{stem}-{number}";
        return slug;
    }

    private void Fill(RestaurantRow row, RestaurantDetails details)
    {
        row.Cuisine = details.Cuisine?.Trim() ?? "";
        row.Summary = details.Summary?.Trim() ?? "";
        row.Description = details.Description?.Trim() ?? "";
        row.Address = details.Address?.Trim() ?? "";
        row.Latitude = details.Latitude;
        row.Longitude = details.Longitude;
        row.Area = details.Area?.Trim() ?? "";
        row.TimeZone = string.IsNullOrWhiteSpace(details.TimeZone) ? "America/Toronto" : details.TimeZone;
        row.PriceRange = details.PriceRange;
        row.Website = details.Website?.Trim() ?? "";
        row.Phone = details.Phone?.Trim() ?? "";
        row.BookingLink = details.BookingLink?.Trim() ?? "";
        row.FamilyDetails = JsonSerializer.Serialize(details.FamilyDetails ?? [], Json);
        row.DietaryOptions = JsonSerializer.Serialize(details.DietaryOptions ?? [], Json);
        row.Hours = JsonSerializer.Serialize(details.Hours ?? [], Json);
        Stamp(row);
    }

    private void Stamp(RestaurantRow row)
    {
        row.UpdatedTicks = clock.GetUtcNow().UtcTicks;
        row.UpdatedBy = directory.Me.Email;
    }

    internal static RestaurantDetails Details(RestaurantRow row) => new(row.Name, row.Slug, row.Cuisine, row.Summary, row.Description,
        row.Address, row.Latitude, row.Longitude, row.Area, row.TimeZone, row.PriceRange, row.Website, row.Phone, row.BookingLink,
        JsonSerializer.Deserialize<string[]>(row.FamilyDetails, Json), JsonSerializer.Deserialize<string[]>(row.DietaryOptions, Json),
        JsonSerializer.Deserialize<OpeningPeriod[]>(row.Hours, Json));

    private static RestaurantView View(RestaurantRow row)
    {
        var details = Details(row);
        return new(row.Id, row.Slug, row.Status, row.Name, row.Cuisine, row.Summary, row.Description, row.Address, row.Latitude,
            row.Longitude, row.Area, row.TimeZone, row.PriceRange, row.Website, row.Phone, row.BookingLink, details.FamilyDetails!,
            details.DietaryOptions!, details.Hours!, row.UpdatedBy, new DateTimeOffset(row.UpdatedTicks, TimeSpan.Zero));
    }
}
