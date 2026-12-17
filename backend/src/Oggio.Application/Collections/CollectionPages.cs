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
public sealed record CollectionHero(CollectionPicture[] Images, string Alt, string Focus);
public sealed record CollectionShare(string Photo);
public sealed record CollectionBlock(string Kind)
{
    public string? Title { get; init; }
    public CollectionCard[]? Events { get; init; }
    public string? Heading { get; init; }
    public string[]? Paragraphs { get; init; }
    public CollectionCard? Event { get; init; }
    public string? Why { get; init; }
}

/// <summary>Everything the collection page draws. Public event facts only, the same for everyone (L2-332).</summary>
public sealed record CollectionView(string Slug, string Name, string Tagline, string[] Intro, int Count, string UpdatedOn,
    CollectionHero Hero, CollectionShare Share, CollectionBlock[] Sections);

/// <summary>One collection's public answer, ready to send.</summary>
public sealed record CollectionFile(CollectionView View, byte[] Bytes, string Tag);

/// <summary>What an address leads to: a page, the address it moved to, or nothing.</summary>
public sealed record CollectionAnswer(CollectionFile? File, string? MovedTo)
{
    public static readonly CollectionAnswer None = new(null, null);
}

/// <summary>The scoped services one answer is built from.</summary>
public sealed record CollectionSources(ICollectionStore Store, IListings Listings, IEventPhotos Photos);

