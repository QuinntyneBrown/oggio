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

/// <summary>The Details group of the editor, with the version it was opened at (L2-326).</summary>
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record CollectionDetails(int Version, string? Name, string? Tagline, string? Intro, string? Slug);

public sealed record CollectionHero(string Src, string Focus);

/// <summary>One collection as the list shows it. <c>Subscribers</c> is null while its emails are off.</summary>
public sealed record CollectionRow(Guid Id, string Slug, string Name, string Tagline, string Status, DateTimeOffset? GoesLiveAt,
    CollectionHero? Hero, int Events, string Mode, int? Subscribers, DateTimeOffset EditedAt, string EditedBy);

public sealed record CollectionList(CollectionRow[] Rows);

public sealed record CollectionWords(string Name, string Tagline, string Intro, string Slug);

/// <summary>One collection as its editor opens it. <c>History</c> is newest first.</summary>
public sealed record CollectionDetail(CollectionRow Row, CollectionWords Draft, int Version, CollectionChange[] History);

/// <summary>A detail that breaks a rule, with the field to show it under.</summary>
public sealed class CollectionFieldException(string name, string message) : Exception(message)
{
    public string Field => name;
}

public sealed class StaleCollectionException(CollectionChange last) : Exception($"{last.Actor} changed this collection.")
{
    public CollectionChange Last => last;
}

public sealed class TakenSlugException(string slug) : Exception($"oggio.ca/c/{slug} is taken. Choose another name.");

/// <summary>
/// The team's collections (L2-325). They share one document, whose version protects each write across replicas.
/// </summary>
public sealed class AdminCollections(FamilyDb db, CollectionPages pages, IListings listings, IEventPhotos photos,
    AdminDirectory directory, TimeProvider clock)
{
    private const int LongestName = 60;
    private const int LongestTagline = 100;
    private const int LongestIntro = 600;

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

    internal async Task<CollectionDetail> Read(Guid id, CancellationToken token) =>
        await Detail(Book(await Load(token)).Collections.Find(item => item.Id == id) ?? throw new KeyNotFoundException(), token);

    private async Task<CollectionDetail> Detail(StoredCollection item, CancellationToken token) =>
        new(Row(item, await Showing([item], token)), Words(item.Draft), item.Version, [.. item.History.AsEnumerable().Reverse()]);

    private static CollectionWords Words(CollectionDraft draft) => new(draft.Name, draft.Tagline, draft.Intro, draft.Slug);

    /// <summary>Saves the details to the draft. Families see them after the next publish.</summary>
    internal async Task<CollectionDetail> Save(Guid id, CollectionDetails typed, CancellationToken token)
    {
        var next = Checked(typed);
        for (var attempt = 0; ; attempt++)
        {
            var row = await Load(token) ?? throw new KeyNotFoundException();
            var book = Book(row);
            var index = book.Collections.FindIndex(item => item.Id == id);
            if (index < 0) throw new KeyNotFoundException();
            var item = book.Collections[index];
            if (item.Version != typed.Version) throw new StaleCollectionException(item.History[^1]);
            var before = Words(item.Draft);
            if (before == next) return await Detail(item, token);

            if (before.Slug != next.Slug) item = Move(item, next.Slug, book.Slugs);
            item = item with
            {
                Version = item.Version + 1,
                Draft = item.Draft with { Name = next.Name, Tagline = next.Tagline, Intro = next.Intro, Slug = next.Slug },
                History = [.. item.History, new(Changes(before, next), directory.Me.Name, clock.GetUtcNow())]
            };
            book.Collections[index] = item;
            row.Data = JsonSerializer.Serialize(book);
            row.Version = Guid.NewGuid();
            try
            {
                await db.SaveChangesAsync(token);
                return await Detail(item, token);
            }
            // Another collection may have been saved first. The version says whether it was this one.
            catch (DbUpdateException) when (attempt < 2) { db.Entry(row).State = EntityState.Detached; }
        }
    }

    private static CollectionWords Checked(CollectionDetails typed)
    {
        var name = typed.Name?.Trim() ?? "";
        var tagline = typed.Tagline?.Trim() ?? "";
        var intro = (typed.Intro ?? "").ReplaceLineEndings("\n").Trim();
        var slug = typed.Slug ?? "";
        if (name.Length == 0) throw new CollectionFieldException("name", "Enter a name.");
        foreach (var (field, value, longest) in new[] { ("name", name, LongestName), ("tagline", tagline, LongestTagline), ("intro", intro, LongestIntro) })
            if (value.Length > longest) throw new CollectionFieldException(field, $"Use up to {longest} characters.");
        if (CollectionSlugs.Problem(slug) is { } problem) throw new CollectionFieldException("slug", problem);
        return new(name, tagline, intro, slug);
    }

    // An address that was never published is let go. One that was stays with its collection, and can be used again by it.
    private static StoredCollection Move(StoredCollection item, string slug, Dictionary<string, Guid?> slugs)
    {
        var known = slugs.TryGetValue(slug, out var owner);
        if (known && owner != item.Id) throw new CollectionFieldException("slug", "That link is taken. Choose another.");
        if (item.UnpublishedSlug is { } unused) slugs.Remove(unused);
        slugs[slug] = item.Id;
        return item with { UnpublishedSlug = known ? null : slug };
    }

    private static string Changes(CollectionWords before, CollectionWords next)
    {
        var parts = new List<string>();
        if (before.Name != next.Name) parts.Add("name");
        if (before.Tagline != next.Tagline) parts.Add("tagline");
        if (before.Intro != next.Intro) parts.Add("introduction");
        if (before.Slug != next.Slug) parts.Add("link");
        return "changed the " + (parts.Count == 1 ? parts[0] : string.Join(", ", parts[..^1]) + " and " + parts[^1]);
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
        ])) { UnpublishedSlug = slug, History = [new("created it", directory.Me.Name, clock.GetUtcNow())] };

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
