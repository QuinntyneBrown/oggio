using System.Collections.Concurrent;
using System.Globalization;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using Oggio.Application.Events;
using Oggio.Domain;

namespace Oggio.Application.Collections;

public sealed record CollectionPhoto(string Src, string Alt);
public sealed record CollectionAges(int Min, int Max);
public sealed record CollectionCard(string Id, string Slug, string Title, DateTimeOffset Start, string Venue, decimal? Price,
    CollectionAges? Ages, CollectionPhoto Photo, string? Url);
public sealed record CollectionPicture(string Src, int Width);
public sealed record CollectionHero(CollectionPicture[] Images, string Alt, string Focus)
{
    /// <summary>True for a hero made with Nano Banana, which the page labels "Illustration" (L2-367). Absent otherwise.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public bool? Illustration { get; init; }
}
public sealed record CollectionShare(string Photo);
public sealed record CollectionBlock(string Kind)
{
    public string? Title { get; init; }
    public CollectionCard[]? Events { get; init; }
    public string? Heading { get; init; }
    public string[]? Paragraphs { get; init; }
    public CollectionCard? Event { get; init; }
    public string? Why { get; init; }
    /// <summary>The words of a signup, and how often its emails go.</summary>
    public string? Text { get; init; }
    public string? Every { get; init; }
}

/// <summary>
/// Everything the collection page draws. Public event facts only, the same for everyone (L2-332). Only the preview of a
/// draft can lack its hero.
/// </summary>
public sealed record CollectionView(string Slug, string Name, string Tagline, string[] Intro, int Count, string UpdatedOn,
    CollectionHero? Hero, CollectionShare? Share, CollectionBlock[] Sections);

/// <summary>One published collection as the Collections page lists it (L2-384). Public facts only.</summary>
public sealed record CollectionTile(string Slug, string Name, string Tagline, CollectionHero Hero, int Events, string[] RestaurantIds, string UpdatedOn);

/// <summary>A published collection's name and the events it shows, in order.</summary>
public sealed record CollectionLineup(string Name, string[] EventIds, string Slug);

/// <summary>
/// A published collection as its emails need it. <c>TakesSignups</c> says that its updates are on and its page has a
/// signup section.
/// </summary>
public sealed record LiveCollection(Guid Id, string Name, string Tagline, string Slug, CollectionEmails Emails, HeroImage Hero, bool TakesSignups)
{
    public string Every => Emails.Every;

    /// <summary>The restaurants of the published page, in the team's order (L2-383).</summary>
    public string[] RestaurantIds { get; init; } = [];
}

/// <summary>A published collection with its events in order, and when they were read.</summary>
public sealed record CollectionContents(LiveCollection Page, CollectionEntry[] Events, DateTimeOffset ReadAt);

/// <summary>One collection's public answer, ready to send.</summary>
public sealed record CollectionFile(CollectionView View, byte[] Bytes, string Tag);

/// <summary>What an address leads to: a page, the address it moved to, or nothing.</summary>
public sealed record CollectionAnswer(CollectionFile? File, string? MovedTo)
{
    public static readonly CollectionAnswer None = new(null, null);
}

/// <summary>The scoped services one answer is built from.</summary>
public sealed record CollectionSources(ICollectionStore Store, EventSources Events, ICollectionMail Mail);

/// <summary>Whether a collection's emails can go out. Until then no page offers them (L2-339 criterion 7).</summary>
public interface ICollectionMail
{
    bool Ready { get; }
}

/// <summary>For a host that sends no email.</summary>
public sealed class NoCollectionMail : ICollectionMail
{
    public bool Ready => false;
}

/// <summary>
/// Published collections for anyone (L2-332, L2-333, L2-342), built from the live version and never the draft. Each
/// request asks the store for one revision, so a publish shows at once. A built page is reused for a minute. Do not
/// retain the scoped services.
/// </summary>
public sealed partial class CollectionPages(CollectionEvents events, TimeProvider clock)
{
    public static readonly TimeSpan AnswerFor = TimeSpan.FromSeconds(60);
    /// <summary>The widths the hero is served at.</summary>
    public static readonly int[] Widths = [640, 1280, 2400];
    private static readonly TimeZoneInfo Toronto = TimeZoneInfo.FindSystemTimeZoneById("America/Toronto");
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    [GeneratedRegex(@"\A[a-z0-9-]{1,60}\z")]
    private static partial Regex Address();

