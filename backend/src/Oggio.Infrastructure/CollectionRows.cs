namespace Oggio.Infrastructure;

/// <summary>
/// L2-340 criterion 1: one address that asked for one collection's emails. It belongs to the address and to no account.
/// Nothing else is kept: no name, household, IP address or browser.
/// </summary>
public sealed class CollectionSubscriptionRow
{
    public Guid Id { get; set; }
    public Guid CollectionId { get; set; }
    /// <summary>Trimmed and in lower case.</summary>
    public required string Email { get; set; }
    /// <summary>The keyed hash that "Stop all Oggio emails" keeps, so a stop finds this row without the address.</summary>
    public required string AddressHash { get; set; }
    /// <summary>The page it came from. With the time it was confirmed, this is the consent (L2-340 criterion 2).</summary>
    public required string SourcePage { get; set; }
    // UTC ticks, so both database providers can compare them.
    public long SignedUpTicks { get; set; }
    /// <summary>When the last confirmation email was asked for. Its link works for 7 days from then.</summary>
    public long ConfirmSentTicks { get; set; }
    public long? ConfirmedTicks { get; set; }
    public long? LastSentTicks { get; set; }
}

/// <summary>L2-337 criterion 3: one email to one subscriber on one Toronto date. It goes when its subscription does.</summary>
public sealed class CollectionSendRow
{
    public const string Confirm = "confirm";
    public Guid Id { get; set; }
    public Guid SubscriptionId { get; set; }
    public required string Kind { get; set; }
    public DateOnly Date { get; set; }
    public required string State { get; set; }
    public int Attempts { get; set; }
    public long CreatedTicks { get; set; }
    public long? NextAttemptTicks { get; set; }
    public long? EndedTicks { get; set; }
}
