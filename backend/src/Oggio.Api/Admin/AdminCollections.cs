using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using Oggio.Api.Email;
using Oggio.Application;
using Oggio.Application.Collections;
using Oggio.Application.Events;
using Oggio.Domain;
using Oggio.Infrastructure;
using Oggio.Infrastructure.Collections;
using Oggio.Infrastructure.Images;

namespace Oggio.Api;

/// <summary>The choices of the Email updates tab (L2-339 criteria 1, 4 and 5).</summary>
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record EmailChoices(bool On, string? Every, string? Headline, string? Intro);

/// <summary>
/// What stands beside the choices: counts only, never an address (L2-339 criteria 2, 3 and 8). <c>Weekly</c> and
/// <c>Monthly</c> are the next times of each, and <c>Events</c> the first six of the <c>New</c> that would go now.
/// </summary>
public sealed record CollectionEmailSummary(int Subscribers, int ThisWeek, DateTimeOffset? LastSent, DateTimeOffset Weekly,
    DateTimeOffset Monthly, int New, CollectionEvent[] Events);

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record NewCollection(string? Name);

/// <summary>What the editor saves, with the version it was opened at (L2-326 to L2-329).</summary>
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public record CollectionDetails(int Version, string? Name, string? Tagline, string? Intro, string? Slug,
    [property: JsonRequired] HeroImage? Hero, [property: JsonRequired] string[]? EventIds,
    [property: JsonRequired] CollectionSection?[]? Sections, string Mode = "picked", string? Rule = "",
    EmailChoices? Emails = null, string[]? RestaurantIds = null);

/// <summary>A save that families see now, or at a time on Toronto's clock such as 2026-06-15T07:00 (L2-330 criterion 3).</summary>
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record PublishRequest(int Version, string? Name, string? Tagline, string? Intro, string? Slug, HeroImage? Hero,
    string[]? EventIds, CollectionSection?[]? Sections, string Mode = "picked", string? Rule = "", EmailChoices? Emails = null,
    DateTime? GoesLiveAt = null, string[]? RestaurantIds = null)
    : CollectionDetails(Version, Name, Tagline, Intro, Slug, Hero, EventIds, Sections, Mode, Rule, Emails, RestaurantIds);

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record CollectionVersion(int Version);

/// <summary>A search for events to add, leaving out those already in the list (L2-328 criterion 6).</summary>
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record CollectionEventSearch(string? Q, string[]? Except);

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record CollectionRuleText(string? Rule);

/// <summary>
/// What a rule chooses now (L2-328 criteria 7 and 8). <c>Events</c> are the first hundred, enough to start a
/// hand-picked list from. <c>NoPicture</c> more match but have no described picture.
/// </summary>
public sealed record CollectionRuleMatch(int Count, CollectionEvent[] Events, int NoPicture);

/// <summary>An event as the editor lists it (L2-328 criterion 7).</summary>
public sealed record CollectionEvent(string Id, string Title, string Day, string Venue, string Activity, string Photo);

public sealed record CollectionHero(string Src, string Focus);

/// <summary>One collection as the list shows it. <c>Subscribers</c> is null while its emails are off or cannot go out.</summary>
public sealed record CollectionRow(Guid Id, string Slug, string Name, string Tagline, string Status, DateTimeOffset? GoesLiveAt,
    CollectionHero? Hero, int Events, string Mode, int? Subscribers, DateTimeOffset EditedAt, string EditedBy);

public sealed record CollectionList(CollectionRow[] Rows);

/// <summary>An image the team can use as a hero, with its description (L2-327 criterion 2).</summary>
public sealed record HeroChoice(string PhotoId, string Alt)
{
    /// <summary>Made with Nano Banana, here or by og (L2-365 criterion 5).</summary>
    public bool Generated { get; init; }
}

/// <summary>
/// A collection a carousel can show: any other that is published or scheduled (L2-329 criterion 4). <c>Events</c> counts
/// those families would see, and <c>Photos</c> are the first few for the preview.
/// </summary>
public sealed record CollectionChoice(Guid Id, string Name, int Events, string[] Photos);

