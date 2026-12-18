namespace Oggio.Infrastructure;

/// <summary>
/// One tag on one event, restaurant or film (L2-391). It is kept beside the item, under the item's ID, so nothing
/// that rewrites the item touches it.
/// </summary>
public sealed class ItemTagRow
{
    /// <summary>event, restaurant or film.</summary>
    public required string Kind { get; set; }
    /// <summary>The event's ID, the restaurant's ID or the film's number.</summary>
    public required string ItemId { get; set; }
    /// <summary>The tag in lower case. Two spellings that differ only by case are one tag.</summary>
    public required string Key { get; set; }
    /// <summary>The tag as first typed, which is how it is shown.</summary>
    public required string Label { get; set; }
    public required string AddedBy { get; set; }
    public long AddedTicks { get; set; }
}
