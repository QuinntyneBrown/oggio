namespace Oggio.Domain;

public record Listing(string Title, DateTimeOffset Start, DateTimeOffset End, string Venue, double Latitude, double Longitude, string Url, decimal? Price, int MinAge, int MaxAge, string[] Interests, DateTimeOffset? VerifiedAt, int Sources = 1, bool Sample = false, bool UnknownEnd = false, string? ImagePath = null);
