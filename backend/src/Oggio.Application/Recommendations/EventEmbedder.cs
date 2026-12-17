using Oggio.Application.Events;
using Oggio.Domain;

namespace Oggio.Application.Recommendations;

/// <summary>What one embedding run did. It never holds an event's text.</summary>
/// <param name="Embedded">Texts sent and stored.</param>
/// <param name="Reused">Events given the vector of another event with the same text, such as another session.</param>
/// <param name="Unchanged">Events whose stored text hash and model still match.</param>
/// <param name="Failed">Events in batches that failed. They are tried again on the next run.</param>
/// <param name="Removed">Vectors of events that are no longer stored.</param>
public sealed record EmbedReport(int Embedded, int Reused, int Unchanged, int Failed, int Removed);

/// <summary>
/// Keeps every stored event's vector up to date after discovery (L2-318 criteria 1 to 3). Only events that have not
/// ended and start within 30 days are embedded, only when their text changed, in batches of at most 100.
/// </summary>
public sealed class EventEmbedder(IListings listings, EventPages pages, EventDetailsCache detailsCache, IEventDetailStore details,
    IEventVectors vectors, IEmbeddings embeddings, TimeProvider clock)
{
    public const int Batch = 100;
    public static readonly TimeSpan Ahead = TimeSpan.FromDays(30);

    private sealed record Wanted(KnownEvent Event, string Text, string Hash);

    public async Task<EmbedReport> Run(CancellationToken token)
    {
        var now = clock.GetUtcNow();
        var inventory = await listings.ReadInventory(token);
        var upcoming = inventory.Upcoming.Value;
        var stamps = await vectors.Stamps(token);
        var staff = await detailsCache.All(details, token);

        var wanted = upcoming.Where(known => known.Item.End > now && known.Item.Start <= now + Ahead)
            .DistinctBy(known => Verification.EventId(known.Item))
            .Select(known =>
            {
                var near = pages.Near(known.Item);
                var one = SimilarEvent.From(known.Item, near.Place, near.Day(known.Item.Start));
                var text = EventText.Of(one, staff.GetValueOrDefault(one.Id));
                return (Id: one.Id, Want: new Wanted(known, text, EventText.Hash(text)));
            }).ToArray();
        var changed = wanted.Where(pair => stamps.GetValueOrDefault(pair.Id) is not { } stamp ||
            stamp.Model != EventVector.Model || stamp.TextHash != pair.Want.Hash).ToArray();
        var unchanged = wanted.Length - changed.Length;

        // Events with the same text share one vector: one stored already, or one made now.
        var groups = changed.GroupBy(pair => pair.Want.Hash).ToArray();
        var stored = groups.Length == 0 ? [] : await vectors.ByHash([.. groups.Select(group => group.Key)], token);
        var (embedded, reused, failed) = (0, 0, 0);
        var saved = new List<EventVector>();
        foreach (var group in groups.Where(group => stored.ContainsKey(group.Key)))
        {
            saved.AddRange(group.Select(pair => Row(pair.Id, pair.Want, stored[group.Key])));
            reused += group.Count();
        }
        if (saved.Count > 0) await vectors.Save(saved, token);

        foreach (var batch in groups.Where(group => !stored.ContainsKey(group.Key)).Chunk(Batch))
        {
            float[][] made;
            try
            {
                made = await embeddings.Embed([.. batch.Select(group => group.First().Want.Text)], token);
                if (made.Length != batch.Length || made.Any(vector => vector.Length != EventVector.Dimensions))
                    throw new InvalidOperationException("The model answered with the wrong number or size of vectors.");
            }
            catch (Exception) when (!token.IsCancellationRequested)
            {
                // Left without a vector, and so out of every answer, until the next run tries again.
                failed += batch.Sum(group => group.Count());
                continue;
            }
            await vectors.Save([.. batch.Zip(made).SelectMany(pair => pair.First.Select(one => Row(one.Id, one.Want, pair.Second)))], token);
            embedded += batch.Length;
            reused += batch.Sum(group => group.Count() - 1);
        }

        // Upcoming and recently finished events keep theirs, since a finished event's page still asks (L2-344 criterion 7).
        var keep = upcoming.Concat(inventory.Ended.Value).Select(known => Verification.EventId(known.Item)).ToHashSet();
        var gone = stamps.Keys.Where(id => !keep.Contains(id)).ToArray();
        if (gone.Length > 0) await vectors.Remove(gone, token);
        return new(embedded, reused, unchanged, failed, gone.Length);
    }

    private static EventVector Row(string id, Wanted want, float[] vector) =>
        new(id, want.Hash, want.Event.Item.Start, want.Event.Item.Latitude, want.Event.Item.Longitude, vector);
}
