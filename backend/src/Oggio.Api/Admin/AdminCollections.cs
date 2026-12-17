using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using Oggio.Application;
using Oggio.Application.Collections;
using Oggio.Application.Events;
using Oggio.Infrastructure;
using Oggio.Infrastructure.Collections;

namespace Oggio.Api;

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record NewCollection(string? Name);

public sealed record CollectionHero(string Src, string Focus);

/// <summary>One collection as the list shows it. <c>Subscribers</c> is null while its emails are off.</summary>
public sealed record CollectionRow(Guid Id, string Slug, string Name, string Tagline, string Status, DateTimeOffset? GoesLiveAt,
    CollectionHero? Hero, int Events, string Mode, int? Subscribers, DateTimeOffset EditedAt, string EditedBy);

public sealed record CollectionList(CollectionRow[] Rows);

public sealed class TakenSlugException(string slug) : Exception($"oggio.ca/c/{slug} is taken. Choose another name.");

/// <summary>
/// The team's collections (L2-325). They share one document, whose version protects each write across replicas.
/// </summary>
public sealed class AdminCollections(FamilyDb db, CollectionPages pages, IListings listings, IEventPhotos photos,
    AdminDirectory directory, TimeProvider clock)
{
    private const int LongestName = 60;

    // The document appears with the first collection.
    private Task<AdminDocument?> Load(CancellationToken token) =>
        db.AdminDocuments.SingleOrDefaultAsync(doc => doc.Id == CollectionStore.Id, token);

    private static CollectionBook Book(AdminDocument? row) =>
        row == null ? new() : JsonSerializer.Deserialize<CollectionBook>(row.Data)!;

    internal async Task<CollectionList> List(CancellationToken token)
    {
        var items = Book(await Load(token)).Collections;
        var showing = await Showing(items, token);
        return new([.. items.Select(item => Row(item, showing)).OrderByDescending(row => row.EditedAt)]);
    }

    internal async Task<CollectionRow> Read(Guid id, CancellationToken token)
    {
        var item = Book(await Load(token)).Collections.Find(item => item.Id == id) ?? throw new KeyNotFoundException();
        return Row(item, await Showing([item], token));
    }

    internal async Task<CollectionRow> Create(string? typed, CancellationToken token)
    {
        var name = typed?.Trim() ?? "";
        if (name.Length == 0) throw new ArgumentException("Enter a name.");
        if (name.Length > LongestName) throw new ArgumentException($"Use up to {LongestName} characters.");
        var slug = CollectionSlugs.From(name);
        if (slug.Length < CollectionSlugs.Shortest)
            throw new ArgumentException($"Use at least {CollectionSlugs.Shortest} letters or numbers.");

        var item = new StoredCollection(Guid.NewGuid(), new(name, "", "", slug, null, new("picked", []),
        [
            new("carousel") { Title = "Everything in this collection", Limit = 30 },
            new("signup") { Heading = "Get updates", Text = "We’ll email you when new events are added." }
        ])) { History = [new("Created", directory.Me.Name, clock.GetUtcNow())] };

        for (var attempt = 0; ; attempt++)
        {
            var row = await Load(token);
            var book = Book(row);
            if (!book.Slugs.TryAdd(slug, item.Id)) throw new TakenSlugException(slug);
            book.Collections.Add(item);
            if (row == null) db.AdminDocuments.Add(row = new() { Id = CollectionStore.Id, Data = "" });
            row.Data = JsonSerializer.Serialize(book);
            row.Version = Guid.NewGuid();
            try
            {
                await db.SaveChangesAsync(token);
                return Row(item, []);
            }
            // Someone else saved first, or made the document first. Their change is read and kept.
            catch (DbUpdateException) when (attempt < 2) { db.Entry(row).State = EntityState.Detached; }
        }
    }

    // The same events the public page would show, so the two never disagree.
    private async Task<HashSet<string>> Showing(IEnumerable<StoredCollection> items, CancellationToken token) =>
        [.. (await pages.Showing([.. items.SelectMany(item => item.Draft.Events.EventIds)], listings, photos, token)).Keys];

    private static CollectionRow Row(StoredCollection item, HashSet<string> showing)
    {
        var draft = item.Draft;
        var last = item.History[^1];
        return new(item.Id, item.Live?.Slug ?? draft.Slug, draft.Name, draft.Tagline,
            item.Live != null ? "published" : item.GoesLiveAt != null ? "scheduled" : "draft", item.GoesLiveAt,
            draft.Hero is { } hero ? new("/api/admin/photos/" + hero.PhotoId, hero.Focus) : null,
            draft.Events.EventIds.Count(showing.Contains), draft.Events.Mode, null, last.At, last.Actor);
    }
}
