namespace Oggio.Application.Recommendations;

/// <summary>One event's embedding, with what the nearest-neighbour search filters on before it compares (L2-318).</summary>
public sealed record EventVector(string EventId, string TextHash, DateTimeOffset Start, double Latitude, double Longitude, float[] Vector)
{
    /// <summary>The Azure OpenAI model every stored vector comes from. A vector from another model is made again.</summary>
    public const string Model = "text-embedding-3-small";
    public const int Dimensions = 1536;
}

/// <summary>What is stored for an event, without its vector, so a run can tell whether its text changed.</summary>
public sealed record VectorStamp(string Model, string TextHash);

/// <summary>An event near another, and how alike they are, from −1 to 1.</summary>
public sealed record Neighbour(string EventId, double Similarity);

/// <summary>Events that start after <paramref name="After"/> and lie in the box around a circle of this size.</summary>
public sealed record NearestQuery(DateTimeOffset After, double Latitude, double Longitude, double Kilometres, int Take)
{
    /// <summary>South, north, west and east, in degrees. A box is cheap for a database to filter by.</summary>
    public (double South, double North, double West, double East) Box()
    {
        var latitude = Kilometres / 111.0;
        var longitude = Kilometres / (111.32 * Math.Max(Math.Cos(Latitude * Math.PI / 180), 0.01));
        return (Latitude - latitude, Latitude + latitude, Longitude - longitude, Longitude + longitude);
    }
}

/// <summary>Where events' vectors are kept: Azure SQL's VECTOR(1536) in production, a blob in SQLite (L2-318).</summary>
public interface IEventVectors
{
    /// <summary>The event's vector from the current model, if it has one.</summary>
    Task<float[]?> Find(string eventId, CancellationToken token);
    /// <summary>The nearest stored events, most alike first, then the soonest, then by ID.</summary>
    Task<Neighbour[]> Nearest(float[] vector, NearestQuery query, CancellationToken token);
    /// <summary>What is stored for every event, by its ID.</summary>
    Task<Dictionary<string, VectorStamp>> Stamps(CancellationToken token);
    /// <summary>A stored vector of the current model for each of these text hashes that has one.</summary>
    Task<Dictionary<string, float[]>> ByHash(IReadOnlyCollection<string> hashes, CancellationToken token);
    /// <summary>Adds or replaces these events' vectors.</summary>
    Task Save(IReadOnlyCollection<EventVector> vectors, CancellationToken token);
    Task Remove(IReadOnlyCollection<string> eventIds, CancellationToken token);
}

/// <summary>Turns public event text into vectors. Only event text is ever sent (L2-323).</summary>
public interface IEmbeddings
{
    /// <summary>One vector for each text, in the same order.</summary>
    Task<float[][]> Embed(IReadOnlyList<string> texts, CancellationToken token);
}

/// <summary>Which engine a host registers (L2-318 criterion 11).</summary>
public static class RecommendationSettings
{
    public const string Vector = "vector", Points = "points";

    /// <param name="production">A host with an Azure SQL connection string.</param>
    /// <param name="engine"><c>Recommendations:Engine</c>, for local runs only.</param>
    /// <param name="endpoint"><c>Embeddings:Endpoint</c>, the Azure OpenAI account.</param>
    public static string Choose(bool production, string? engine, string? endpoint)
    {
        if (production) return Vector;
        if (string.Equals(engine, Points, StringComparison.OrdinalIgnoreCase)) return Points;
        if (string.Equals(engine, Vector, StringComparison.OrdinalIgnoreCase)) return Vector;
        return string.IsNullOrWhiteSpace(endpoint) ? Points : Vector;
    }
}
