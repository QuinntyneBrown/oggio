namespace Oggio.Infrastructure;

// L2-189, L2-194: the send log. One row for an account, a kind of email and a local date.
public sealed class EmailSendRow
{
    public Guid AccountId { get; set; }
    public required string Kind { get; set; }
    /// <summary>The household's date, as yyyy-MM-dd.</summary>
    public required string LocalDate { get; set; }
    public required string State { get; set; }
}

public static class EmailSendState
{
    public const string Queued = "queued", Sending = "sending", Retry = "retry", Sent = "sent", Skipped = "skipped", Failed = "failed";
}

/// <summary>One of 100 reusable rate-limit slots. No message or recipient is associated with it.</summary>
public sealed class MailSlotRow
{
    public int Id { get; set; }
    public long UsedAtTicks { get; set; }
}
