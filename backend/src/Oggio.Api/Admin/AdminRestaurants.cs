using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Oggio.Domain;
using Oggio.Infrastructure;
using Oggio.Infrastructure.Images;

namespace Oggio.Api;

public sealed record RestaurantRowView(Guid Id, string Slug, string Name, string Cuisine, string Area, int? PriceRange, string Status, DateTimeOffset UpdatedAt)
{
    /// <summary>The tags staff gave the restaurant (L2-392 criterion 5). Admin only.</summary>
    public string[] Tags { get; init; } = [];
    /// <summary>How many photos it has; 0 means the list can offer it under Missing a photo (L2-387).</summary>
    public int Photos { get; init; }
    /// <summary>The cover picture's address, or null with none (L2-387).</summary>
    public string? Cover { get; init; }
}

public sealed record RestaurantView(Guid Id, string Slug, string Status, string Name, string Cuisine, string Summary, string Description,
    string Address, double? Latitude, double? Longitude, string Area, string TimeZone, int? PriceRange, string Website, string Phone,
    string BookingLink, string[] FamilyDetails, string[] DietaryOptions, OpeningPeriod[] Hours, string UpdatedBy, DateTimeOffset UpdatedAt)
{
    public RestaurantPhotoView[] Photos { get; init; } = [];
}

