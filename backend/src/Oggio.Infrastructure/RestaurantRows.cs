namespace Oggio.Infrastructure;

/// <summary>L2-373: a restaurant. It has no start, end or expiry: only its status and its weekly hours matter.</summary>
public sealed class RestaurantRow
{
    public Guid Id { get; set; }
    public required string Slug { get; set; }
    public required string Name { get; set; }
    public string Cuisine { get; set; } = "";
    public string Summary { get; set; } = "";
    public string Description { get; set; } = "";
    public string Address { get; set; } = "";
    public double? Latitude { get; set; }
    public double? Longitude { get; set; }
    public string Area { get; set; } = "";
    public string TimeZone { get; set; } = "America/Toronto";
    public int? PriceRange { get; set; }
    public string Website { get; set; } = "";
    public string Phone { get; set; } = "";
    public string BookingLink { get; set; } = "";
    /// <summary>draft, published or closed.</summary>
    public required string Status { get; set; }
    /// <summary>JSON lists, so adding a detail is not a migration.</summary>
    public string FamilyDetails { get; set; } = "[]";
    public string DietaryOptions { get; set; } = "[]";
    public string Hours { get; set; } = "[]";
    // UTC ticks, so both database providers can compare them.
    public long UpdatedTicks { get; set; }
    public string UpdatedBy { get; set; } = "";
}

/// <summary>L2-376 criterion 2: every address a restaurant has had. An address belongs to one restaurant for good.</summary>
public sealed class RestaurantSlugRow
{
    public required string Slug { get; set; }
    public Guid RestaurantId { get; set; }
}

/// <summary>L2-377: a restaurant's photo. The bytes are an <see cref="AdminPhoto"/> with the same ID, as an event's are.</summary>
public sealed class RestaurantPhotoRow
{
    public Guid Id { get; set; }
    public Guid RestaurantId { get; set; }
    public int Position { get; set; }
    public bool IsCover { get; set; }
    public string Alt { get; set; } = "";
    /// <summary>upload or generated. A generated photo is labelled "Illustration" for families (L2-367).</summary>
    public required string Origin { get; set; }
    public string Model { get; set; } = "";
    public string Prompt { get; set; } = "";
}
