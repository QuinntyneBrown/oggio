namespace Oggio.Domain;

public record FeedSnapshot(string Source, DateTimeOffset CheckedAt, string? Tag, DateTimeOffset? Modified, Listing[] Listings)
{
    // A publisher can return 304 for a feed that has stopped updating.
    public DateTimeOffset? GeneratedAt { get; init; }
    public string? Mapping { get; init; }
    public DetailChecks? Details { get; init; }
    public DateTimeOffset AsOf() => GeneratedAt is { } sent && sent < CheckedAt ? sent : CheckedAt;
}

public record DetailChecks(Dictionary<string, DateTimeOffset> Attempts, int Failed, int Deferred)
{
    public Dictionary<string, PageValidator>? Validators { get; init; }
}

public record PageValidator(string Identity, string? Tag, DateTimeOffset? Modified);
