namespace Oggio.Infrastructure;

/// <summary>What this database approves for imports. A file can never grant any of it.</summary>
public sealed class TransferSourceRow
{
    public required string Id { get; set; }
    public required string Url { get; set; }
    public string? FormerUrl { get; set; }
    public required string Format { get; set; }
    public bool Active { get; set; }
    public bool Approved { get; set; }
    // Permission to publish an imported local calendar in production.
    public bool Published { get; set; }
    public bool Managed { get; set; }
    public Guid Revision { get; set; }
}