/// <summary>
/// Published collections for anyone (L2-332, L2-333, L2-342), built from the live version and never the draft. Each
/// request asks the store for one revision, so a publish shows at once. A built page is reused for a minute. Do not
/// retain the scoped services.
/// </summary>
public sealed partial class CollectionPages(EventPages events, TimeProvider clock)
{
    public static readonly TimeSpan AnswerFor = TimeSpan.FromSeconds(60);
    public const int MostPicked = 100;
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
    }
    private volatile Saved? saved;

    public static string Crop(HeroImage hero, string size) => $"/images/collections/{hero.PhotoId}/{hero.Focus}/{size}.jpg";

    public async Task<CollectionAnswer> Find(string slug, CollectionSources sources, CancellationToken token)
    {
        if (!Address().IsMatch(slug) || await Read(sources.Store, token) is not { } now) return CollectionAnswer.None;
        if (now.Book.Slugs.GetValueOrDefault(slug) is not { } id || Live(now.Book, id) is not { } found) return CollectionAnswer.None;
        // A redirect from an address nobody has published would be remembered, and loop once it is published.
        if (found.Live!.Slug != slug) return slug == found.UnpublishedSlug ? CollectionAnswer.None : new(null, found.Live.Slug);
        if (now.Files.TryGetValue(id, out var ready) && clock.GetUtcNow() - ready.BuiltAt < AnswerFor) return new(ready.File, null);
        var file = await Build(found, now.Book, sources, token);
        now.Files[id] = (file, clock.GetUtcNow());
        return new(file, null);
    }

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

    private async Task<CollectionFile> Build(StoredCollection item, CollectionBook book, CollectionSources sources, CancellationToken token)
    {
        var live = item.Live!;
        var wanted = live.Sections.Where(s => s.Kind == "featured").Select(s => s.EventId).ToHashSet();
        var others = live.Sections.Where(s => s.Kind == "carousel" && s.Source != "self")
            .Select(s => Guid.TryParse(s.Source, out var id) ? Live(book, id) : null).OfType<StoredCollection>().DistinctBy(x => x.Id).ToArray();
        foreach (var id in others.Append(item).SelectMany(x => Picked(x.Live!))) wanted.Add(id);

        var cards = (await Showing(wanted, sources.Listings, sources.Photos, token))
            .ToDictionary(x => x.Key, x => Card(x.Key, x.Value.Item, x.Value.Photo));

        CollectionCard[] Events(CollectionDraft from) => [.. Picked(from).Select(id => cards.GetValueOrDefault(id)).OfType<CollectionCard>()];
        CollectionBlock? Block(CollectionSection section)
        {
            switch (section.Kind)
            {
                case "text":
                    return Paragraphs(section.Text) is { Length: > 0 } text ? new("text") { Heading = section.Heading, Paragraphs = text } : null;
                case "featured":
                    return cards.TryGetValue(section.EventId, out var card) ? new("featured") { Event = card, Why = section.Why } : null;
                case "carousel":
                    var from = section.Source == "self" ? live : others.FirstOrDefault(x => x.Id.ToString() == section.Source)?.Live;
                    return from != null && Events(from) is { Length: > 0 } row ? new("carousel") { Title = section.Title, Events = [.. row.Take(section.Limit)] } : null;
                // A signup waits for email updates (L2-335).
                default:
                    return null;
            }
        }

        var hero = live.Hero!;
        var view = new CollectionView(live.Slug, live.Name, live.Tagline, Paragraphs(live.Intro), Events(live).Length,
            TimeZoneInfo.ConvertTime(item.PublishedAt!.Value, Toronto).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
            new([.. Widths.Select(width => new CollectionPicture(Crop(hero, width.ToString(CultureInfo.InvariantCulture)), width))], hero.Alt, hero.Focus),
            new(Crop(hero, "og")), [.. live.Sections.Select(Block).OfType<CollectionBlock>()]);
        var bytes = JsonSerializer.SerializeToUtf8Bytes(view, Json);
        return new(view, bytes, Convert.ToHexString(SHA256.HashData(bytes))[..32]);
    }

    /// <summary>The events of these a collection can show: published, not ended, with a described picture (L2-328).</summary>
    public async Task<Dictionary<string, (Listing Item, EventPhoto Photo)>> Showing(HashSet<string> wanted, IListings listings, IEventPhotos photos,
        CancellationToken token)
    {
        if (wanted.Count == 0) return [];
        var open = (await Open(listings, token)).Where(x => wanted.Contains(x.Id)).ToArray();
        return await Described(open, photos, token);
    }

    /// <summary>The first events whose title holds these words, whatever their case and accents, that a collection can show (L2-328).</summary>
    public async Task<(string Id, Listing Item, EventPhoto Photo)[]> Search(string words, HashSet<string> except, int most,
        IListings listings, IEventPhotos photos, CancellationToken token)
    {
        var open = (await Open(listings, token)).Where(x => !except.Contains(x.Id) && Plain.IndexOf(x.Item.Title, words,
            CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace) >= 0).ToArray();
        return [.. (await Described(open, photos, token)).Select(x => (x.Key, x.Value.Item, x.Value.Photo))
            .OrderBy(x => x.Item.Start).ThenBy(x => x.Key, StringComparer.Ordinal).Take(most)];
    }
    private static readonly CompareInfo Plain = CultureInfo.InvariantCulture.CompareInfo;

    private async Task<IEnumerable<(string Id, Listing Item)>> Open(IListings listings, CancellationToken token)
    {
        var now = clock.GetUtcNow();
        return (await events.Stored(listings, token)).Select(known => known.Item)
            .Where(x => x.End > now && x.VerifiedAt != null && x.StartConflict == null).Select(x => (Verification.EventId(x), x));
    }

    private static async Task<Dictionary<string, (Listing Item, EventPhoto Photo)>> Described((string Id, Listing Item)[] open,
        IEventPhotos photos, CancellationToken token)
    {
        var described = await photos.For([.. open.Select(x => x.Id)], token);
        var found = new Dictionary<string, (Listing, EventPhoto)>();
        foreach (var (id, item) in open)
            if (described.TryGetValue(id, out var own) && own.Length > 0) found[id] = (item, own[0]);
        return found;
    }

    private CollectionCard Card(string id, Listing item, EventPhoto photo) => new(EventAddress.Short(id),
        EventAddress.Slug(item.Title, item.Venue, id), item.Title, TimeZoneInfo.ConvertTime(item.Start, events.Near(item).Zone), item.Venue, item.Price,
        item.MinAge > 0 || item.MaxAge < 99 ? new(item.MinAge, item.MaxAge) : null,
        new($"/api/events/{EventAddress.Short(id)}/photos/{photo.Src}", photo.Alt), EventPages.Link(item.Url));

    private static IEnumerable<string> Picked(CollectionDraft draft) =>
        draft.Events.Mode == "picked" ? draft.Events.EventIds.Distinct().Take(MostPicked) : [];

    // A blank line starts a paragraph (L2-326).
    private static string[] Paragraphs(string text) =>
        text.ReplaceLineEndings("\n").Split("\n\n", StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
}
