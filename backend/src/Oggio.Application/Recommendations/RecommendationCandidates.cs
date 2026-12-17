using Oggio.Application.Events;
using Oggio.Domain;

namespace Oggio.Application.Recommendations;

/// <summary>
/// Every upcoming event, prepared once for comparing: its ID, activities, place, local day and Oggio score
/// (L2-318). It is worked out again when the stored events change, and its scores when they are old.
/// </summary>
public sealed class RecommendationPool(EventPages pages, TimeProvider clock) : IDisposable
{
    /// <summary>Scores change without a new set of events, so they are read again after this long.</summary>
    public static readonly TimeSpan ScoresFor = TimeSpan.FromMinutes(5);

    private sealed record Pool(KnownEvent[] From, SimilarEvent[] Events, DateTimeOffset ScoredAt);
    private readonly SemaphoreSlim gate = new(1);
    private volatile Pool? current;

    public async Task<SimilarEvent[]> Read(IListings listings, IScores scores, CancellationToken token)
    {
        var events = await pages.Stored(listings, token);
        if (Ready(events) is { } ready) return ready.Events;
        await gate.WaitAsync(token);
        try
        {
            if (Ready(events) is { } done) return done.Events;
            var saved = current;
            var prepared = saved != null && ReferenceEquals(saved.From, events) ? saved.Events : [.. events.Select(known =>
            {
                var near = pages.Near(known.Item);
                return SimilarEvent.From(known.Item, near.Place, near.Day(known.Item.Start));
            })];
            Dictionary<string, int?> numbers;
            try
            {
                numbers = (await scores.Read(prepared.Select(one => one.Id), token)).ToDictionary(score => score.Key, score => score.Value.Number);
            }
            catch (Exception) when (!token.IsCancellationRequested)
            {
                // Scores are optional. The last ones stay in use until they can be read.
                numbers = saved?.Events.DistinctBy(one => one.Id).ToDictionary(one => one.Id, one => one.Score) ?? [];
            }
            var pool = new Pool(events, [.. prepared.Select(one => one with { Score = numbers.GetValueOrDefault(one.Id) })], clock.GetUtcNow());
            current = pool;
            return pool.Events;
        }
        finally
        {
            gate.Release();
        }
    }

    private Pool? Ready(KnownEvent[] events) =>
        current is { } pool && ReferenceEquals(pool.From, events) && clock.GetUtcNow() - pool.ScoredAt < ScoresFor ? pool : null;

    public void Dispose() => gate.Dispose();
}

/// <summary>
/// The seed and the events any engine may suggest for it, so that every engine leaves out the same events
/// (L2-318 criteria 4 and 5). Scoped: it holds the request's stores.
/// </summary>
public sealed class RecommendationCandidates(EventPages pages, EventDetailsCache detailsCache, RecommendationPool pool,
    IListings listings, IEventDetailStore details, IScores scores, TimeProvider clock)
{
    private IReadOnlyDictionary<string, EventDetails>? known;

    /// <summary>The event with this full ID, upcoming or finished with its page still kept (L2-344 criterion 7).</summary>
    public async Task<SimilarEvent?> Seed(string eventId, CancellationToken token)
    {
        if (eventId.Length < Verification.ShortId ||
            await pages.Event(EventAddress.Short(eventId), listings, token) is not { } found ||
            Verification.EventId(found.Event.Item) != eventId) return null;
        var item = found.Event.Item;
        var near = pages.Near(item);
        // A finished event is compared from today, or nothing would ever be soon after it.
        return SimilarEvent.From(item, near.Place, near.Day(found.EndedAt == null ? item.Start : clock.GetUtcNow()));
    }

    /// <summary>
    /// Events that have not started, are within 25 km, have a certain start and open registration, that staff have not
    /// marked cancelled or sold out, that are not another session of the seed and that meet the filter's score floor.
    /// The household's own rules are left to the engine.
    /// </summary>
    public async Task<SimilarEvent[]> Eligible(SimilarEvent seed, RecommendationFilter filter, CancellationToken token)
    {
        var now = clock.GetUtcNow();
        var events = await pool.Read(listings, scores, token);
        var staff = await Details(token);
        var here = new Place(seed.Item.Latitude, seed.Item.Longitude, "UTC");
        return [.. events.Where(other => other.Item.Start > now && !other.Item.HoursUncertain && !other.Item.RegistrationClosed(now) &&
            !other.SameEvent(seed) && staff.GetValueOrDefault(other.Id)?.Status == null &&
            here.KilometresTo(other.Item.Latitude, other.Item.Longitude) <= Area.Kilometres &&
            (filter.ScoreFloor is not { } floor || other.Score is not { } score || score >= floor))];
    }

    /// <summary>The public text an embedding is made from (L2-318).</summary>
    public async Task<string> Text(SimilarEvent one, CancellationToken token) =>
        EventText.Of(one, (await Details(token)).GetValueOrDefault(one.Id));

    private async Task<IReadOnlyDictionary<string, EventDetails>> Details(CancellationToken token) =>
        known ??= await detailsCache.All(details, token);
}
