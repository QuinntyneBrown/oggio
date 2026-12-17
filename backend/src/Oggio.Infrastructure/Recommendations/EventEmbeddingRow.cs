using Microsoft.Data.SqlTypes;

namespace Oggio.Infrastructure.Recommendations;

/// <summary>
/// One event's embedding (L2-318). Azure SQL keeps the vector as <c>VECTOR(1536)</c> and compares it there. SQLite keeps
/// the same floats as a blob. Times are UTC ticks, which both databases compare as numbers.
/// </summary>
public sealed class EventEmbeddingRow
{
    public required string EventId { get; set; }
    public required string Model { get; set; }
    /// <summary>The SHA-256 of the text the vector was made from.</summary>
    public required string TextHash { get; set; }
    public long StartTicks { get; set; }
    public double Latitude { get; set; }
    public double Longitude { get; set; }
    public required SqlVector<float> Vector { get; set; }
    /// <summary>When this row last changed, so a replica can tell that its copy is old.</summary>
    public long ChangedTicks { get; set; }
}
