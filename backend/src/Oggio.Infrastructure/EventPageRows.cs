namespace Oggio.Infrastructure;

// L2-298: the last facts of an event that left its source, kept for 30 days so that its page can say it has finished.
// Only the refresh job writes these rows.
public sealed class KeptEventRow
{
    public required string Id { get; set; }
    public required string Data { get; set; }
    public long EndedTicks { get; set; }
}

// L2-304: one optional fact about one event. Nothing in the event's own record points here, so a new kind of
// detail needs no change to it.
public sealed class EventDetailRow
{
    public required string EventId { get; set; }
    public required string Key { get; set; }
    public required string Value { get; set; }
    public required string ChangedBy { get; set; }
    public long ChangedTicks { get; set; }
}
