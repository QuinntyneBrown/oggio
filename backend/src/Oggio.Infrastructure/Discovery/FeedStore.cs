using System.Text.Json;
using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Oggio.Application;
using Oggio.Application.Discovery;
using Oggio.Domain;
using Oggio.Infrastructure.Transfer;
namespace Oggio.Infrastructure.Discovery;

public sealed class FeedStore(FamilyDb db, PublicEventIndex index) : IFeedStore, IListings
{
    // A large source's save writes a snapshot of many megabytes and its kept events in one command. On a 10 DTU
    // database that took longer than SQL's default 30 seconds, so the Toronto drop-in feed was never saved.
    public const int SaveTimeoutSeconds = 120;
    private static readonly JsonSerializerOptions ReadOptions = new()
    {
        RespectNullableAnnotations = true,
        RespectRequiredConstructorParameters = true
    };

    internal static FeedSnapshot? Decode(FeedRow row)
    {
        try
        {
            var snapshot = JsonSerializer.Deserialize<FeedSnapshot>(row.Data, ReadOptions);
            return snapshot is { Source.Length: > 0, Listings: not null } && Id(snapshot.Source) == row.Id &&
                (snapshot.Details?.PendingAudience is not { } pending ||
                    pending.Length <= DetailChecks.MaxPending && snapshot.Details.MissingAudiences > 0 &&
                    Uri.TryCreate(snapshot.Source, UriKind.Absolute, out var source) &&
                    pending.All(p => p is { Title.Length: > 0 and <= 240, Venue.Length: > 0 and <= 240 } &&
                        p.Start >= snapshot.CheckedAt && p.Start - snapshot.CheckedAt < TimeSpan.FromDays(30) &&
                        p.End > p.Start && p.End - p.Start <= TimeSpan.FromDays(1) && Facts.PublicLink(p.Url) &&
                        source.IdnHost == new Uri(p.Url).IdnHost)) &&
                (snapshot.Details?.Hours is not { } hours || hours.CheckedAt <= snapshot.CheckedAt &&
                    hours.Closures.All(c => c is { Venue.Length: > 0 and <= 240 } &&
                        (c.Until == null || c.From < c.Until))) &&
                snapshot.Listings.All(item => item != null && ListingRules.Passes(item)) &&
                (row.CheckedAt == null || row.CheckedAt == snapshot.CheckedAt) ? snapshot : null;
        }
        catch (JsonException)
        {
            // Isolate an unreadable snapshot. The job will re-fetch it without conditional headers.
            return null;
        }
    }
    // SQL Server's indexed key is limited to 450 characters. Retain the full approved URL in the snapshot.
    public static string Id(string url) => url.Length <= 450 ? url : "sha256:" + Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(url)));
    // Snapshots can be many megabytes. SqlClient's asynchronous reader repeats work for every packet of
    // a large text value, which took 41 seconds on a quarter CPU in Azure. Read these rows synchronously.
    private FeedRow? Row(string id, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        return db.Feeds.Find(id);
    }
    // What each row's revision was when this scope read it, so a refresh cannot overwrite a later import.
    private readonly Dictionary<string, Guid?> observed = [];
    public Task<FeedSnapshot?> Find(string url, CancellationToken token)
    {
        var found = Row(Id(url), token);
        observed[Id(url)] = found?.Revision;
        if (found is { } row && (row.Data != "null" || !index.Moved.ContainsKey(Id(url)))) return Task.FromResult(Decode(row));
        // The refresh job moves to a new release only after the site does. Until it saves this
        // source at its new address, the one at the former address is the current one.
        return Task.FromResult(index.Moved.TryGetValue(Id(url), out var moved) &&
            Row(Id(moved.Former), token) is { } former ? Decode(former) is { } saved ? saved with { Source = url } : null : null);
    }
    public async Task Put(FeedSnapshot snapshot, CancellationToken token)
    {
        var data = JsonSerializer.Serialize(snapshot);
        var id = Id(snapshot.Source);
        var row = Row(id, token);
        // An import changed this source while it was being fetched. The next pass reads it again.
        if (observed.TryGetValue(id, out var seen) && row?.Revision != seen)
            throw new DbUpdateConcurrencyException("The source changed during the refresh.");
        if (row == null)
        {
            row = new FeedRow { Id = id, Data = data };
            db.Add(row);
        }
        else await Keep(row, snapshot, token);
        row.Data = data;
        row.Revision = Guid.NewGuid();
        row.CheckedAt = snapshot.CheckedAt;
        row.Health = JsonSerializer.Serialize(FeedHealth.Success(snapshot, SourceMonitor.Decode(row.Health)));
        Retire(row, snapshot);
        if (index.Moved.TryGetValue(id, out var moved) && Row(Id(moved.Former), token) is { Imported: not null } former)
        {
            Retire(former, snapshot);
            former.Revision = Guid.NewGuid();
        }
        var before = db.Database.GetCommandTimeout();
        db.Database.SetCommandTimeout(SaveTimeoutSeconds);
        try { await db.SaveChangesAsync(token); }
        finally { db.Database.SetCommandTimeout(before); }
        observed[id] = row.Revision;
    }
    // L2-298: an event this refresh no longer lists keeps its last facts for 30 days, so that its page can say it
    // has finished. The same pass erases the ones whose time is up.
    private async Task Keep(FeedRow row, FeedSnapshot snapshot, CancellationToken token)
    {
        var now = snapshot.CheckedAt;
        var expired = (now - Verification.KeptFor).UtcTicks;
        await db.KeptEvents.Where(kept => kept.EndedTicks <= expired).ExecuteDeleteAsync(token);
        if (row.Data == "null" || Decode(row) is not { } former) return;
        var listed = snapshot.Listings.Select(Verification.Key).ToHashSet();
        var gone = former.Listings.Where(item => !listed.Contains(Verification.Key(item)) && item.End > now - Verification.KeptFor)
            .DistinctBy(Verification.EventId).ToDictionary(Verification.EventId);
        if (gone.Count == 0) return;
        var known = await db.KeptEvents.Where(kept => gone.Keys.Contains(kept.Id)).Select(kept => kept.Id).ToListAsync(token);
        foreach (var (eventId, item) in gone.ExceptBy(known, pair => pair.Key))
            db.KeptEvents.Add(new()
            {
                Id = eventId, Data = JsonSerializer.Serialize(new KnownEvent(item, former.AsOf())),
                EndedTicks = (item.End < now ? item.End : now).UtcTicks
            });
    }

    public async Task<(KnownEvent Event, DateTimeOffset EndedAt)?> Kept(string shortId, CancellationToken token)
    {
        // The short ID is a prefix of the key, so this is a seek.
        var next = shortId[..^1] + (char)(shortId[^1] + 1);
        var row = await db.KeptEvents.AsNoTracking().Where(kept => kept.Id.CompareTo(shortId) >= 0 && kept.Id.CompareTo(next) < 0)
            .OrderBy(kept => kept.Id).FirstOrDefaultAsync(token);
        return row == null || JsonSerializer.Deserialize<KnownEvent>(row.Data, ReadOptions) is not { } kept ? null
            : (kept, new DateTimeOffset(row.EndedTicks, TimeSpan.Zero));
    }

    // A complete publisher response replaces what was imported. A partial one covers only the
    // occurrences it observed at least as recently as they were imported.
    private static void Retire(FeedRow row, FeedSnapshot snapshot)
    {
        if (row.Imported == null) return;
        if (snapshot.Details is not { Failed: > 0 } and not { Deferred: > 0 } and not { MissingAudiences: > 0 })
        {
            row.Imported = null;
            return;
        }
        if (EffectiveFeed.Imported(row) is not { } blocks) return;
        var covered = snapshot.Listings.DistinctBy(Verification.Key).ToDictionary(Verification.Key, item =>
            snapshot.Details!.Attempts.TryGetValue(snapshot.Details.Key(new Uri(item.Url)), out var at) ? at : snapshot.CheckedAt);
        var kept = blocks.Select(block => block with
        {
            Listings = block.Listings.Where(item =>
                !(covered.TryGetValue(Verification.Key(item), out var at) && at >= block.CheckedAt)).ToArray()
        }).Where(block => block.Listings.Length > 0).ToArray();
        row.Imported = kept.Length == 0 ? null : JsonSerializer.Serialize(kept);
    }
    public bool IsMerged => true; // PublicEventIndex uses Verification.Merge once per revision.
    public bool AwaitingSources => index.AwaitingSources;
    public const string FilmKey = "tmdb-films";
    public async Task<FilmCatalogue?> Films(CancellationToken token)
    {
        var json = await db.AdminDocuments.AsNoTracking().Where(d => d.Id == FilmKey)
            .Select(d => d.Data).SingleOrDefaultAsync(token);
        return json == null ? null : JsonSerializer.Deserialize<FilmCatalogue>(json);
    }

    // Operator listings retain their own verification times. Imports never write this document.
    public const string ManualEvents = "manual-published";
    public async Task<Listing[]> Read(CancellationToken token) => (await ReadInventory(token)).Listings;
    public Task<EventInventory> ReadInventory(CancellationToken token) => index.ReadInventory(
        CatalogueRevisions,
        (keys, cancellation) =>
        {
            cancellation.ThrowIfCancellationRequested();
            var formers = keys.Where(index.Moved.ContainsKey).ToDictionary(key => key, key => Id(index.Moved[key].Former));
            var wanted = keys.Concat(formers.Values).Distinct().ToArray();
            var local = db.TransferSources.AsNoTracking().Where(LocalPublication).ToDictionary(s => s.Id, s => s.Url);
            var feeds = new List<FeedSnapshot>();
            var held = new Dictionary<string, FeedRow>();
            var pair = formers.Keys.Concat(formers.Values).ToHashSet();
            // Decode each row as it arrives instead of holding all the JSON at once.
            foreach (var row in db.Feeds.AsNoTracking().Where(row => wanted.Contains(row.Id)).AsEnumerable())
                if (pair.Contains(row.Id)) held[row.Id] = row;
                else if (row.Imported == null && !local.ContainsKey(row.Id))
                {
                    if (Decode(row) is { } saved) feeds.Add(saved);
                }
                else feeds.AddRange(Blocks(row.Id, local.GetValueOrDefault(row.Id), row, null, null));
            foreach (var (key, formerId) in formers)
                feeds.AddRange(Blocks(key, local.GetValueOrDefault(key), held.GetValueOrDefault(key),
                    held.GetValueOrDefault(formerId), index.Moved[key].Url));
            if (keys.Contains(Verification.AdminSource) &&
                db.AdminDocuments.AsNoTracking().SingleOrDefault(d => d.Id == ManualEvents) is { } manual)
                foreach (var group in JsonSerializer.Deserialize<Listing[]>(manual.Data)!.GroupBy(item => item.VerifiedAt!.Value))
                    feeds.Add(new(Verification.AdminSource, group.Key, null, null, [.. group]));
            return Task.FromResult(feeds.ToArray());
        }, token, cancellation => ManagedSources.Active(db, cancellation),
        async cancellation => (await db.TransferSources.AsNoTracking().Where(LocalPublication)
            .Select(s => new { s.Id, s.Url }).ToListAsync(cancellation)).Select(s => (s.Id, s.Url)).ToArray());

    private static readonly System.Linq.Expressions.Expression<Func<TransferSourceRow, bool>> LocalPublication =
        source => source.Active && source.Approved && source.Published && source.Format.StartsWith("local-");

    private async Task<Dictionary<string, string?>> CatalogueRevisions(CancellationToken token)
    {
        var rows = await db.Feeds.AsNoTracking().Select(row => new { row.Id, row.CheckedAt, row.Revision }).ToListAsync(token);
        // The check time is part of the revision because a release still rolling out writes no new one.
        var found = rows.ToDictionary(row => row.Id, row => (string?)$"{row.CheckedAt:O}/{row.Revision:N}");
        foreach (var (key, moved) in index.Moved)
            if (found.TryGetValue(Id(moved.Former), out var former)) found[key] = found.GetValueOrDefault(key) + former;
        if (await db.AdminDocuments.AsNoTracking().Where(d => d.Id == ManualEvents)
            .Select(d => (Guid?)d.Version).SingleOrDefaultAsync(token) is Guid revision)
            found[Verification.AdminSource] = found.GetValueOrDefault(Verification.AdminSource) + "/" + revision.ToString("N");
        return found;
    }

    // One occurrence comes from one block: the newest imported copy, or the publisher's. Each block keeps
    // its own observation time. A granted local source is read from its imports alone.
    private IEnumerable<FeedSnapshot> Blocks(string key, string? granted, FeedRow? own, FeedRow? former, string? address)
    {
        var rows = new[] { own, former }.OfType<FeedRow>().ToArray();
        var publisher = granted != null ? null : rows.Where(r => r.Data != "null").Select(Decode).FirstOrDefault(s => s != null);
        if (publisher != null && address != null) publisher = publisher with { Source = address };
        var imported = rows.SelectMany(r => EffectiveFeed.Imported(r) ?? []).OrderByDescending(b => b.CheckedAt).ToArray();
        if (imported.Length == 0) return publisher == null ? [] : [publisher];
        var source = address ?? granted ?? publisher?.Source ?? imported[0].Source;
        if (Id(source) != key) return [];
        var taken = new HashSet<(string, DateTimeOffset, string)>();
        var blocks = new List<FeedSnapshot>();
        foreach (var block in imported)
        {
            var listings = block.Listings.Where(item => taken.Add(Verification.Key(item))).ToArray();
            blocks.Add(new(source, block.CheckedAt, null, null, listings) { GeneratedAt = block.GeneratedAt, Imported = true });
        }
        if (publisher != null)
            blocks.Add(publisher with { Listings = publisher.Listings.Where(item => !taken.Contains(Verification.Key(item))).ToArray() });
        return blocks;
    }
}