public sealed record RestaurantPhotoView(string Id, string Src, string Alt, bool Cover, bool Generated);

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
        var tags = await new ItemTagStore(db, clock).Of(TagRules.Restaurant, token);
        var photos = (await db.RestaurantPhotos.AsNoTracking().GroupBy(x => x.RestaurantId).Select(g => new { g.Key, Count = g.Count() }).ToListAsync(token))
            .ToDictionary(x => x.Key, x => x.Count);
        var covers = (await db.RestaurantPhotos.AsNoTracking().Where(x => x.IsCover).Select(x => new { x.RestaurantId, x.Id }).ToListAsync(token))
            .GroupBy(x => x.RestaurantId).ToDictionary(x => x.Key, x => "/api/admin/photos/" + x.First().Id.ToString("N"));
        return [.. rows.OrderBy(x => x.Name, StringComparer.OrdinalIgnoreCase).Select(x => new RestaurantRowView(
            x.Id, x.Slug, x.Name, x.Cuisine, x.Area, x.PriceRange, x.Status, new DateTimeOffset(x.UpdatedTicks, TimeSpan.Zero))
        {
            Photos = photos.GetValueOrDefault(x.Id),
            Cover = covers.GetValueOrDefault(x.Id),
            Tags = tags.GetValueOrDefault(ItemTagStore.Id(x.Id)) ?? []
        })];
    }

    /// <summary>L2-388 criterion 3: another restaurant with this name at this address, ignoring case and spaces. The admin may carry on.</summary>
    public async Task<RestaurantRowView?> Listed(string name, string address, Guid? except, CancellationToken token)
    {
        static string Plain(string words) => string.Join(' ', words.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)).ToLowerInvariant();
        var (n, a) = (Plain(name), Plain(address));
        if (n.Length == 0 || a.Length == 0) return null;
        var found = (await db.Restaurants.AsNoTracking().ToListAsync(token)).FirstOrDefault(x => x.Id != except && Plain(x.Name) == n && Plain(x.Address) == a);
        return found is null ? null : new(found.Id, found.Slug, found.Name, found.Cuisine, found.Area, found.PriceRange, found.Status, new DateTimeOffset(found.UpdatedTicks, TimeSpan.Zero));
    }

    public async Task<RestaurantView?> Read(Guid id, CancellationToken token) =>
        await db.Restaurants.AsNoTracking().SingleOrDefaultAsync(x => x.Id == id, token) is { } row ? await Viewed(row, token) : null;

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
        return await Viewed(row, token);
    }

    /// <summary>Moves a restaurant between draft, published and closed. Only a complete draft is published.</summary>
    public async Task<RestaurantView?> Change(Guid id, string status, CancellationToken token)
    {
        var row = await db.Restaurants.SingleOrDefaultAsync(x => x.Id == id, token);
        if (row is null) return null;
        if (status == RestaurantRules.Published)
        {
            var missing = RestaurantRules.Missing(Details(row));
            if (await db.RestaurantPhotos.AnyAsync(x => x.RestaurantId == id && x.Alt == "", token)) missing.Add("photo alt text");
            if (missing.Count > 0) throw new RestaurantIncomplete(missing);
        }
        row.Status = status;
        Stamp(row);
        await db.SaveChangesAsync(token);
        return await Viewed(row, token);
    }

    public async Task<bool> Remove(Guid id, CancellationToken token)
    {
        var row = await db.Restaurants.SingleOrDefaultAsync(x => x.Id == id, token);
        if (row is null) return false;
        db.Restaurants.Remove(row);
        // L2-391 criterion 5: its tags go with it.
        await new ItemTagStore(db, clock).Forget(TagRules.Restaurant, ItemTagStore.Id(id), token);
        await db.SaveChangesAsync(token);
        return true;
    }

    /// <summary>L2-377 criterion 1: a checked upload joins the gallery. The first photo is the cover.</summary>
    public Task<RestaurantView?> AddPhoto(Guid id, AdminPhoto photo, CancellationToken token) =>
        AddPhoto(id, photo, "upload", "", "", "", token);

    /// <summary>A generated draft joins the gallery as an upload does. Its photo is already stored (L2-364).</summary>
    public async Task<RestaurantView?> AddGenerated(Guid id, GeneratedImages generated, string? imageId, CancellationToken token)
    {
        if (!await db.Restaurants.AnyAsync(x => x.Id == id, token)) return null;
        var draft = await generated.Take(imageId, "event", token);
        return await AddPhoto(id, null, "generated", draft.Id, draft.Model, draft.Prompt, token, draft.Alt);
    }

    private async Task<RestaurantView?> AddPhoto(Guid id, AdminPhoto? photo, string origin, string draftId, string model, string prompt,
        CancellationToken token, string alt = "")
    {
        var row = await db.Restaurants.SingleOrDefaultAsync(x => x.Id == id, token);
        if (row is null) return null;
        var photos = await db.RestaurantPhotos.Where(x => x.RestaurantId == id).ToListAsync(token);
        var photoId = photo?.Id ?? Guid.ParseExact(draftId, "N");
        if (photo is not null) db.AdminPhotos.Add(photo);
        db.RestaurantPhotos.Add(new() { Id = photoId, RestaurantId = id, Position = photos.Count == 0 ? 0 : photos.Max(x => x.Position) + 1,
            IsCover = photos.Count == 0, Alt = alt, Origin = origin, Model = model, Prompt = prompt });
        Stamp(row);
        await db.SaveChangesAsync(token);
        return await Viewed(row, token);
    }

    /// <summary>Alt text and the cover. Choosing a cover makes the others plain photos.</summary>
    public async Task<RestaurantView?> ChangePhoto(Guid id, Guid photoId, string? alt, bool? cover, CancellationToken token)
    {
        var row = await db.Restaurants.SingleOrDefaultAsync(x => x.Id == id, token);
        var photos = await db.RestaurantPhotos.Where(x => x.RestaurantId == id).ToListAsync(token);
        if (row is null || photos.SingleOrDefault(x => x.Id == photoId) is not { } photo) return null;
        if (alt is not null)
        {
            if (alt.Length > 300) throw new RestaurantProblems(["Alt text is at most 300 characters."]);
            photo.Alt = alt.Trim();
        }
        if (cover == true) foreach (var other in photos) other.IsCover = other.Id == photoId;
        Stamp(row);
        await db.SaveChangesAsync(token);
        return await Viewed(row, token);
    }

    public async Task<RestaurantView?> RemovePhoto(Guid id, Guid photoId, CancellationToken token)
    {
        var row = await db.Restaurants.SingleOrDefaultAsync(x => x.Id == id, token);
        var photos = await db.RestaurantPhotos.Where(x => x.RestaurantId == id).OrderBy(x => x.Position).ToListAsync(token);
        if (row is null || photos.SingleOrDefault(x => x.Id == photoId) is not { } gone) return null;
        db.RestaurantPhotos.Remove(gone);
        // The cover passes to the next photo, so a restaurant with photos always has one.
        if (gone.IsCover && photos.FirstOrDefault(x => x.Id != photoId) is { } next) next.IsCover = true;
        Stamp(row);
        await db.SaveChangesAsync(token);
        return await Viewed(row, token);
    }

    /// <summary>A restaurant's photo, for the admin preview.</summary>
    internal async Task<AdminPhoto?> Photo(Guid photoId, CancellationToken token) =>
        await db.RestaurantPhotos.AnyAsync(x => x.Id == photoId, token)
            ? await db.AdminPhotos.AsNoTracking().SingleOrDefaultAsync(x => x.Id == photoId, token) : null;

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

    private async Task<RestaurantView> Viewed(RestaurantRow row, CancellationToken token) => View(row) with
    {
        Photos = [.. (await db.RestaurantPhotos.AsNoTracking().Where(x => x.RestaurantId == row.Id).ToListAsync(token))
            .OrderBy(x => x.Position).Select(x => new RestaurantPhotoView(x.Id.ToString("N"), "/api/admin/photos/" + x.Id.ToString("N"), x.Alt, x.IsCover, x.Origin == "generated"))]
    };

    private static RestaurantView View(RestaurantRow row)
    {
        var details = Details(row);
        return new(row.Id, row.Slug, row.Status, row.Name, row.Cuisine, row.Summary, row.Description, row.Address, row.Latitude,
            row.Longitude, row.Area, row.TimeZone, row.PriceRange, row.Website, row.Phone, row.BookingLink, details.FamilyDetails!,
            details.DietaryOptions!, details.Hours!, row.UpdatedBy, new DateTimeOffset(row.UpdatedTicks, TimeSpan.Zero));
    }
}
