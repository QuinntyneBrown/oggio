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
    /// <summary>Stored with the first colour or meaning. Until then nothing reads or writes TagStyles, whose grants may not be applied yet.</summary>
    public const string StylesId = "tag-styles";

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

    /// <summary>The label each tag in use is shown with, by key: the spelling first stored.</summary>
    public async Task<IReadOnlyDictionary<string, ItemTagRow>> Firsts(CancellationToken token)
    {
        if (await NeverUsed(token)) return new Dictionary<string, ItemTagRow>();
        return (await db.ItemTags.AsNoTracking().ToListAsync(token)).GroupBy(row => row.Key, StringComparer.Ordinal)
            .ToDictionary(group => group.Key, group => group.OrderBy(row => row.AddedTicks).ThenBy(row => row.Kind, StringComparer.Ordinal).First(),
                StringComparer.Ordinal);
    }

    /// <summary>Every colour and meaning chosen, by key (L2-400).</summary>
    public async Task<IReadOnlyDictionary<string, TagStyleRow>> Styles(CancellationToken token) =>
        await Styled(token) ? await db.TagStyles.AsNoTracking().ToDictionaryAsync(row => row.Key, StringComparer.Ordinal, token)
            : new Dictionary<string, TagStyleRow>();

    private Task<bool> Styled(CancellationToken token) => db.AdminDocuments.AnyAsync(d => d.Id == StylesId, token);

    /// <summary>Whether any item carries the tag.</summary>
    public async Task<bool> Carried(string tag, CancellationToken token)
    {
        if (await NeverUsed(token)) return false;
        var key = TagRules.Key(tag);
        return await db.ItemTags.AnyAsync(row => row.Key == key, token);
    }

    /// <summary>Sets a tag's colour and meaning, which are already checked (L2-400). Sand with no meaning keeps no row.</summary>
    public async Task SetStyle(string tag, string colour, string meaning, string actor, CancellationToken token)
    {
        var key = TagRules.Key(tag);
        var styled = await Styled(token);
        var row = styled ? await db.TagStyles.SingleOrDefaultAsync(style => style.Key == key, token) : null;
        var now = clock.GetUtcNow().UtcTicks;
        if (!styled) db.Add(new AdminDocument { Id = StylesId, Data = "{}" });
        if (colour == TagRules.Sand && meaning.Length == 0)
        {
            if (row != null) db.Remove(row);
        }
        else if (row == null)
            db.Add(new TagStyleRow { Key = key, Colour = colour, Meaning = meaning, UpdatedBy = actor, UpdatedTicks = now });
        else
            (row.Colour, row.Meaning, row.UpdatedBy, row.UpdatedTicks) = (colour, meaning, actor, now);
        await Touch(new { style = key, actor, at = now }, token);
        await db.SaveChangesAsync(token);
    }

    /// <summary>
    /// L2-399: every item that carries <paramref name="from"/> carries <paramref name="to"/> instead, once each, in one
    /// save, which is one transaction. When <paramref name="to"/> is in use the two merge in its spelling and its style; otherwise the
    /// style moves with the tag. Who first added each item's tag, and when, is kept. Returns how many items changed.
    /// </summary>
    public async Task<int> Rename(string from, string to, string actor, CancellationToken token)
    {
        var (fromKey, toKey) = (TagRules.Key(from), TagRules.Key(to));
        var moving = await db.ItemTags.Where(row => row.Key == fromKey).ToListAsync(token);
        if (fromKey == toKey)
            foreach (var row in moving) row.Label = to;
        else
        {
            var target = await db.ItemTags.AsNoTracking().Where(row => row.Key == toKey).ToListAsync(token);
            var label = target.MinBy(row => row.AddedTicks)?.Label ?? to;
            var carried = target.Select(row => (row.Kind, row.ItemId)).ToHashSet();
            db.RemoveRange(moving);
            foreach (var row in moving.Where(row => !carried.Contains((row.Kind, row.ItemId))))
                db.Add(new ItemTagRow { Kind = row.Kind, ItemId = row.ItemId, Key = toKey, Label = label, AddedBy = row.AddedBy, AddedTicks = row.AddedTicks });
            var styles = await Styled(token) ? await db.TagStyles.Where(style => style.Key == fromKey || style.Key == toKey).ToListAsync(token) : [];
            if (styles.FirstOrDefault(style => style.Key == fromKey) is { } style)
            {
                db.Remove(style);
                if (target.Count == 0 && styles.All(other => other.Key != toKey))
                    db.Add(new TagStyleRow { Key = toKey, Colour = style.Colour, Meaning = style.Meaning, UpdatedBy = actor, UpdatedTicks = clock.GetUtcNow().UtcTicks });
            }
        }
        await Touch(new { renamed = fromKey, to = toKey, actor, at = clock.GetUtcNow().UtcTicks }, token);
        await db.SaveChangesAsync(token);
        return moving.Count;
    }

    /// <summary>L2-399 criterion 4: takes the tag off every item and forgets its style, in one save. Returns how many items changed.</summary>
    public async Task<int> Delete(string tag, string actor, CancellationToken token)
    {
        var key = TagRules.Key(tag);
        var rows = await db.ItemTags.Where(row => row.Key == key).ToListAsync(token);
        db.RemoveRange(rows);
        if (await Styled(token)) db.RemoveRange(await db.TagStyles.Where(style => style.Key == key).ToListAsync(token));
        await Touch(new { deleted = key, actor, at = clock.GetUtcNow().UtcTicks }, token);
        await db.SaveChangesAsync(token);
        return rows.Count;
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
