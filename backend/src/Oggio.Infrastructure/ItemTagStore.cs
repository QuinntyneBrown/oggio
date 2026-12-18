using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Oggio.Domain;

namespace Oggio.Infrastructure;

/// <summary>
/// The tags of events, restaurants and films (L2-391). Every change also changes one revision row, which is all
/// a replica reads to learn that something changed.
/// </summary>
public sealed class ItemTagStore(FamilyDb db, TimeProvider clock) : Application.Collections.IEventTags
{
    public const string RevisionId = "item-tags";

    public async Task<Guid?> Revision(CancellationToken token) =>
        await db.AdminDocuments.AsNoTracking().Where(d => d.Id == RevisionId).Select(d => (Guid?)d.Version).SingleOrDefaultAsync(token);

    /// <summary>
    /// Whether no tag has ever been stored. The revision row is written with the first tag, so until then nothing
    /// reads the tags table. An installation whose SQL grants are not yet applied (docs/deployment.md) therefore
    /// keeps every list and the daily clean-up working, and only saving a tag fails.
    /// </summary>
    public async Task<bool> NeverUsed(CancellationToken token) => await Revision(token) == null;

    /// <summary>The tags of every item of one kind, by item ID, each in the order it was added.</summary>
    public async Task<IReadOnlyDictionary<string, string[]>> Of(string kind, CancellationToken token) =>
        await NeverUsed(token) ? new Dictionary<string, string[]>(StringComparer.Ordinal)
            : (await db.ItemTags.AsNoTracking().Where(row => row.Kind == kind).ToListAsync(token)).GroupBy(row => row.ItemId)
                .ToDictionary(group => group.Key, Labels, StringComparer.Ordinal);

    public Task<IReadOnlyDictionary<string, string[]>> OfEvents(CancellationToken token) => Of(TagRules.Event, token);

    public async Task<string[]> Of(string kind, string itemId, CancellationToken token) =>
        await NeverUsed(token) ? [] : Labels(await db.ItemTags.AsNoTracking().Where(row => row.Kind == kind && row.ItemId == itemId).ToListAsync(token));

    /// <summary>
    /// Makes the item carry exactly these tags, which are already checked. A tag some item already carries keeps
    /// the spelling first stored.
    /// </summary>
    public async Task<string[]> Replace(string kind, string itemId, IReadOnlyList<string> tags, string actor, CancellationToken token)
    {
        var rows = await db.ItemTags.Where(row => row.Kind == kind && row.ItemId == itemId).ToListAsync(token);
        var keys = tags.Select(TagRules.Key).ToArray();
        var gone = rows.Where(row => !keys.Contains(row.Key)).ToList();
        var fresh = tags.Where(tag => rows.All(row => row.Key != TagRules.Key(tag))).ToArray();
        if (gone.Count == 0 && fresh.Length == 0) return Labels(rows);
        db.RemoveRange(gone);
        var freshKeys = fresh.Select(TagRules.Key).ToArray();
        var known = (await db.ItemTags.AsNoTracking().Where(row => freshKeys.Contains(row.Key)).ToListAsync(token))
            .GroupBy(row => row.Key).ToDictionary(group => group.Key, group => group.MinBy(row => row.AddedTicks)!.Label);
        var now = clock.GetUtcNow().UtcTicks;
        // Tags added together keep the order they were given in.
        for (var i = 0; i < fresh.Length; i++)
            db.Add(new ItemTagRow
            {
                Kind = kind, ItemId = itemId, Key = freshKeys[i], Label = known.GetValueOrDefault(freshKeys[i], fresh[i]),
                AddedBy = actor, AddedTicks = now + i
            });
        await Touch(new { kind, itemId, actor, at = now }, token);
        await db.SaveChangesAsync(token);
        return await Of(kind, itemId, token);
    }

    /// <summary>Removes an item's tags with the item (L2-391 criterion 5). The caller saves.</summary>
    public async Task Forget(string kind, string itemId, CancellationToken token)
    {
        if (await NeverUsed(token)) return;
        var rows = await db.ItemTags.Where(row => row.Kind == kind && row.ItemId == itemId).ToListAsync(token);
        if (rows.Count == 0) return;
        db.RemoveRange(rows);
        await Touch(new { kind, itemId, at = clock.GetUtcNow().UtcTicks }, token);
    }

    /// <summary>
    /// The daily clean-up: erases the tags of every event whose page has expired, as its details are (L2-304
    /// criterion 5), and of every restaurant that no longer exists.
    /// </summary>
    public async Task<int> Erase(Application.IListings listings, CancellationToken token)
    {
        if (await NeverUsed(token)) return 0;
        var erased = 0;
        var held = await db.ItemTags.AsNoTracking().Where(row => row.Kind == TagRules.Event).Select(row => row.ItemId).Distinct().ToListAsync(token);
        if (held.Count > 0 && await EventDetailStore.Live(db, listings, clock, token) is { } live)
        {
            var expired = held.Where(id => !live.Contains(id)).ToArray();
            foreach (var batch in expired.Chunk(200))
                await db.ItemTags.Where(row => row.Kind == TagRules.Event && batch.Contains(row.ItemId)).ExecuteDeleteAsync(token);
            erased += expired.Length;
        }
        var tagged = await db.ItemTags.AsNoTracking().Where(row => row.Kind == TagRules.Restaurant).Select(row => row.ItemId).Distinct().ToListAsync(token);
        if (tagged.Count > 0)
        {
            var kept = (await db.Restaurants.AsNoTracking().Select(row => row.Id).ToListAsync(token)).Select(Id).ToHashSet(StringComparer.Ordinal);
            var orphans = tagged.Where(id => !kept.Contains(id)).ToArray();
            foreach (var batch in orphans.Chunk(200))
                await db.ItemTags.Where(row => row.Kind == TagRules.Restaurant && batch.Contains(row.ItemId)).ExecuteDeleteAsync(token);
            erased += orphans.Length;
        }
        if (erased > 0)
        {
            await Touch(new { erased, at = clock.GetUtcNow().UtcTicks }, token);
            await db.SaveChangesAsync(token);
        }
        return erased;
    }

    /// <summary>How a restaurant's ID is written as an item ID.</summary>
    public static string Id(Guid restaurant) => restaurant.ToString("D");

    private async Task Touch(object what, CancellationToken token)
    {
        var revision = await db.AdminDocuments.SingleOrDefaultAsync(d => d.Id == RevisionId, token);
        if (revision == null) db.Add(revision = new() { Id = RevisionId, Data = "{}" });
        revision.Data = JsonSerializer.Serialize(what);
        revision.Version = Guid.NewGuid();
    }

    private static string[] Labels(IEnumerable<ItemTagRow> rows) =>
        [.. rows.OrderBy(row => row.AddedTicks).ThenBy(row => row.Key, StringComparer.Ordinal).Select(row => row.Label)];
}
