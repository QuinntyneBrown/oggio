using Oggio.Domain;

namespace Oggio.Application.Events;

/// <summary>A photo Oggio hosts for an event, with the words that describe it.</summary>
public sealed record EventPhoto(string Src, string Alt)
{
    /// <summary>True for a picture made with Nano Banana, which the page labels "Illustration" (L2-367). Absent otherwise.</summary>
    public bool? Illustration { get; init; }
}

/// <summary>The photos staff attached to an event (L2-116). Only those with alt text are public.</summary>
public interface IEventPhotos
{
    Task<EventPhoto[]> For(string eventId, CancellationToken token);
    /// <summary>The same for several events, read once. An event without photos is absent.</summary>
    Task<IReadOnlyDictionary<string, EventPhoto[]>> For(string[] eventIds, CancellationToken token);
}

/// <summary>No photos: the answer where Oggio Admin is not set up.</summary>
public sealed class NoEventPhotos : IEventPhotos
{
    public Task<EventPhoto[]> For(string eventId, CancellationToken token) => Task.FromResult<EventPhoto[]>([]);
    public Task<IReadOnlyDictionary<string, EventPhoto[]>> For(string[] eventIds, CancellationToken token) =>
        Task.FromResult<IReadOnlyDictionary<string, EventPhoto[]>>(new Dictionary<string, EventPhoto[]>());
}

/// <summary>The scoped services one answer is built from.</summary>
public sealed record EventPageSources(IListings Listings, IEventDetailStore Details, IScores Scores, IEventPhotos Photos);

/// <summary>Where the optional details of events are kept (L2-304).</summary>
public interface IEventDetailStore
{
    /// <summary>Changes whenever any detail does. Null before the first save.</summary>
    Task<Guid?> Revision(CancellationToken token);
    /// <summary>Every stored detail, by event ID.</summary>
    Task<IReadOnlyDictionary<string, EventDetails>> All(CancellationToken token);
}

/// <summary>
/// Every event's details in memory (L2-304 criterion 7). A replica asks the store for one revision at most every
/// 30 seconds and reads the details again only when it differs. Do not retain the scoped store.
/// </summary>
public sealed class EventDetailsCache(TimeProvider clock) : IDisposable
{
    public static readonly TimeSpan CheckEvery = TimeSpan.FromSeconds(30);
    private sealed record Loaded(Guid? Revision, IReadOnlyDictionary<string, EventDetails> Details, DateTimeOffset ConfirmedAt);
    private static readonly IReadOnlyDictionary<string, EventDetails> None = new Dictionary<string, EventDetails>();
    private readonly SemaphoreSlim gate = new(1);
    private volatile Loaded? current;

    /// <summary>Identifies what <see cref="For"/> answers from, so that an answer built from it can be reused.</summary>
    public object? Version => current?.Details;

    public async Task<EventDetails?> For(string eventId, IEventDetailStore store, CancellationToken token) =>
        (await All(store, token)).GetValueOrDefault(eventId);

    public async Task<IReadOnlyDictionary<string, EventDetails>> All(IEventDetailStore store, CancellationToken token)
    {
        if (current is { } ready && clock.GetUtcNow() - ready.ConfirmedAt < CheckEvery) return ready.Details;
        await gate.WaitAsync(token);
        try
        {
            var now = clock.GetUtcNow();
            var saved = current;
            if (saved != null && now - saved.ConfirmedAt < CheckEvery) return saved.Details;
            try
            {
                var revision = await store.Revision(token);
                if (saved != null && saved.Revision == revision) return (current = saved with { ConfirmedAt = now }).Details;
                return (current = new(revision, revision == null ? None : await store.All(token), now)).Details;
            }
            catch (Exception) when (!token.IsCancellationRequested)
            {
                // A page shows without its optional details when they cannot be read. The next check tries again.
                return (current = (saved ?? new(null, None, now)) with { ConfirmedAt = now }).Details;
            }
        }
        finally
        {
            gate.Release();
        }
    }

    public void Invalidate() => current = null;
    public void Dispose() => gate.Dispose();
}
