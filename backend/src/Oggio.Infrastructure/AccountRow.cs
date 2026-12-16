namespace Oggio.Infrastructure;

// L2-165: only what Google gives for recognition. No token, locale or image file is kept.
public sealed class AccountRow
{
    public Guid Id { get; set; }
    /// <summary>Google's subject identifier. It never leaves the server.</summary>
    public required string Subject { get; set; }
    public required string Email { get; set; }
    public required string Name { get; set; }
    public string? PictureUrl { get; set; }
    /// <summary>The household this account opens on every browser, or null until one is attached.</summary>
    public string? HouseholdId { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset LastSignInAt { get; set; }
    // L2-187, L2-193: every email is off until the family turns it on, which records their consent.
    public bool EmailPick { get; set; }
    public DateTimeOffset? EmailPickConsentAt { get; set; }
    /// <summary>The local time of the morning email.</summary>
    public string EmailTime { get; set; } = "07:00";
    public bool WeeklyLookAhead { get; set; }
    public DateTimeOffset? WeeklyLookAheadConsentAt { get; set; }
}

// L2-162, L2-200: one signed-in browser. The id is the SHA-256 of its cookie value.
public sealed class AccountSessionRow
{
    public required string Id { get; set; }
    public Guid AccountId { get; set; }
    public required string Device { get; set; }
    public string? City { get; set; }
    public DateTimeOffset SignedInAt { get; set; }
    public DateTimeOffset LastActiveAt { get; set; }
    public DateTimeOffset? EndedAt { get; set; }
    public string? EndReason { get; set; }
}

// L2-171, L2-188: the session owns the subscription. The endpoint is case-sensitive even
// on a database whose default collation is not, so use its SHA-256 as the unique key.
public sealed class PushSubscriptionRow
{
    public required string Id { get; set; }
    public required string SessionId { get; set; }
    public required string Endpoint { get; set; }
    public required string P256Dh { get; set; }
    public required string Auth { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
}

// L2-161: one sign-in attempt, used once. The id is the SHA-256 of its state.
public sealed class AuthAttemptRow
{
    public required string Id { get; set; }
    /// <summary>The SHA-256 of the browser's short-lived auth cookie.</summary>
    public required string Browser { get; set; }
    public required string Nonce { get; set; }
    public required string Verifier { get; set; }
    public bool SignUp { get; set; }
    public string? ReturnTo { get; set; }
    /// <summary>Unix seconds, so both database providers can compare it.</summary>
    public long Expires { get; set; }
    public bool Used { get; set; }
}

// L2-157: a verified Google identity with no account, held while the visitor decides.
// The id is the SHA-256 of the browser's auth cookie.
public sealed class PendingIdentityRow
{
    public required string Id { get; set; }
    public required string Subject { get; set; }
    public required string Email { get; set; }
    public required string Name { get; set; }
    public string? PictureUrl { get; set; }
    public string? ReturnTo { get; set; }
    public long Expires { get; set; }
}

// L2-160: lets a browser that signed in keep opening the account's household after it signs out.
// The id is the SHA-256 of that browser's household cookie.
public sealed class HouseholdKeyRow
{
    public required string Id { get; set; }
    public required string HouseholdId { get; set; }
}

// L2-213: one request for the account's data. The file is stored encrypted and the link token only as its hash.
public sealed class ExportRow
{
    public Guid Id { get; set; }
    public Guid AccountId { get; set; }
    public required string Status { get; set; }
    public DateTimeOffset RequestedAt { get; set; }
    public int Attempts { get; set; }
    public DateTimeOffset? NextAttemptAt { get; set; }
    public DateTimeOffset? ReadyAt { get; set; }
    public DateTimeOffset? EndedAt { get; set; }
    public string? TokenHash { get; set; }
    public byte[]? File { get; set; }
    public string? FileName { get; set; }
    public int Size { get; set; }
}

// L2-218.6–7. Two disjoint key spaces share the existing deletion table and grants.
// A retry key is always a 64-character SHA-256 hex digest. A recovery marker contains
// only an internal ID and time, and can never be looked up using an HTTP retry key.
public sealed class DeletionKeyRow
{
    public const string AccountPrefix = "account:";
    public static readonly TimeSpan Retention = TimeSpan.FromDays(35);

    public static DeletionKeyRow ForAccount(Guid id, DateTimeOffset at) =>
        new() { KeyHash = $"{AccountPrefix}{id:N}", DeletedAt = at };

    public bool IsRecovery() => KeyHash.StartsWith(AccountPrefix, StringComparison.Ordinal);


    public required string KeyHash { get; set; }
    public DateTimeOffset DeletedAt { get; set; }
}
