using System.Collections.Concurrent;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Serialization;
using Oggio.Application.Events;
using Oggio.Domain;

namespace Oggio.Application.Recommendations;

/// <summary>One answer, ready to send. Its tag changes when the answer does.</summary>
public sealed record SimilarEventsFile(byte[] Bytes, string Tag);

/// <summary>
/// Upcoming events like one event, by its short ID (L2-318, L2-322, L2-344). The engine chooses them, and this writes
/// the answer. Visitors share each answer. A household's is built for it and dropped (L2-323). Do not retain the
/// scoped services.
/// </summary>
public sealed class SimilarEvents(EventPages pages, TimeProvider clock)
{
    public const int Fewest = 10, Most = 15;
    /// <summary>A visitor's answer is reused for this long. Its cache header promises the same.</summary>
    public static readonly TimeSpan AnswerFor = TimeSpan.FromSeconds(60);
    /// <summary>Under this, an event is left out of a visitor's suggestions (L2-127).</summary>
    public const int WorthTheTrip = RecommendationFilter.WorthTheTrip;
    private const int MostAnswers = 5000;
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    private sealed record Answer(SimilarEventsFile? File, DateTimeOffset BuiltAt, KnownEvent[] From);
    private readonly ConcurrentDictionary<(string, int), Answer> answers = new();

    /// <summary>Null when no event has this ID, or its page has expired.</summary>
    public async Task<SimilarEventsFile?> ForVisitor(string shortId, int limit, IRecommendationEngine engine, IListings listings,
        CancellationToken token)
    {
        var key = (shortId, limit = Math.Clamp(limit, Fewest, Most));
        var stored = await pages.Stored(listings, token);
        var now = clock.GetUtcNow();
        if (answers.TryGetValue(key, out var answer) && ReferenceEquals(answer.From, stored) && now - answer.BuiltAt < AnswerFor)
            return answer.File;
        var file = await Build(shortId, limit, engine, listings, RecommendationFilter.Visitor, token);
        if (answers.Count >= MostAnswers) answers.Clear();
        answers[key] = new(file, now, stored);
        return file;
    }

    /// <param name="fits">The household's own rules, over the events the engine found alike.</param>
    public Task<SimilarEventsFile?> ForHousehold(string shortId, int limit, IRecommendationEngine engine, IListings listings,
        Func<IEnumerable<SimilarEvent>, IEnumerable<SimilarEvent>> fits, CancellationToken token) =>
        Build(shortId, Math.Clamp(limit, Fewest, Most), engine, listings, new(Fits: fits), token);

    private async Task<SimilarEventsFile?> Build(string shortId, int limit, IRecommendationEngine engine, IListings listings,
        RecommendationFilter filter, CancellationToken token)
    {
        if (await pages.Event(shortId, listings, token) is not { } found) return null;
        var matches = await engine.Recommend(Verification.EventId(found.Event.Item), filter, limit, token);
        var items = matches.Select(match =>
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

}