    private sealed record Saved(Guid Revision, CollectionBook Book)
    {
        public ConcurrentDictionary<Guid, (CollectionFile File, DateTimeOffset BuiltAt)> Files { get; } = new();
        public ConcurrentDictionary<(Guid, bool), CollectionContents> Lists { get; } = new();
    }
    private volatile Saved? saved;

    public static string Crop(HeroImage hero, string size) => $"/images/collections/{hero.PhotoId}/{hero.Focus}/{size}.jpg";

    /// <summary>Where anyone can get the picture of an event.</summary>
    public static string Picture(CollectionEntry entry) => $"/api/events/{EventAddress.Short(entry.Id)}/photos/{entry.Photo.Src}";

    public async Task<CollectionAnswer> Find(string slug, CollectionSources sources, CancellationToken token)
    {
        if (!Address().IsMatch(slug) || await Read(sources.Store, token) is not { } now) return CollectionAnswer.None;
        if (now.Book.Slugs.GetValueOrDefault(slug) is not { } id || Live(now.Book, id) is not { } found) return CollectionAnswer.None;
        // A redirect from an address nobody has published would be remembered, and loop once it is published.
        if (found.Live!.Slug != slug) return slug == found.UnpublishedSlug ? CollectionAnswer.None : new(null, found.Live.Slug);
        if (now.Files.TryGetValue(id, out var ready) && clock.GetUtcNow() - ready.BuiltAt < AnswerFor) return new(ready.File, null);
        var file = await Draw(found.Live, found.PublishedAt!.Value, other => Live(now.Book, other)?.Live!.Events, Public,
            await events.Read(sources.Events, token), sources.Mail.Ready, Generated(now.Book, found.Live), token);
        now.Files[id] = (file, clock.GetUtcNow());
        return new(file, null);
    }

