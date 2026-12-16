namespace Oggio.Infrastructure;

// L2-191: what an account was pushed on one local date: the lead pick's public key and how many.
public sealed class PushSendRow
{
    public Guid AccountId { get; set; }
    /// <summary>The household's date, as yyyy-MM-dd.</summary>
    public required string LocalDate { get; set; }
    public required string PickKey { get; set; }
    public int Count { get; set; }
}