/// <summary>
/// One collection as its editor opens it. <c>Events</c> and <c>Featured</c> are those of its events that families could
/// see now. A rule's are the first hundred, and the row counts them all. <c>Unpublished</c> says that a published
/// collection has saved changes families do not see yet. <c>EmailsReady</c> says that its emails can go out.
/// <c>History</c> is newest first.
/// </summary>
public sealed record CollectionDetail(CollectionRow Row, CollectionWords Draft, CollectionEvent[] Events, string Rule, int NoPicture,
    CollectionSection[] Sections, CollectionEvent[] Featured, CollectionChoice[] Others, EmailChoices Emails,
    bool EmailsReady, bool Unpublished, int Version, CollectionChange[] History)
{
    /// <summary>The collection's restaurants in order, each with whether families can see it now (L2-383).</summary>
    public CollectionRestaurant[] Restaurants { get; init; } = [];
}

/// <summary><c>Status</c> is draft, published, closed or removed. Only a published restaurant shows on the page.</summary>
public sealed record CollectionRestaurant(string Id, string Slug, string Name, string Cuisine, string Status);

public sealed class StaleCollectionException(CollectionChange last) : Exception($"{last.Actor} changed this collection.")
{
    public CollectionChange Last => last;
}

/// <summary>A test email that can't be sent, with the reason to show.</summary>
public sealed class CannotTestException(string message) : Exception(message);

public sealed class TakenSlugException(string slug) : Exception($"oggio.ca/c/{slug} is taken. Choose another name.");