    /// <summary>
    /// Every published collection for the Collections page (L2-384), the one published most recently first. A draft, a
    /// scheduled or an unpublished collection is never read into the answer.
    /// </summary>
    public async Task<CollectionTile[]> Listing(CollectionSources sources, CancellationToken token)
    {
        if (await Read(sources.Store, token) is not { } now) return [];
        var shown = now.Book.Collections.Where(Shows).OrderByDescending(item => item.PublishedAt).ThenBy(item => item.Live!.Slug, StringComparer.Ordinal).ToArray();
        if (shown.Length == 0) return [];
        var open = await events.Read(sources.Events, token);
        var tiles = new List<CollectionTile>();
        foreach (var item in shown)
        {
            var page = item.Live!;
            var hero = page.Hero!;
            tiles.Add(new(page.Slug, page.Name, page.Tagline,
                new(Public.Hero(hero), hero.Alt, hero.Focus) { Illustration = Generated(now.Book, page) ? true : null },
                (await open.Of(page.Events, token)).Events.Length, page.RestaurantIds,
                TimeZoneInfo.ConvertTime(item.PublishedAt!.Value, Toronto).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)));
        }
        return [.. tiles];
    }

    /// <summary>The published collection that an address it has, or had, leads to.</summary>
    public async Task<LiveCollection?> Live(string slug, ICollectionStore store, CancellationToken token) =>
        Address().IsMatch(slug) && await Read(store, token) is { } now && now.Book.Slugs.GetValueOrDefault(slug) is { } id &&
        Live(now.Book, id) is { } found && slug != found.UnpublishedSlug ? Mailed(found) : null;

    public async Task<LiveCollection?> Live(Guid id, ICollectionStore store, CancellationToken token) =>
        await Read(store, token) is { } now && Live(now.Book, id) is { } found ? Mailed(found) : null;

    /// <summary>Every published collection.</summary>
    public async Task<LiveCollection[]> Live(ICollectionStore store, CancellationToken token) =>
        await Read(store, token) is { } now ? [.. now.Book.Collections.Where(Shows).Select(Mailed)] : [];

    private static LiveCollection Mailed(StoredCollection item) => new(item.Id, item.Live!.Name, item.Live.Tagline, item.Live.Slug, item.Live.Emails, item.Live.Hero!,
        item.Live.Emails.On && item.Live.Sections.Any(section => section.Kind == "signup")) { RestaurantIds = item.Live.RestaurantIds };

    /// <summary>
    /// The events of those of these collections that are published, for a carousel on Today (L2-331). They keep the order
    /// asked for, and like a page they are reused for a minute.
    /// </summary>
    public async Task<CollectionLineup[]> Events(IEnumerable<Guid> ids, CollectionSources sources, CancellationToken token, bool unlimited = false) =>
        [.. (await Contents(ids, sources.Store, sources.Events, clock.GetUtcNow() - AnswerFor, token, unlimited))
            .Select(found => new CollectionLineup(found.Page.Name, [.. found.Events.Select(entry => entry.Id)], found.Page.Slug))];

    /// <summary>Those of these collections that are published, with events read after a time.</summary>
    public async Task<CollectionContents[]> Contents(IEnumerable<Guid> ids, ICollectionStore store, EventSources sources, DateTimeOffset after,
        CancellationToken token, bool unlimited = false)
    {
        if (await Read(store, token) is not { } now) return [];
        CollectionEvents.Open? open = null;
        var at = clock.GetUtcNow();
        var lists = new List<CollectionContents>();
        foreach (var id in ids)
        {
            if (Live(now.Book, id) is not { } found) continue;
            if (!now.Lists.TryGetValue((id, unlimited), out var ready) || ready.ReadAt <= after)
            {
                open ??= await events.Read(sources, token);
                now.Lists[(id, unlimited)] = ready = new(Mailed(found), (await open.Of(found.Live!.Events, token, unlimited)).Events, at);
            }
            lists.Add(ready);
        }
        return [.. lists];
    }

    /// <summary>
    /// A draft as families would see it if it were published now (L2-333 criterion 6). <paramref name="photos"/> is where
    /// its pictures are, <paramref name="other"/> gives the events of another collection that a carousel
    /// shows, and <paramref name="mail"/> says whether emails can go out.
    /// </summary>
    public async Task<CollectionFile> Preview(CollectionDraft draft, Func<Guid, EventChoice?> other, string photos, EventSources sources, bool mail,
        bool illustration, CancellationToken token) =>
        await Draw(draft, clock.GetUtcNow(), other, new(hero => [new(photos + hero.PhotoId, Widths[^1])], _ => null, entry => photos + entry.Photo.Src),
            await events.Read(sources, token), mail, illustration, token);

    /// <summary>Every published collection's address and its last publish, for the sitemap (L2-334).</summary>
    public async Task<(string Slug, DateTimeOffset PublishedAt)[]> Published(ICollectionStore store, CancellationToken token)
    {
        try
        {
            return await Read(store, token) is not { } now ? []
                : [.. now.Book.Collections.Where(Shows).Select(item => (item.Live!.Slug, item.PublishedAt!.Value))];
        }
        // The events of the sitemap do not depend on this.
        catch (Exception) when (!token.IsCancellationRequested) { return []; }
    }

    /// <summary>Whether a photo is the hero of a published collection. No other photo is public here.</summary>
    public async Task<bool> Uses(string photoId, ICollectionStore store, CancellationToken token) =>
        await Read(store, token) is { } now && now.Book.Collections.Any(item => Shows(item) && item.Live!.Hero!.PhotoId == photoId);

    /// <summary>Whether a page's hero was made with Nano Banana (L2-367).</summary>
    public static bool Generated(CollectionBook book, CollectionDraft page) => page.Hero is { } hero && book.Generated.ContainsKey(hero.PhotoId);

    private static bool Shows(StoredCollection item) => item is { Live.Hero: not null, PublishedAt: not null };
    private static StoredCollection? Live(CollectionBook book, Guid id) => book.Collections.FirstOrDefault(item => item.Id == id && Shows(item));

    private async Task<Saved?> Read(ICollectionStore store, CancellationToken token)
    {
        var before = saved;
        try
        {
            if (await store.Revision(token) is not { } revision) return saved = null;
            return before?.Revision == revision ? before : saved = new(revision, await store.Read(token));
        }
        // A database failure leaves the last collections in use. The next request tries again.
        catch (Exception) when (before != null && !token.IsCancellationRequested) { return before; }
    }

    /// <summary>Where a page's pictures are. The admin host serves no public ones.</summary>
    private sealed record Pictures(Func<HeroImage, CollectionPicture[]> Hero, Func<HeroImage, CollectionShare?> Share, Func<CollectionEntry, string> Event);

    private static readonly Pictures Public = new(
        hero => [.. Widths.Select(width => new CollectionPicture(Crop(hero, width.ToString(CultureInfo.InvariantCulture)), width))],
        hero => new(Crop(hero, "og")),
        // A card is drawn small, so it gets a copy of that size (L2-342 criterion 4).
        entry => Picture(entry) + "?w=640");

    private static async Task<CollectionFile> Draw(CollectionDraft page, DateTimeOffset updated, Func<Guid, EventChoice?> other, Pictures pictures,
        CollectionEvents.Open open, bool mail, bool illustration, CancellationToken token)
    {
        var self = (await open.Of(page.Events, token)).Events;
        // Keyed by the source and the query, so that one chosen twice is worked out once.
        var rows = new Dictionary<(string, string), CollectionEntry[]> { [("self", "")] = self };
        foreach (var section in page.Sections.Where(s => s.Kind == "carousel" && !rows.ContainsKey((s.Source, s.Query))))
            rows[(section.Source, section.Query)] = section.Source == "query" ? (await open.Of(section.Query, token)).Events
                : Guid.TryParse(section.Source, out var id) && other(id) is { } choice ? (await open.Of(choice, token)).Events : [];

        CollectionBlock? Block(CollectionSection section)
        {
            switch (section.Kind)
            {
                case "text":
                    return Paragraphs(section.Text) is { Length: > 0 } text ? new("text") { Heading = section.Heading, Paragraphs = text } : null;
                case "featured":
                    return open.Showing([section.EventId]) is [var chosen] ? new("featured") { Event = Card(chosen, pictures), Why = section.Why } : null;
                case "carousel":
                    return rows[(section.Source, section.Query)] is { Length: > 0 } row
                        ? new("carousel") { Title = section.Title, Events = [.. row.Take(section.Limit).Select(entry => Card(entry, pictures))] } : null;
                case "signup":
                    return mail && page.Emails.On ? new("signup") { Heading = section.Heading, Text = section.Text, Every = page.Emails.Every } : null;
                default:
                    return null;
            }
        }

        var view = new CollectionView(page.Slug, page.Name, page.Tagline, Paragraphs(page.Intro), self.Length,
            TimeZoneInfo.ConvertTime(updated, Toronto).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
            page.Hero is { } hero ? new(pictures.Hero(hero), hero.Alt, hero.Focus) { Illustration = illustration ? true : null } : null, page.Hero is { } shared ? pictures.Share(shared) : null,
            [.. page.Sections.Select(Block).OfType<CollectionBlock>()]);
        var bytes = JsonSerializer.SerializeToUtf8Bytes(view, Json);
        return new(view, bytes, Convert.ToHexString(SHA256.HashData(bytes))[..32]);
    }

    private static CollectionCard Card(CollectionEntry entry, Pictures pictures)
    {
        var (id, item, start, photo) = entry;
        return new(EventAddress.Short(id), EventAddress.Slug(item.Title, item.Venue, id), item.Title, start, item.Venue, item.Price,
            item.MinAge > 0 || item.MaxAge < 99 ? new(item.MinAge, item.MaxAge) : null,
            new(pictures.Event(entry), photo.Alt), EventPages.Link(item.Url));
    }

    // A blank line starts a paragraph (L2-326).
    private static string[] Paragraphs(string text) =>
        text.ReplaceLineEndings("\n").Split("\n\n", StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
}
