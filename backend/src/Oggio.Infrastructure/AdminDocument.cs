namespace Oggio.Infrastructure;

// Keep editorial metadata separate from households and public feeds. A version
// protects read-modify-write operations across all API replicas.
public sealed class AdminDocument
{
    public required string Id { get; set; }
    public required string Data { get; set; }
    public Guid Version { get; set; }
}

// Loading the admin list or a public pick must never fetch every image.
public sealed class AdminPhoto
{
    public required Guid Id { get; set; }
    public required byte[] Bytes { get; set; }
    public required string ContentType { get; set; }
}
