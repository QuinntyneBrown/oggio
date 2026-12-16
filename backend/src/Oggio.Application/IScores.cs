using Oggio.Domain;

namespace Oggio.Application;

// Stored live scores only. A page load never calls the rating model.
public interface IScores
{
    // The events whose live score is under the "Worth the trip" threshold. A held number never counts.
    async Task<IReadOnlySet<string>> Mixed(Listing[] events, CancellationToken token) =>
        (await Read(events.Select(Verification.EventId), token))
            .Where(score => score.Value.Number < 60).Select(score => score.Key).ToHashSet();

    Task<IReadOnlyDictionary<string, PublicScore>> Read(IEnumerable<string> eventIds, CancellationToken token);
    Task<ScoreBreakdown> Breakdown(string eventId, CancellationToken token);
}
