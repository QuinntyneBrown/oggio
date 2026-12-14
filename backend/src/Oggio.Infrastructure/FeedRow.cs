namespace Oggio.Infrastructure;

public class FeedRow
{
    public required string Id { get; set; }
    // A cheap revision for the web process. Rows written before this column are read in full.
    public DateTimeOffset? CheckedAt { get; set; }
    public string? Health { get; set; }
    public required string Data { get; set; }
}
