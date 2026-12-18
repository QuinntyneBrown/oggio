namespace Oggio.Domain;

public record FeedSnapshot(string Source, DateTimeOffset CheckedAt, string? Tag, DateTimeOffset? Modified, Listing[] Listings)
{
    // A publisher can return 304 for a feed that has stopped updating.
    public DateTimeOffset? GeneratedAt { get; init; }
    public string? Mapping { get; init; }
    public DetailChecks? Details { get; init; }
    // An operator supplied these facts. Any evidence from an event's page travels with its listing.
    [System.Text.Json.Serialization.JsonIgnore]
    public bool Imported { get; init; }
    public DateTimeOffset AsOf() => GeneratedAt is { } sent && sent < CheckedAt ? sent : CheckedAt;
}

public record DetailChecks(Dictionary<string, DateTimeOffset> Attempts, int Failed, int Deferred)
{
    public const int MaxPending = 512;
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public ServiceHours? Hours { get; init; }

    // Details deliberately retained at their original check time.
    public int Reused { get; init; }
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    public int SkippedEmpty { get; init; }
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    public int MissingAudiences { get; init; }
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public PendingSchedule[]? PendingAudience { get; init; }
    public Dictionary<string, PageValidator>? Validators { get; init; }

    // A schedule may link several performances on one page. Other publishers
    // route every programme through a single endpoint keyed by its query.
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    public bool IncludeQuery { get; init; }

    public string Key(Uri page) => IncludeQuery ? page.PathAndQuery : page.AbsolutePath;

    /// <summary>The page was checked at some time and its audience limit has not passed. Its age decides nothing (L2-390).</summary>
    public bool Evidence(Uri page, DateTimeOffset now)
    {
        var key = Key(page);
        return Attempts.TryGetValue(key, out var at) && at <= now && !(Validators?.GetValueOrDefault(key)?.AudienceUntil <= now);
    }

    /// <summary>Checked in the last 48 hours. Only the job asks, to decide whether to fetch the page again.</summary>
    public bool Fresh(Uri page, DateTimeOffset now)
    {
        var key = Key(page);
        return Attempts.TryGetValue(key, out var at) && Verification.Fresh(at, now) &&
            !(Validators?.GetValueOrDefault(key)?.AudienceUntil <= now);
    }

    public bool SamePage(Uri expected, string address)
    {
        var actual = new Uri(address);
        return expected.GetLeftPart(UriPartial.Authority) == actual.GetLeftPart(UriPartial.Authority)
            && Key(expected) == Key(actual);
    }
}

public record PageValidator(string Identity, string? Tag, DateTimeOffset? Modified)
{
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    public int EmptyReads { get; init; }
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public string? AudienceDigest { get; init; }
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public DateTimeOffset? AudienceUntil { get; init; }
}

// Timetable evidence only. No age, price, location coordinates or ranking
// fields. A missing audience cannot implicitly become an all-ages event.
public record PendingSchedule(string Title, string Venue, DateTimeOffset Start, DateTimeOffset End, string Url);

public record ServiceHours(DateTimeOffset CheckedAt, VenueClosure[] Closures);

public record VenueClosure(string Venue, DateTimeOffset From, DateTimeOffset? Until)
{
    public bool Overlaps(Listing item) => Venue == item.Venue &&
        (Until == null || item.Start < Until) && (item.UnknownEnd ? item.Start >= From : item.End > From);
}
