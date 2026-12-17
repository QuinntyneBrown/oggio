namespace Oggio.Infrastructure;

// L2-286, L2-287: one email address an account saved. A household member keeps its slot and takes its
// name from the household. Anyone else has a name here.
public sealed class ShareContactRow
{
    public Guid Id { get; set; }
    public Guid AccountId { get; set; }
    /// <summary>The household slot ("partner" or a child's), or null for anyone else.</summary>
    public string? Member { get; set; }
    public string? Name { get; set; }
    public required string Email { get; set; }
}

// L2-288, L2-291: one email to one person. The name, address and note are cleared when it finishes.
public sealed class ShareRow
{
    public Guid Id { get; set; }
    public Guid AccountId { get; set; }
    /// <summary>The SHA-256 of the request's Idempotency-Key. With the position it stops a retry adding a second email.</summary>
    public required string Key { get; set; }
    public int Position { get; set; }
    public required string Kind { get; set; }
    public required string EventId { get; set; }
    public string? Name { get; set; }
    public string? Email { get; set; }
    public string? Note { get; set; }
    public required string State { get; set; }
    public int Attempts { get; set; }
    // UTC ticks, so both database providers can compare them.
    public long CreatedTicks { get; set; }
    public long? NextAttemptTicks { get; set; }
    public long? EndedTicks { get; set; }
}

// L2-290: someone who wants no more share emails. The address is kept only as a keyed hash.
public sealed class ShareStopRow
{
    public required string AddressHash { get; set; }
    /// <summary>The account that may no longer write to them, or an empty ID for every account.</summary>
    public Guid AccountId { get; set; }
    public DateTimeOffset StoppedAt { get; set; }
}
