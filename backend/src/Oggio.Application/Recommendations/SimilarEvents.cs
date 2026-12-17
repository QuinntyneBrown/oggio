using System.Collections.Concurrent;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Serialization;
using Oggio.Application.Events;
using Oggio.Domain;

namespace Oggio.Application.Recommendations;

/// <summary>The scoped services one answer is built from.</summary>
public sealed record SimilarEventSources(IListings Listings, IEventDetailStore Details, IScores Scores);

/// <summary>One answer, ready to send. Its tag changes when the answer does.</summary>
public sealed record SimilarEventsFile(byte[] Bytes, string Tag);

/// <summary>
/// Upcoming events like one event, by its short ID (L2-318, L2-322, L2-344). It decides which stored events may be
/// suggested, and the engine chooses among them. Visitors share each answer. A household's is built for it and
/// dropped (L2-323). Do not retain the scoped services.
/// </summary>
public sealed class SimilarEvents(EventPages pages, EventDetailsCache detailsCache, IRecommendationEngine engine, TimeProvider clock) : IDisposable
{
    public const int Fewest = 10, Most = 15;
    /// <summary>A visitor's answer is reused for this long. Its cache header promises the same.</summary>
    public static readonly TimeSpan AnswerFor = TimeSpan.FromSeconds(60);
    /// <summary>Scores change without a new set of events, so they are read again after this long.</summary>
    public static readonly TimeSpan ScoresFor = TimeSpan.FromMinutes(5);
    /// <summary>Under this, an event is left out of suggestions (L2-127).</summary>
    public const int WorthTheTrip = 60;
    private const int MostAnswers = 5000;
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    private sealed record Pool(KnownEvent[] From, SimilarEvent[] Events, DateTimeOffset ScoredAt);
    private sealed record Answer(SimilarEventsFile? File, DateTimeOffset BuiltAt, KnownEvent[] From);
    private readonly SemaphoreSlim gate = new(1);
    private readonly ConcurrentDictionary<(string, int), Answer> answers = new();
    private volatile Pool? current;

    /// <summary>Null when no event has this ID, or its page has expired.</summary>
    public async Task<SimilarEventsFile?> ForVisitor(string shortId, int limit, SimilarEventSources sources, CancellationToken token)
    {
        var key = (shortId, limit = Math.Clamp(limit, Fewest, Most));
        var stored = await pages.Stored(sources.Listings, token);
        var now = clock.GetUtcNow();
        if (answers.TryGetValue(key, out var answer) && ReferenceEquals(answer.From, stored) && now - answer.BuiltAt < AnswerFor)
            return answer.File;
        var file = await Build(shortId, limit, sources, events => events.Where(one => one.Score is not < WorthTheTrip), token);
        if (answers.Count >= MostAnswers) answers.Clear();
        answers[key] = new(file, now, stored);
        return file;
    }

    /// <param name="fits">The household's own rules, over every event that could be suggested.</param>
    public Task<SimilarEventsFile?> ForHousehold(string shortId, int limit, SimilarEventSources sources,
        Func<IEnumerable<SimilarEvent>, IEnumerable<SimilarEvent>> fits, CancellationToken token) =>
        Build(shortId, Math.Clamp(limit, Fewest, Most), sources, fits, token);

    private async Task<SimilarEventsFile?> Build(string shortId, int limit, SimilarEventSources sources,
        Func<IEnumerable<SimilarEvent>, IEnumerable<SimilarEvent>> fits, CancellationToken token)
    {
        var now = clock.GetUtcNow();
        if (await pages.Event(shortId, sources.Listings, token) is not { } found) return null;
        var pool = await Read(sources, token);
        var details = await detailsCache.All(sources.Details, token);

        var item = found.Event.Item;
        var near = pages.Near(item);
        // A finished event is compared from today, or nothing would ever be soon after it.
        var seed = SimilarEvent.From(item, near.Place, near.Day(found.EndedAt == null ? item.Start : now));
        var here = new Place(item.Latitude, item.Longitude, near.Zone.Id);
        var events = pool.Events.Where(other => other.Item.Start > now && !other.Item.HoursUncertain && !other.Item.RegistrationClosed(now) &&
            !other.SameEvent(seed) && details.GetValueOrDefault(other.Id)?.Status == null &&
            here.KilometresTo(other.Item.Latitude, other.Item.Longitude) <= Area.Kilometres);

        var items = engine.Recommend(seed, fits(events), limit).Select(match =>
        {
            var other = match.Event.Item;
            return new
            {
                Event = new
                {
                    Id = EventAddress.Short(match.Event.Id),
                    Slug = EventAddress.Slug(other.Title, other.Venue, match.Event.Id),
                    other.Title,
                    Start = TimeZoneInfo.ConvertTime(other.Start, pages.Near(other).Zone),
                    other.Venue,
                    match.Event.Place,
                    other.Price,
                    Ages = other.MinAge > 0 || other.MaxAge < 99 ? new { Min = other.MinAge, Max = other.MaxAge } : null,
                    Photo = EventPages.Hosted(other.ImagePath)
                },
                match.Score,
                match.Reason,
                match.Signals
            };
        }).ToArray();
        // The same items give the same ID, so an unchanged answer is recognised as one (L2-344 criterion 3).
        var hash = Convert.ToHexStringLower(SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(new { shortId, engine.Model, items }, Json)));
        return new(JsonSerializer.SerializeToUtf8Bytes(new { EventId = shortId, engine.Model, RequestId = hash[..16], Items = items }, Json), hash);
    }

    // Every upcoming event, ready to compare. It is worked out again when the events change or the scores are old.
    private async Task<Pool> Read(SimilarEventSources sources, CancellationToken token)
    {
        var events = await pages.Stored(sources.Listings, token);
        if (Ready(events) is { } ready) return ready;
        await gate.WaitAsync(token);
        try
        {
            if (Ready(events) is { } done) return done;
            var saved = current;
            var prepared = saved != null && ReferenceEquals(saved.From, events) ? saved.Events : [.. events.Select(known =>
            {
                var near = pages.Near(known.Item);
                return SimilarEvent.From(known.Item, near.Place, near.Day(known.Item.Start));
            })];
            Dictionary<string, int?> numbers;
            try
            {
                numbers = (await sources.Scores.Read(prepared.Select(one => one.Id), token)).ToDictionary(score => score.Key, score => score.Value.Number);
            }
            catch (Exception) when (!token.IsCancellationRequested)
            {
                // Scores are optional. The last ones stay in use until they can be read.
                numbers = saved?.Events.DistinctBy(one => one.Id).ToDictionary(one => one.Id, one => one.Score) ?? [];
            }
            return current = new(events, [.. prepared.Select(one => one with { Score = numbers.GetValueOrDefault(one.Id) })], clock.GetUtcNow());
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
