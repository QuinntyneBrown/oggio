namespace Oggio.Infrastructure;

public class FeedRow
{
    public required string Id { get; set; }
    // A cheap revision for the web process. Rows written before this column are read in full.
    public DateTimeOffset? CheckedAt { get; set; }
    public string? Health { get; set; }
    public required string Data { get; set; }
    // Facts an operator imported, each block with its own observation time. Discovery leaves it alone.
    public string? Imported { get; set; }
    // Changes with every write, so a transfer can tell that what it compared is still there.
    public Guid Revision { get; set; } = Guid.NewGuid();
}
