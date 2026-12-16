using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Oggio.Infrastructure;

namespace Oggio.Api;

internal sealed class StaleCarouselException(string message) : Exception(message);
internal sealed class GoneCarouselException() : Exception("This carousel can no longer be restored.");

public sealed partial class AdminCarousels(FamilyDb db, AdminCatalogue catalogue,
    AdminDirectory directory, TimeProvider clock)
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
            !(item.Draft.ShowFrom > today) && !(item.Draft.ShowUntil < today))];

    internal async Task<CarouselList> List(CancellationToken token) => await List(Book(await Load(token)), token);

    private async Task<CarouselList> List(CarouselBook book, CancellationToken token)
    {
        var items = book.Carousels;
        var events = await Available(items.Any(item => item.Draft.EventIds.Length > 0), token);
        var zone = TimeZoneInfo.FindSystemTimeZoneById("America/Toronto");
        var today = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(clock.GetUtcNow(), zone).DateTime);
        CarouselRow Row(StoredCarousel item)
        {
            var draft = item.Draft;
            var count = draft.EventIds.Count(events.ContainsKey);
            var issue = draft.Kind == "editorial" && count < 3 ? "Needs 3 events" :
                draft.ShowFrom > today ? "Starts " + draft.ShowFrom.Value.ToString("d MMM", CultureInfo.InvariantCulture) :
                draft.ShowUntil < today ? "Ended " + draft.ShowUntil.Value.ToString("d MMM", CultureInfo.InvariantCulture) : null;
            return new(item.Id, draft.Title, draft.Kind, draft.Size, item.Status, draft.Rule, draft.Signal, count, issue);
        }
        return new([.. items.Select(Row)], book.Version);
    }

    private async Task<Dictionary<string, PickedEvent>> Available(bool needed, CancellationToken token) =>
        needed ? (await catalogue.Upcoming(token)).ToDictionary(e => e.Card.Id, e => e.Card) : [];

    internal async Task<CarouselDetail> Read(Guid id, CancellationToken token)
    {
        var book = Book(await Load(token));
        var item = book.Find(id);
        return Detail(item, await Available(item.Draft.EventIds.Length > 0, token));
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
        var row = await Load(token);
        for (var attempt = 0; ; attempt++)
        {
            var book = Book(row);
            var previous = id is Guid key ? book.Find(key) : null;
            if (previous != null && previous.Draft.Version != draft.Version)
                throw Stale(previous.History[^1], clock.GetUtcNow());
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
                if (previous.Draft.Kind != draft.Kind) throw new ArgumentException("The kind cannot be changed.");
                summary = Changes(previous.Draft, draft);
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
                return Detail(item, events);
            }
            catch (DbUpdateConcurrencyException) when (attempt < 2)
            {
                // Another replica changed the book. Retry an unrelated edit, but reject a stale draft above.
                await db.Entry(row).ReloadAsync(token);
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
        var added = after.EventIds.Except(before.EventIds).Count();
        var removed = before.EventIds.Except(after.EventIds).Count();
        if (added > 0) fields.Add(added == 1 ? "1 event added" : $"{added} events added");
        if (removed > 0) fields.Add(removed == 1 ? "1 event removed" : $"{removed} events removed");
        if (added + removed == 0 && !before.EventIds.SequenceEqual(after.EventIds)) fields.Add("Event order");
        return fields.Count == 0 ? "Draft saved" : string.Join(", ", fields);
    }
}
