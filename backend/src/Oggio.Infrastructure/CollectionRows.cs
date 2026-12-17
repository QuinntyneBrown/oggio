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
    public const string Update = "update";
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

/// <summary>
/// When an event joined a published collection (L2-337 criterion 2). It is kept until the event ends, so one that leaves
/// and comes back is not new again.
/// </summary>
public sealed class CollectionMemberRow
{
    public Guid CollectionId { get; set; }
    public required string EventId { get; set; }
    public long JoinedTicks { get; set; }
    public long EndsTicks { get; set; }
}

/// <summary>One collection's update on one Toronto date, planned once however many servers run.</summary>
public sealed class CollectionMailingRow
{
    public Guid CollectionId { get; set; }
    public DateOnly Date { get; set; }
    /// <summary>When its events were read.</summary>
    public long PlannedTicks { get; set; }
    /// <summary>How many subscribers had something new.</summary>
    public int Emails { get; set; }
    public required string Headline { get; set; }
    public required string Intro { get; set; }
    /// <summary>When that headline and intro were written. They are for one mailing only (L2-339 criterion 5).</summary>
    public long? WordsTicks { get; set; }
}
