using System.Data.Common;
using Oggio.Domain;

namespace Oggio.Application.Recommendations;

/// <summary>
/// An event's nearest upcoming neighbours by the cosine similarity of their embeddings (L2-318). The database answers
/// "nearest", and the household's rules run on those only. Production's only engine.
/// </summary>
/// <param name="embeddings">Present when the host may call Azure OpenAI, to embed an event that has no vector yet.</param>
public sealed class VectorRecommendationEngine(RecommendationCandidates candidates, IEventVectors vectors, TimeProvider clock,
    IEmbeddings? embeddings = null) : IRecommendationEngine
{
    public const string Name = "vector-events-v2";
    /// <summary>How many of the nearest are read, and how many once more when too few of them are allowed.</summary>
    public const int First = 100, Wider = 300, Enough = 10;

    public string Model => Name;

    public async Task<Recommendation[]> Recommend(string eventId, RecommendationFilter filter, int limit, CancellationToken token)
    {
        if (await candidates.Seed(eventId, token) is not { } seed) return [];
        try
        {
            return await Vector(seed, token) is { } vector ? await Nearest(seed, vector, filter, limit, token) : [];
        }
        catch (DbException) when (!token.IsCancellationRequested)
        {
            // Suggestions are optional, so no page fails with them. A release adds the vectors' table before its grants
            // are applied, and the API cannot read it until then. EF Core logs the failure.
            return [];
        }
    }

    private async Task<Recommendation[]> Nearest(SimilarEvent seed, float[] vector, RecommendationFilter filter, int limit,
        CancellationToken token)
    {
        var eligible = (await candidates.Eligible(seed, filter, token)).DistinctBy(one => one.Id).ToDictionary(one => one.Id);
        var now = clock.GetUtcNow();
        Recommendation[] chosen = [];
        foreach (var take in new[] { First, Wider })
        {
            var nearest = await vectors.Nearest(vector, new(now, seed.Item.Latitude, seed.Item.Longitude, Area.Kilometres, take), token);
            var alike = nearest.Where(one => one.Similarity >= VectorRanking.Floor && eligible.ContainsKey(one.EventId))
                .DistinctBy(one => one.EventId).ToDictionary(one => one.EventId, one => one.Similarity);
            var events = alike.Keys.Select(id => eligible[id]);
            var allowed = filter.Fits?.Invoke(events) ?? events;
            chosen = VectorRanking.Rank(seed, allowed.Select(one => (one, alike[one.Id])), limit);
            // Searching further finds nothing more when this search already reached every stored event.
            if (chosen.Length >= Math.Min(Enough, limit) || nearest.Length < take) break;
        }
        return chosen;
    }

    // An event that starts in more than 30 days, or that discovery could not embed, gets its vector when it is read.
    private async Task<float[]?> Vector(SimilarEvent seed, CancellationToken token)
    {
        if (await vectors.Find(seed.Id, token) is { } found) return found;
        if (embeddings == null) return null;
        var text = await candidates.Text(seed, token);
        try
        {
            var vector = (await embeddings.Embed([text], token)).Single();
            if (vector.Length != EventVector.Dimensions) return null;
            await vectors.Save([new(seed.Id, EventText.Hash(text), seed.Item.Start, seed.Item.Latitude, seed.Item.Longitude, vector)], token);
            return vector;
        }
        catch (Exception) when (!token.IsCancellationRequested)
        {
            // The page shows nothing rather than fail; the next discovery run tries again.
            return null;
        }
    }
}
