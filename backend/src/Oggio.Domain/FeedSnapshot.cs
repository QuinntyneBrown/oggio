namespace Oggio.Domain;

public record FeedSnapshot(string Source, DateTimeOffset CheckedAt, string? Tag, DateTimeOffset? Modified, Listing[] Listings);