/// <summary>
/// The team's collections (L2-325). They share one document, whose version protects each write across replicas.
/// </summary>
public sealed class AdminCollections(FamilyDb db, CollectionEvents events, CollectionPages pages, IListings listings, IEventPhotos photos,
    IScores scores, AdminDirectory directory, AdminCatalogue catalogue, CollectionMail mail, CollectionSignups signups, CollectionUpdates updates,
    ICollectionStore store, TimeProvider clock, IEventTags tags)
{
    private const int LongestSearch = 100;
    private const int MostCovers = 24;
    private const int MostOffered = 6;
    private const int MostPreviewed = 5;
    private const string PhotoPath = "/api/admin/photos/";
    private static readonly TimeZoneInfo Toronto = TimeZoneInfo.FindSystemTimeZoneById("America/Toronto");
    private static readonly TimeSpan UnusedFor = TimeSpan.FromDays(1);

    // The document appears with the first collection.
    private Task<AdminDocument?> Load(CancellationToken token) =>
        db.AdminDocuments.SingleOrDefaultAsync(doc => doc.Id == CollectionStore.Id, token);

    private Task<CollectionEvents.Open> Open(CancellationToken token) => events.Read(new(listings, photos, scores, tags), token);

    private static CollectionBook Book(AdminDocument? row) =>
        row == null ? new() : JsonSerializer.Deserialize<CollectionBook>(row.Data)!;

    internal async Task<CollectionList> List(CancellationToken token)
    {
        var items = Book(await Load(token)).Collections;
        if (items.Count == 0) return new([]);
        var open = await Open(token);
        var rows = new List<CollectionRow>();
        var lists = await signups.Count(clock.GetUtcNow(), token);
        foreach (var item in items) rows.Add(Row(item, lists, (await open.Of(item.Draft.Events, token)).Events.Length));
        return new([.. rows.OrderByDescending(row => row.EditedAt)]);
    }

    internal async Task<CollectionDetail> Read(Guid id, CancellationToken token)
    {
        var book = Book(await Load(token));
        return await Detail(book.Collections.Find(item => item.Id == id) ?? throw new KeyNotFoundException(), book, token);
    }

    /// <summary>The saved draft as families would see it, in the shape of the public answer (L2-333 criterion 6).</summary>
    internal async Task<byte[]> Preview(Guid id, CancellationToken token)
    {
        var book = Book(await Load(token));
        var item = book.Collections.Find(item => item.Id == id) ?? throw new KeyNotFoundException();
        var others = CollectionEditor.Others(item, book).ToDictionary(other => other.Id, CollectionEditor.Shown);
        return (await pages.Preview(item.Draft, others.GetValueOrDefault, PhotoPath, new(listings, photos, scores, tags), mail.Ready,
            CollectionPages.Generated(book, item.Draft), token)).Bytes;
    }

    private async Task<CollectionDetail> Detail(StoredCollection item, CollectionBook book, CancellationToken token)
    {
        var draft = item.Draft;
        var used = await updates.Used(item.Id, token);
        var emails = draft.Emails.Without(used);
        var others = CollectionEditor.Others(item, book).OrderBy(other => other.Draft.Name, StringComparer.InvariantCultureIgnoreCase).ToArray();
        var open = await Open(token);
        var mine = await open.Of(draft.Events, token);
        var choices = new List<CollectionChoice>();
        foreach (var other in others)
        {
            var shown = (await open.Of(CollectionEditor.Shown(other), token)).Events;
            choices.Add(new(other.Id, other.Draft.Name, shown.Length, [.. shown.Take(MostPreviewed).Select(entry => PhotoPath + entry.Photo.Src)]));
        }
        return new(Row(item, await signups.Count(clock.GetUtcNow(), token), mine.Events.Length), CollectionEditor.Words(draft), Events(mine), draft.Events.Rule, mine.NoPicture, draft.Sections,
            [.. open.Showing(Featured(draft.Sections)).Select(Event)], [.. choices],
            new(emails.On, emails.Every, emails.Headline, emails.Intro), mail.Ready, item.Live != null && !CollectionEditor.Same(item.Live, draft, used), item.Version,
            [.. item.History.AsEnumerable().Reverse()]) { Restaurants = await Restaurants(draft.RestaurantIds, token) };
    }

    private async Task<CollectionRestaurant[]> Restaurants(string[] ids, CancellationToken token)
    {
        if (ids.Length == 0) return [];
        var found = (await db.Restaurants.AsNoTracking().ToListAsync(token)).ToDictionary(x => x.Id.ToString("N"));
        return [.. ids.Select(id => found.TryGetValue(id, out var row)
            ? new CollectionRestaurant(id, row.Slug, row.Name, row.Cuisine, row.Status) : new(id, "", "A restaurant that was removed", "", "removed"))];
    }

    // Every restaurant must exist. One that closed or was removed since stays in the list until the editor removes it.
    private async Task<string[]?> CheckedRestaurants(Guid collection, string[]? typed, CancellationToken token)
    {
        if (typed == null) return null;
        var ids = new List<string>();
        foreach (var text in typed)
        {
            if (!Guid.TryParse(text, out var id)) throw new CollectionFieldException("restaurants", "One of these is not a restaurant.");
            ids.Add(id.ToString("N"));
        }
        var known = (await db.Restaurants.AsNoTracking().Select(x => x.Id).ToListAsync(token)).Select(x => x.ToString("N")).ToHashSet();
        // A restaurant already in the draft may have been removed since. Saving other changes must not fail for it.
        var kept = Book(await Load(token)).Collections.Find(item => item.Id == collection)?.Draft.RestaurantIds ?? [];
        if (ids.Any(id => !known.Contains(id) && !kept.Contains(id))) throw new CollectionFieldException("restaurants", "One of these restaurants no longer exists. Remove it or choose another.");
        return [.. ids];
    }

    /// <summary>The Email updates tab's counts, and what the next email would hold (L2-339 criteria 2 and 5).</summary>
    internal async Task<CollectionEmailSummary> Email(Guid id, CancellationToken token)
    {
        var item = Book(await Load(token)).Collections.Find(item => item.Id == id) ?? throw new KeyNotFoundException();
        var (sent, told) = await updates.Last(id, token);
        CollectionEntry[] shown = [.. (await (await Open(token)).Of(item.Draft.Events, token)).Events.Where(entry => !told.Contains(entry.Id))];
        var now = clock.GetUtcNow();
        var local = TimeZoneInfo.ConvertTime(now, Toronto).Date;
        var monday = local.AddDays(-(((int)local.DayOfWeek + 6) % 7));
        var (all, since) = (await signups.Count(new(monday, Toronto.GetUtcOffset(monday)), token)).GetValueOrDefault(id);
        return new(all, since, sent, CollectionEmails.Next(CollectionEmails.Weekly, now, Toronto),
            CollectionEmails.Next(CollectionEmails.Monthly, now, Toronto), shown.Length, [.. shown.Take(CollectionUpdateEmail.MostEvents).Select(Event)]);
    }

    /// <summary>
    /// The next email as the saved draft has it, for the admin who asked (L2-337 criterion 7). A hero that families can't
    /// see yet has no public address, so it is left out.
    /// </summary>
    /// <exception cref="CannotTestException">There is nothing to send, or no way to send it.</exception>
    internal async Task<Mail> TestEmail(Guid id, CancellationToken token)
    {
        var draft = (Book(await Load(token)).Collections.Find(item => item.Id == id) ?? throw new KeyNotFoundException()).Draft;
        if (!mail.Ready) throw new CannotTestException("Email updates can’t go out yet.");
        var shown = (await (await Open(token)).Of(draft.Events, token)).Events;
        var (_, told) = await updates.Last(id, token);
        CollectionEntry[] news = [.. shown.Where(entry => !told.Contains(entry.Id))];
        if (news.Length == 0) throw new CannotTestException("There is nothing new to send yet.");
        var words = draft.Emails.Without(await updates.Used(id, token));
        var hero = draft.Hero is { } image && await pages.Uses(image.PhotoId, store, token) ? image : null;
        return mail.Test(directory.Me.Email, new(draft.Name, draft.Tagline, draft.Slug, words.Headline, words.Intro,
            draft.Emails.Every, hero == null ? null : CollectionPages.Crop(hero, "email"), hero?.Alt ?? "", shown.Length, news.Length, CollectionMail.Listed(news)));
    }

    private static IEnumerable<string> Featured(IEnumerable<CollectionSection?> sections) =>
        sections.Where(section => section?.Kind == "featured").Select(section => section!.EventId ?? "").Distinct();

    private static CollectionEvent Event(CollectionEntry entry) => new(entry.Id, entry.Item.Title,
        entry.Start.ToString("ddd d MMM", CultureInfo.InvariantCulture), entry.Item.Venue,
        entry.Item.Interests.FirstOrDefault() ?? entry.Item.Category ?? "", PhotoPath + entry.Photo.Src);

    /// <summary>Up to six events that can join the list, by title and soonest first (L2-328 criterion 6).</summary>
    internal async Task<CollectionEvent[]> Search(CollectionEventSearch search, CancellationToken token)
    {
        var words = search.Q?.Trim() ?? "";
        if (words.Length is 0 or > LongestSearch) return [];
        return [.. (await Open(token)).Search(words, [.. search.Except ?? []], MostOffered).Select(Event)];
    }

    /// <summary>What a rule would choose, before it is saved.</summary>
    internal async Task<CollectionRuleMatch> Match(string? typed, CancellationToken token)
    {
        var match = await (await Open(token)).Of(CollectionEditor.Rule("rule", typed), token);
        return new(match.Events.Length, Events(match), match.NoPicture);
    }

    private static CollectionEvent[] Events(CollectionMatch match) => [.. match.Events.Take(CollectionEvents.MostPicked).Select(Event)];

    /// <summary>
    /// Saves the details to the draft. Families see them after the next publish. A <see cref="PublishRequest"/> makes that
    /// part of the same write, or sets when it happens (L2-330 criteria 2, 5 and 6).
    /// </summary>
    internal async Task<CollectionDetail> Save(Guid id, CollectionDetails typed, CancellationToken token)
    {
        var edit = new CollectionEdit(typed.Name, typed.Tagline, typed.Intro, typed.Slug, typed.Hero, typed.Mode, typed.Rule,
            typed.EventIds, typed.Sections, await CheckedRestaurants(id, typed.RestaurantIds, token));
        var next = CollectionEditor.Checked(edit);
        var rule = CollectionEditor.Rule(typed.Mode, typed.Rule);
        var publish = typed as PublishRequest;
        var time = publish?.GoesLiveAt is { } local ? CollectionEditor.Time(local, clock.GetUtcNow()) : (DateTimeOffset?)null;
        for (var attempt = 0; ; attempt++)
        {
            var (row, book, index) = await Opened(id, typed.Version, token);
            var item = book.Collections[index];
            var open = await Open(token);
            var used = await updates.Used(id, token);
            var saved = await CollectionEditor.Apply(item, book, edit, next, rule, publish != null, time, open, used,
                sending => Emails(typed.Emails, sending), photo => CanUse(photo, book, token), directory.Me.Name, clock.GetUtcNow(), token);
            if (saved == null) return await Detail(item, book, token);
            book.Collections[index] = saved;
            // Another collection may have been saved first. The version says whether it was this one.
            if (await Store(row, book, attempt, token)) return await Detail(saved, book, token);
        }
    }

    /// <summary>Returns a scheduled collection to a draft, or its changes to waiting (L2-330 criterion 7).</summary>
    internal Task<CollectionDetail> Unschedule(Guid id, int version, CancellationToken token) =>
        Change(id, version, "cancelled the schedule", item => item.GoesLiveAt == null ? null : item with { GoesLiveAt = null }, token);

    /// <summary>Takes a page down. It stays a draft at the same address, with anything that waited (L2-330 criterion 9).</summary>
    internal Task<CollectionDetail> Unpublish(Guid id, int version, CancellationToken token) =>
        Change(id, version, "unpublished it", item => item.Live == null ? null : item with { Live = null, PublishedAt = null, GoesLiveAt = null }, token);

    // A change to one collection besides its draft. None when there is nothing left to do.
    private async Task<CollectionDetail> Change(Guid id, int version, string summary, Func<StoredCollection, StoredCollection?> change,
        CancellationToken token)
    {
        for (var attempt = 0; ; attempt++)
        {
            var (row, book, index) = await Opened(id, version, token);
            var item = book.Collections[index];
            if (change(item) is not { } next) return await Detail(item, book, token);
            book.Collections[index] = item = next with
            {
                Version = item.Version + 1,
                History = [.. item.History, new(summary, directory.Me.Name, clock.GetUtcNow())]
            };
            if (await Store(row, book, attempt, token)) return await Detail(item, book, token);
        }
    }

    /// <summary>
    /// Removes a collection and the pictures uploaded for it. An address families may have is never used again, and one
    /// that was never published is let go (L2-330 criterion 10).
    /// </summary>
    internal async Task Delete(Guid id, int version, CancellationToken token)
    {
        for (var attempt = 0; ; attempt++)
        {
            var (row, book, index) = await Opened(id, version, token);
            var item = book.Collections[index];
            book.Collections.RemoveAt(index);
            foreach (var slug in book.Slugs.Where(known => known.Value == id).Select(known => known.Key).ToArray())
                if (slug == item.UnpublishedSlug) book.Slugs.Remove(slug);
                else book.Slugs[slug] = null;
            // Any other hero is the cover of an event.
            string[] gone = [.. new[] { item.Draft.Hero?.PhotoId, item.Live?.Hero?.PhotoId }.OfType<string>().Distinct()
                .Where(photo => !book.Uses(photo) && book.Uploads.Remove(photo))];
            foreach (var photo in gone) book.Generated.Remove(photo);
            var photos = gone.Select(photo => new AdminPhoto { Id = Guid.Parse(photo), Bytes = [], ContentType = "" }).ToArray();
            db.AdminPhotos.RemoveRange(photos);
            if (await Store(row, book, attempt, token))
            {
                await signups.DeleteList(id, token);
                return;
            }
            foreach (var photo in photos) db.Entry(photo).State = EntityState.Detached;
        }
    }

    private async Task<(AdminDocument Row, CollectionBook Book, int Index)> Opened(Guid id, int version, CancellationToken token)
    {
        var row = await Load(token) ?? throw new KeyNotFoundException();
        var book = Book(row);
        var index = book.Collections.FindIndex(item => item.Id == id);
        if (index < 0) throw new KeyNotFoundException();
        if (book.Collections[index].Version != version) throw new StaleCollectionException(book.Collections[index].History[^1]);
        return (row, book, index);
    }

    /// <summary>Publishes every collection whose time has come, and says how many (L2-330 criterion 7).</summary>
    internal async Task<int> PublishDue(CancellationToken token)
    {
        for (var attempt = 0; ; attempt++)
        {
            var row = await Load(token);
            var book = Book(row);
            var now = clock.GetUtcNow();
            var due = 0;
            for (var index = 0; index < book.Collections.Count; index++)
            {
                var item = book.Collections[index];
                if (item.GoesLiveAt is not { } time || time > now) continue;
                book.Collections[index] = CollectionEditor.GoLive(item with { Version = item.Version + 1 }, "Schedule", now);
                due++;
            }
            if (due == 0 || await Store(row!, book, attempt, token)) return due;
        }
    }

    // False when someone else saved the document first. The caller reads theirs and tries again.
    private async Task<bool> Store(AdminDocument row, CollectionBook book, int attempt, CancellationToken token)
    {
        row.Data = JsonSerializer.Serialize(book);
        row.Version = Guid.NewGuid();
        try
        {
            await db.SaveChangesAsync(token);
            return true;
        }
        catch (DbUpdateException) when (attempt < 2)
        {
            db.Entry(row).State = EntityState.Detached;
            return false;
        }
    }

    private CollectionEmails Emails(EmailChoices? typed, CollectionEmails before)
    {
        if (typed == null) return before;
        var headline = typed.Headline?.Trim() ?? "";
        var intro = (typed.Intro ?? "").ReplaceLineEndings("\n").Trim();
        if (!CollectionEmails.Choices.Contains(typed.Every)) throw new CollectionFieldException("every", "Choose how often updates go.");
        if (headline.Length > CollectionEmails.LongestHeadline)
            throw new CollectionFieldException("headline", $"Use up to {CollectionEmails.LongestHeadline} characters.");
        if (intro.Length > CollectionEmails.LongestIntro)
            throw new CollectionFieldException("mailIntro", $"Use up to {CollectionEmails.LongestIntro} characters.");
        var written = headline != before.Headline || intro != before.Intro;
        return new(typed.On, typed.Every!) { Headline = headline, Intro = intro, SetAt = written ? clock.GetUtcNow() : before.SetAt };
    }

    /// <summary>Every collection's hero, the latest edit first, then the newest described covers of events (L2-327 criterion 2).</summary>
    internal async Task<HeroChoice[]> Heroes(CancellationToken token)
    {
        var book = Book(await Load(token));
        var heroes = book.Collections.OrderByDescending(item => item.History[^1].At)
            .Select(item => item.Draft.Hero).OfType<HeroImage>()
            .Select(hero => new HeroChoice(hero.PhotoId, hero.Alt) { Generated = book.Generated.ContainsKey(hero.PhotoId) }).ToArray();
        await catalogue.Load(token);
        var covers = catalogue.Covers().Take(MostCovers)
            .Select(image => new HeroChoice(image.Id, image.Alt) { Generated = image.Origin == "generated" });
        return [.. heroes.Concat(covers).DistinctBy(choice => choice.PhotoId)];
    }

    /// <summary>Keeps an uploaded hero, and removes those uploaded over a day ago that nothing uses.</summary>
    internal Task<HeroChoice> Upload(EncodedPhoto image, CancellationToken token) => Keep(Guid.NewGuid(), image, null, token);

    /// <summary>Keeps a generated draft as an upload. Its photo is already stored, and the book records how it was made.</summary>
    internal Task<HeroChoice> Keep(GeneratedImages generated, string? imageId, CancellationToken token) =>
        Keep(default, null, async () =>
        {
            var draft = await generated.Take(imageId, "hero", token);
            return (Guid.Parse(draft.Id), draft.Alt, generated.Hero(draft));
        }, token);

    private async Task<HeroChoice> Keep(Guid id, EncodedPhoto? image, Func<Task<(Guid Id, string Alt, GeneratedHero Made)>>? draft,
        CancellationToken token)
    {
        for (var attempt = 0; ; attempt++)
        {
            var alt = "";
            GeneratedHero? made = null;
            // Taken again on each attempt: a failed save forgets what was staged.
            if (draft != null) (id, alt, made) = await draft();
            var row = await Load(token);
            var book = Book(row);
            var now = clock.GetUtcNow();
            foreach (var old in book.Uploads.Where(x => now - x.Value > UnusedFor && !book.Uses(x.Key)).Select(x => x.Key).ToArray())
            {
                book.Uploads.Remove(old);
                book.Generated.Remove(old);
                db.AdminPhotos.Remove(new() { Id = Guid.Parse(old), Bytes = [], ContentType = "" });
            }
            book.Uploads[id.ToString("N")] = now;
            if (made != null) book.Generated[id.ToString("N")] = made;
            if (image != null) db.AdminPhotos.Add(new() { Id = id, Bytes = image.Bytes, ContentType = image.ContentType });
            if (row == null) db.AdminDocuments.Add(row = new() { Id = CollectionStore.Id, Data = "" });
            row.Data = JsonSerializer.Serialize(book);
            row.Version = Guid.NewGuid();
            try
            {
                await db.SaveChangesAsync(token);
                return new(id.ToString("N"), alt) { Generated = made != null };
            }
            catch (DbUpdateException) when (attempt < 2) { db.ChangeTracker.Clear(); }
        }
    }

    /// <summary>A hero, or an upload that may become one. Any other photo belongs to its event.</summary>
    internal async Task<AdminPhoto?> Photo(Guid id, CancellationToken token)
    {
        var key = id.ToString("N");
        var book = Book(await Load(token));
        return book.Uploads.ContainsKey(key) || book.Uses(key)
            ? await db.AdminPhotos.AsNoTracking().SingleOrDefaultAsync(photo => photo.Id == id, token) : null;
    }

    // Once published a hero is public, so only a described cover or a photo meant for it can be one.
    private async Task<bool> CanUse(string photoId, CollectionBook book, CancellationToken token)
    {
        if (!Guid.TryParseExact(photoId, "N", out var id)) return false;
        if (!book.Uploads.ContainsKey(photoId) && !book.Uses(photoId))
        {
            await catalogue.Load(token);
            if (catalogue.Covers().FirstOrDefault(image => image.Id == photoId) is not { } cover) return false;
            // A generated cover stays an illustration as a hero (L2-367).
            if (cover.Origin == "generated") book.Generated[photoId] = new(cover.Model ?? "", cover.Prompt ?? "", clock.GetUtcNow());
        }
        return await db.AdminPhotos.AnyAsync(photo => photo.Id == id, token);
    }

    internal async Task<CollectionRow> Create(string? typed, CancellationToken token)
    {
        var name = typed?.Trim() ?? "";
        if (name.Length == 0) throw new ArgumentException("Enter a name.");
        if (name.Length > CollectionEditor.LongestName) throw new ArgumentException($"Use up to {CollectionEditor.LongestName} characters.");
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
                return Row(item, [], 0);
            }
            // Someone else saved first, or made the document first. Their change is read and kept.
            catch (DbUpdateException) when (attempt < 2) { db.Entry(row).State = EntityState.Detached; }
        }
    }

    private CollectionRow Row(StoredCollection item, Dictionary<Guid, (int All, int Since)> lists, int events)
    {
        var draft = item.Draft;
        var last = item.History[^1];
        return new(item.Id, item.Live?.Slug ?? draft.Slug, draft.Name, draft.Tagline,
            item.Live != null ? "published" : item.GoesLiveAt != null ? "scheduled" : "draft", item.GoesLiveAt,
            draft.Hero is { } hero ? new(PhotoPath + hero.PhotoId, hero.Focus) : null,
            events, draft.Events.Mode, mail.Ready && draft.Emails.On ? lists.GetValueOrDefault(item.Id).All : null, last.At, last.Actor);
    }
}
