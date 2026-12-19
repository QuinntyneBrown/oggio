using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Oggio.Application.Collections;
using Oggio.Domain;
using Oggio.Infrastructure;
using Oggio.Infrastructure.Carousels;

namespace Oggio.Api;

internal sealed class StaleCarouselException(string message) : Exception(message);
internal sealed class GoneCarouselException() : Exception("This carousel can no longer be restored.");

// One policy per request for Today, the full list and the editor (L2-368).
public sealed class CarouselVisibility(IConfiguration config)
{
    public bool Filter { get; } = config.GetValue<bool>("Carousels:ApplyVisibilityRules");
}

public sealed partial class AdminCarousels(FamilyDb db, AdminCatalogue catalogue,
    AdminDirectory directory, TimeProvider clock, SuggestionStore suggestions,
    ICollectionStore collections, CarouselVisibility visibility, ItemTagStore tags)
{
    private const int LiveLimit = 20;
    private static readonly TimeSpan Restorable = TimeSpan.FromMinutes(1);

    internal sealed record StoredCarousel(Guid Id, string Slug, CarouselDraft Draft, List<CarouselChange> History,
        string Status = "draft");
    private sealed record Removed(StoredCarousel Item, int Index, string By, DateTimeOffset Until);
    private sealed class CarouselBook
    {
        public List<StoredCarousel> Carousels { get; init; } = [];
        public List<Removed> Deleted { get; init; } = [];
        public int Version { get; set; }
        public CarouselChange? Last { get; set; }

        public StoredCarousel Find(Guid id) =>
            Carousels.FirstOrDefault(item => item.Id == id) ?? throw new KeyNotFoundException();
    }

    private Task<AdminDocument> Load(CancellationToken token) =>
        db.AdminDocuments.SingleAsync(doc => doc.Id == "carousels", token);
    private static CarouselBook Book(AdminDocument row) => JsonSerializer.Deserialize<CarouselBook>(row.Data)!;

    // The household read path: published definitions alone, in the team's order.
    internal async Task<StoredCarousel[]> Live(DateOnly today, CancellationToken token) =>
        [.. Book(await Load(token)).Carousels.Where(item => item.Status == "live" &&
            (!visibility.Filter || !(item.Draft.ShowFrom > today) && !(item.Draft.ShowUntil < today)))];

    // Every collection, and whether it fills a carousel now or will at its time.
    private async Task<Dictionary<Guid, bool>> Collections(bool needed, CancellationToken token) =>
        needed && await collections.Revision(token) != null
            ? (await collections.Read(token)).Collections.ToDictionary(item => item.Id, item => item.Live != null || item.GoesLiveAt != null) : [];

    // Whether some item carries each of these tags (L2-412 criteria 6 and 7).
    private async Task<HashSet<string>> Carried(IEnumerable<string> wanted, CancellationToken token)
    {
        var carried = new HashSet<string>(StringComparer.Ordinal);
        foreach (var key in wanted.Select(TagRules.Key).Distinct())
            if (await tags.Carried(key, token)) carried.Add(key);
        return carried;
    }

    internal async Task<CarouselList> List(CancellationToken token) => await List(Book(await Load(token)), token);

    private async Task<CarouselList> List(CarouselBook book, CancellationToken token)
    {
        var items = book.Carousels;
        var events = items.Any(item => item.Draft.EventIds.Length > 0)
            ? (await catalogue.Upcoming(token, checkSample: visibility.Filter, includeUnderway: !visibility.Filter)).ToDictionary(e => e.Card.Id, e => e.Card) : [];
        var ready = await Collections(items.Any(item => item.Draft.Kind == "collections"), token);
        var carried = await Carried(items.SelectMany(item => item.Draft.Tags ?? []), token);
        var topUps = (await suggestions.Read(token)).TopUps;
        var zone = TimeZoneInfo.FindSystemTimeZoneById("America/Toronto");
        var today = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(clock.GetUtcNow(), zone).DateTime);
        CarouselRow Row(StoredCarousel item)
        {
            var draft = item.Draft;
            var count = draft.EventIds.Count(events.ContainsKey);
            var chosen = draft.Collections?.Where(ready.ContainsKey).ToArray();
            var issue = chosen?.Any(id => ready[id]) == false ? "Needs a collection" :
                draft.Tags?.Any(tag => carried.Contains(TagRules.Key(tag))) == false ? "Needs a tag" :
                !visibility.Filter ? null :
                draft.Kind == "editorial" && count < 3 ? "Needs 3 events" :
                draft.ShowFrom > today ? "Starts " + draft.ShowFrom.Value.ToString("d MMM", CultureInfo.InvariantCulture) :
                draft.ShowUntil < today ? "Ended " + draft.ShowUntil.Value.ToString("d MMM", CultureInfo.InvariantCulture) : null;
            var waiting = draft.TopUp == "off" ? 0
                : topUps.GetValueOrDefault(item.Id)?.Waiting.Count(e => events.ContainsKey(e.Id)) ?? 0;
            return new(item.Id, draft.Title, draft.Kind, draft.Size, item.Status, draft.Rule, draft.Signal, count,
                issue, waiting, visibility.Filter && draft.Kind == "editorial" ? SampleCheck.Summary(draft,
                    draft.EventIds.Where(events.ContainsKey).Select(id => events[id]), clock.GetUtcNow()) : null) { Collections = chosen?.Length, Tags = draft.Tags };
        }
        return new([.. items.Select(Row)], book.Version);
    }

    private async Task<Dictionary<string, PickedEvent>> Available(bool needed, CancellationToken token) =>
        needed ? (await catalogue.Upcoming(token, includeUnderway: !visibility.Filter)).ToDictionary(e => e.Card.Id, e => e.Card) : [];

    internal async Task<CarouselDetail> Read(Guid id, CancellationToken token)
    {
        var book = Book(await Load(token));
        var item = book.Find(id);
        if (item.Draft.Collections is { } chosen)
        {
            var known = await Collections(true, token);
            item = item with { Draft = item.Draft with { Collections = [.. chosen.Where(known.ContainsKey)] } };
        }
        return await Full(item, await Available(item.Draft.Kind == "editorial", token), token);
    }

    // The carousel with what the model has waiting for it and has added to it.
    private async Task<CarouselDetail> Full(StoredCarousel item, Dictionary<string, PickedEvent> events,
        CancellationToken token)
    {
        var detail = Detail(item, events);
        var state = (await suggestions.Read(token)).TopUps.GetValueOrDefault(item.Id);
        if (state == null) return detail;
        return detail with
        {
            Waiting = item.Draft.TopUp == "off" ? [] : [.. state.Waiting.Where(e => events.ContainsKey(e.Id))
                .Select(e => new CarouselMatch(events[e.Id], e.Reason))],
            AddedByAi = state.Added.Where(e => detail.Draft.EventIds.Contains(e.Key)).ToDictionary()
        };
    }

    internal async Task<CarouselDetail> Skip(Guid id, string[] eventIds, CancellationToken token)
    {
        Book(await Load(token)).Find(id);
        await suggestions.Change(book =>
        {
            var state = book.TopUp(id);
            state.Refused.UnionWith(eventIds);
            state.Waiting.RemoveAll(e => eventIds.Contains(e.Id));
        }, token);
        return await Read(id, token);
    }

    private static CarouselDetail Detail(StoredCarousel item, Dictionary<string, PickedEvent> events)
    {
        var ids = item.Draft.EventIds.Where(events.ContainsKey).ToArray();
        return new(item.Id, item.Slug, item.Draft with { EventIds = ids }, [.. ids.Select(id => events[id])],
            [.. item.History.AsEnumerable().Reverse()], item.Status);
    }

    // `origin` opens the history of a draft that did not start blank.
    internal async Task<CarouselDetail> Save(Guid? id, CarouselDraft draft, CancellationToken token,
        string? origin = null)
    {
        draft = draft.Normalized();
        draft.Validate();
        if (id == null && draft.Version != 0) throw new ArgumentException("Create a new draft without a version.");
        Dictionary<string, PickedEvent>? events = null;
        AdminDocument? topUps = null;
        var ready = await Collections(draft.Kind == "collections", token);
        var row = await Load(token);
        for (var attempt = 0; ; attempt++)
        {
            var book = Book(row);
            var previous = id is Guid key ? book.Find(key) : null;
            if (previous != null && previous.Draft.Version != draft.Version)
                throw Stale(previous.History[^1], clock.GetUtcNow());
            if (previous != null && previous.Draft.Kind != draft.Kind) throw new ArgumentException("The kind cannot be changed.");
            if (draft.Collections is { } chosen)
            {
                // One chosen earlier stays while it is unpublished, and goes once it is deleted.
                var before = previous?.Draft.Collections ?? [];
                var kept = chosen.Where(key => ready.ContainsKey(key) || !before.Contains(key)).ToArray();
                if (kept.Length == 0 || kept.Except(before).Any(key => !ready.GetValueOrDefault(key)))
                    throw new ArgumentException(CarouselDraft.ChooseCollections);
                draft = draft with { Collections = kept };
            }
            if (draft.Tags is { } wanted)
            {
                // One chosen earlier stays although nothing carries it any more. A new one must be in use.
                var before = (previous?.Draft.Tags ?? []).Select(TagRules.Key).ToHashSet(StringComparer.Ordinal);
                var added = wanted.Where(tag => !before.Contains(TagRules.Key(tag))).ToArray();
                if (added.Length > 0 && (await Carried(added, token)).Count != added.Select(TagRules.Key).Distinct().Count())
                    throw new ArgumentException(CarouselDraft.TagsInUse);
            }
            // Recheck the draft on each retry without fetching the catalogue again.
            if (events == null)
            {
                events = await Available(draft.EventIds.Length > 0, token);
                if (draft.EventIds.Any(eventId => string.IsNullOrWhiteSpace(eventId) || !events.ContainsKey(eventId)))
                    throw new ArgumentException("Choose only upcoming published events.");
            }

            var updated = draft with { Version = draft.Version + 1 };
            StoredCarousel item;
            string summary;
            if (previous != null)
            {
                summary = Changes(previous.Draft, draft);
                // Stored with this save, so a removed event is never proposed again.
                if (draft.Kind == "editorial")
                    topUps = await suggestions.Stage(kept => kept.TopUp(previous.Id).Saved(
                        previous.Draft.EventIds, draft.EventIds), token);
                item = previous with { Draft = updated };
                book.Carousels[book.Carousels.IndexOf(previous)] = item;
            }
            else
            {
                summary = origin ?? "Draft created";
                item = new(Guid.NewGuid(), Slug(draft.Title, book.Carousels), updated, []);
                book.Carousels.Add(item);
            }
            // Capture the actor's name at save time. Removing their account cannot rewrite history.
            item.History.Add(new(summary, directory.Me.Name, clock.GetUtcNow()));
            book.Version++;
            book.Last = item.History[^1];
            row.Data = JsonSerializer.Serialize(book);
            row.Version = Guid.NewGuid();
            try
            {
                await db.SaveChangesAsync(token);
                return await Full(item, events, token);
            }
            catch (DbUpdateConcurrencyException) when (attempt < 2)
            {
                // Another replica changed the book. Retry an unrelated edit, but reject a stale draft above.
                await db.Entry(row).ReloadAsync(token);
                // The next attempt stages the top-up record again from what is stored.
                if (topUps != null) await db.Entry(topUps).ReloadAsync(token);
            }
        }
    }

    internal Task<CarouselList> Publish(Guid id, int version, string summary, CancellationToken token) =>
        Change(version, (book, now) =>
        {
            var item = book.Find(id);
            if (item.Status == "live") return;
            if (book.Carousels.Count(other => other.Status == "live") >= LiveLimit)
                throw new StaleCarouselException($"{LiveLimit} carousels are live. Pause one first.");
            Set(book, item, item with { Status = "live" }, summary, now);
        }, token);

    internal Task<CarouselList> Pause(Guid id, int version, CancellationToken token) =>
        Change(version, (book, now) =>
        {
            var item = book.Find(id);
            if (item.Status == "live") Set(book, item, item with { Status = "paused" }, "Paused", now);
        }, token);

    internal Task<CarouselList> Order(Guid[] ids, int version, CancellationToken token) =>
        Change(version, (book, now) =>
        {
            if (ids.Length != book.Carousels.Count || ids.Distinct().Count() != ids.Length)
                throw new ArgumentException("List every carousel once.");
            var before = book.Carousels.ToList();
            var after = ids.Select(book.Find).ToList();
            // The row that travelled furthest is the one the admin moved.
            var moved = after.Select((item, i) => (item, i, far: Math.Abs(before.IndexOf(item) - i)))
                .MaxBy(x => x.far);
            book.Carousels.Clear();
            book.Carousels.AddRange(after);
            if (moved.far > 0)
                Set(book, moved.item, moved.item, $"Moved to position {moved.i + 1}", now);
        }, token);

    internal Task<CarouselList> Delete(Guid id, int version, CancellationToken token) =>
        Change(version, (book, now) =>
        {
            var item = book.Find(id);
            var index = book.Carousels.IndexOf(item);
            item.History.Add(new("Deleted", directory.Me.Name, now));
            book.Last = item.History[^1];
            book.Carousels.RemoveAt(index);
            book.Deleted.Add(new(item, index, directory.Me.Id, now + Restorable));
        }, token);

    // Undo belongs to the admin who deleted, for one minute. It needs no version: it only puts a row back.
    internal Task<CarouselList> Restore(Guid id, CancellationToken token) =>
        Change(null, (book, now) =>
        {
            var removed = book.Deleted.FirstOrDefault(x => x.Item.Id == id && x.By == directory.Me.Id && x.Until > now)
                ?? throw new GoneCarouselException();
            book.Deleted.Remove(removed);
            book.Carousels.Insert(Math.Min(removed.Index, book.Carousels.Count), removed.Item);
            var status = removed.Item.Status == "live" &&
                book.Carousels.Count(other => other.Status == "live") > LiveLimit ? "paused" : removed.Item.Status;
            Set(book, removed.Item, removed.Item with { Status = status }, "Restored", now);
        }, token);

    private void Set(CarouselBook book, StoredCarousel item, StoredCarousel next, string summary, DateTimeOffset now)
    {
        next.History.Add(new(summary, directory.Me.Name, now));
        book.Last = next.History[^1];
        book.Carousels[book.Carousels.IndexOf(item)] = next;
    }

    private async Task<CarouselList> Change(int? version, Action<CarouselBook, DateTimeOffset> change,
        CancellationToken token)
    {
        var row = await Load(token);
        var book = Book(row);
        var now = clock.GetUtcNow();
        if (version is int seen && seen != book.Version) throw Stale(book.Last, now);
        change(book, now);
        book.Deleted.RemoveAll(x => x.Until <= now);
        book.Version++;
        row.Data = JsonSerializer.Serialize(book);
        row.Version = Guid.NewGuid();
        try { await db.SaveChangesAsync(token); }
        catch (DbUpdateConcurrencyException)
        {
            await db.Entry(row).ReloadAsync(token);
            throw Stale(Book(row).Last, now);
        }
        return await List(book, token);
    }

    private static StaleCarouselException Stale(CarouselChange? last, DateTimeOffset now)
    {
        if (last == null) return new("The carousels changed. Here is the latest.");
        var minutes = (int)(now - last.At).TotalMinutes;
        var when = minutes switch
        {
            <= 0 => "just now",
            1 => "1 minute ago",
            _ => $"{minutes} minutes ago"
        };
        return new($"{last.Actor} changed this carousel {when}.");
    }

    [GeneratedRegex("[^a-z0-9]+")]
    private static partial Regex Separator();

    private static string Slug(string title, List<StoredCarousel> items)
    {
        var root = Separator().Replace(title.ToLowerInvariant(), "-").Trim('-');
        if (root.Length == 0) root = "carousel";
        var taken = items.Select(item => item.Slug).ToHashSet();
        // The weekend row's own address (L2-246).
        taken.Add("this-weekend");
        var slug = root;
        for (var i = 2; taken.Contains(slug); i++) slug = $"{root}-{i}";
        return slug;
    }

    private static string Changes(CarouselDraft before, CarouselDraft after)
    {
        var fields = new List<string>();
        if (before.Title != after.Title) fields.Add("Title");
        if (before.Note != after.Note) fields.Add("Note");
        if (before.Size != after.Size) fields.Add("Size");
        if (before.ShowFrom != after.ShowFrom || before.ShowUntil != after.ShowUntil) fields.Add("Dates");
        if (before.Rule != after.Rule) fields.Add("Rule");
        if (before.Signal != after.Signal) fields.Add("Signal");
        if (!(before.Collections ?? []).SequenceEqual(after.Collections ?? [])) fields.Add("Collections");
        if (before.Combine != after.Combine) fields.Add("Combine");
        if (!(before.Tags ?? []).SequenceEqual(after.Tags ?? [])) fields.Add("Tags");
        if (before.Match != after.Match) fields.Add("Match");
        if (before.Query != after.Query) fields.Add("Query");
        if (!(before.Shows ?? []).SequenceEqual(after.Shows ?? [])) fields.Add("Show");
        if (before.Limit != after.Limit) fields.Add("Show up to");
        if ((before.TopUp ?? (before.Kind == "editorial" ? "approve" : null)) != after.TopUp) fields.Add("Top-up");
        var added = after.EventIds.Except(before.EventIds).Count();
        var removed = before.EventIds.Except(after.EventIds).Count();
        if (added > 0) fields.Add(added == 1 ? "1 event added" : $"{added} events added");
        if (removed > 0) fields.Add(removed == 1 ? "1 event removed" : $"{removed} events removed");
        if (added + removed == 0 && !before.EventIds.SequenceEqual(after.EventIds)) fields.Add("Event order");
        return fields.Count == 0 ? "Draft saved" : string.Join(", ", fields);
    }
}
