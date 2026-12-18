using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Oggio.Application.Events;
using Oggio.Domain;

namespace Oggio.Infrastructure;

/// <summary>What one event's details are, and who last changed them.</summary>
public sealed record StoredDetails(IReadOnlyDictionary<string, JsonElement> Details, string Version, string? ChangedBy, DateTimeOffset? ChangedAt);

/// <summary>
/// One row per event and key (L2-304). Every save also changes one revision row, which is all a replica reads to
/// learn that something changed, and which makes two saves at once collide.
/// </summary>
public sealed class EventDetailStore(FamilyDb db, TimeProvider clock) : IEventDetailStore
{
    public const string RevisionId = "event-details";

    public async Task<Guid?> Revision(CancellationToken token) =>
        await db.AdminDocuments.AsNoTracking().Where(d => d.Id == RevisionId).Select(d => (Guid?)d.Version).SingleOrDefaultAsync(token);

    public async Task<IReadOnlyDictionary<string, EventDetails>> All(CancellationToken token) =>
        (await db.EventDetails.AsNoTracking().ToListAsync(token)).GroupBy(row => row.EventId).ToDictionary(group => group.Key,
            group => DetailKeys.Read(group.Select(row => new KeyValuePair<string, string>(row.Key, row.Value))));

    public async Task<StoredDetails> Read(string eventId, CancellationToken token) =>
        View(await db.EventDetails.AsNoTracking().Where(row => row.EventId == eventId).ToListAsync(token));

    /// <summary>
    /// Replaces the event's details with these, which are already checked. A key that is absent is removed.
    /// Throws <see cref="DbUpdateConcurrencyException"/> when someone else saved since <paramref name="version"/>.
    /// </summary>
    public async Task<StoredDetails> Replace(string eventId, IReadOnlyDictionary<string, string> details, string version, string actor,
        CancellationToken token)
    {
        var rows = await db.EventDetails.Where(row => row.EventId == eventId).ToListAsync(token);
        if (View(rows).Version != version) throw new DbUpdateConcurrencyException("The details changed since they were read.");
        var now = clock.GetUtcNow().UtcTicks;
        foreach (var row in rows.Where(row => !details.ContainsKey(row.Key))) db.Remove(row);
        foreach (var (key, value) in details)
        {
            var row = rows.FirstOrDefault(r => r.Key == key);
            if (row?.Value == value) continue;
            if (row == null) db.Add(row = new() { EventId = eventId, Key = key, Value = value, ChangedBy = actor });
            (row.Value, row.ChangedBy, row.ChangedTicks) = (value, actor, now);
        }
        // Two saves at once both change this row, and the second one fails.
        var revision = await db.AdminDocuments.SingleOrDefaultAsync(d => d.Id == RevisionId, token);
        if (revision == null) db.Add(revision = new() { Id = RevisionId, Data = "{}" });
        revision.Data = JsonSerializer.Serialize(new { eventId, actor, at = now });
        revision.Version = Guid.NewGuid();
        await db.SaveChangesAsync(token);
        return await Read(eventId, token);
    }

    /// <summary>
    /// The daily clean-up (L2-304 criterion 5): erases the details of every event whose page has expired, which is
    /// one no source lists, that did not end in the last 30 days and that is not kept. With no events at all
    /// nothing is erased, so a store that failed to answer cannot empty the details.
    /// </summary>
    public async Task<int> Erase(Application.IListings listings, CancellationToken token)
    {
        var held = await db.EventDetails.AsNoTracking().Select(row => row.EventId).Distinct().ToListAsync(token);
        if (held.Count == 0) return 0;
        if (await Live(db, listings, clock, token) is not { } live) return 0;
        var expired = held.Where(id => !live.Contains(id)).ToArray();
        foreach (var batch in expired.Chunk(200))
            await db.EventDetails.Where(row => batch.Contains(row.EventId)).ExecuteDeleteAsync(token);
        return expired.Length;
    }

    /// <summary>
    /// The ID of every event that still has a page: one a source lists, one that ended in the last 30 days or one
    /// that is kept. Null when no event is listed at all, so a store that failed to answer erases nothing.
    /// </summary>
    internal static async Task<HashSet<string>?> Live(FamilyDb db, Application.IListings listings, TimeProvider clock, CancellationToken token)
    {
        var inventory = await listings.ReadInventory(token);
        if (inventory.Upcoming.Value.Length == 0) return null;
        var live = inventory.Upcoming.Value.Concat(inventory.Ended.Value).Select(known => Verification.EventId(known.Item)).ToHashSet(StringComparer.Ordinal);
        var cutoff = (clock.GetUtcNow() - Verification.KeptFor).UtcTicks;
        foreach (var id in await db.KeptEvents.AsNoTracking().Where(row => row.EndedTicks > cutoff).Select(row => row.Id).ToListAsync(token))
            live.Add(id);
        return live;
    }

    private static StoredDetails View(List<EventDetailRow> rows)
    {
        var known = rows.Where(row => DetailKeys.All.Contains(row.Key)).OrderBy(row => row.Key, StringComparer.Ordinal).ToList();
        var latest = rows.MaxBy(row => row.ChangedTicks);
        var details = new Dictionary<string, JsonElement>();
        foreach (var row in known)
            try { details[row.Key] = JsonDocument.Parse(row.Value).RootElement.Clone(); }
            catch (JsonException) { /* An unreadable value is treated as absent. */ }
        // The version covers every row, known or not, so that any change is noticed.
        var version = rows.Count == 0 ? "0" : Convert.ToHexStringLower(System.Security.Cryptography.SHA256.HashData(
            System.Text.Encoding.UTF8.GetBytes(string.Join('\n', rows.OrderBy(r => r.Key, StringComparer.Ordinal)
                .Select(r => $"{r.Key}\t{r.ChangedTicks}\t{r.Value}")))))[..16];
        return new(details, version, latest?.ChangedBy, latest == null ? null : new DateTimeOffset(latest.ChangedTicks, TimeSpan.Zero));
    }
}
