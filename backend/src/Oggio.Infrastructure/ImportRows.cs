namespace Oggio.Infrastructure;

// L2-267, L2-268: one accepted upload. Its file arrives in parts, each under the request limit,
// and stays out of the catalogue until an import is confirmed.
public sealed class ImportRun
{
    public required string Id { get; set; }
    public required string Actor { get; set; }
    public Guid RequestId { get; set; }
    public required string FileName { get; set; }
    public required string Destination { get; set; }
    public int Length { get; set; }
    public int Received { get; set; }
    public required string Status { get; set; }
    public int? Rows { get; set; }
    public string? Error { get; set; }
    public long CreatedTicks { get; set; }
    public Guid Version { get; set; }
}

public sealed class ImportPart
{
    public required string RunId { get; set; }
    public int Start { get; set; }
    public required byte[] Bytes { get; set; }
}
