using Oggio.Domain;

namespace Oggio.Application;

// Stored live scores only. A page load never calls the rating model.
public interface IScores
{
    Task<IReadOnlyDictionary<string, PublicScore>> Read(IEnumerable<string> eventIds, CancellationToken token);
    Task<ScoreBreakdown> Breakdown(string eventId, CancellationToken token);
}
