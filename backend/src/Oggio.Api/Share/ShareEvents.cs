using System.Globalization;
using System.Text.RegularExpressions;
using Oggio.Application;
using Oggio.Application.Outings;
using Oggio.Domain;
using Oggio.Infrastructure.Discovery;

namespace Oggio.Api.Share;

/// <summary>An event as a share describes it. Every word comes from Oggio's own record (L2-289 criterion 9).</summary>
public sealed record SharedEvent(string Kind, string Id, string Title, string When, string Where, string FactLabel, string Fact,
    string? Image, string? Link);

/// <summary>What was found, or the sentence that says why there is nothing to share.</summary>
public sealed record SharedEventResult(SharedEvent? Event, string? Problem);

/// <summary>Every upcoming event by its ID. It is built once for each change to the stored listings.</summary>
public sealed class ShareEventIndex
{
    private sealed record Built(KnownEvent[] From, Dictionary<string, (string Id, KnownEvent Event)> Events);
    private readonly Lock gate = new();
    private volatile Built? built;

    public (string Id, KnownEvent Event)? Find(KnownEvent[] events, string id)
    {
        var current = built;
        if (!ReferenceEquals(current?.From, events))
            lock (gate)
                if (!ReferenceEquals((current = built)?.From, events))
                {
                    var found = new Dictionary<string, (string, KnownEvent)>(events.Length);
                    foreach (var item in events)
                        if (Verification.EventId(item.Item) is var full) found.TryAdd(full[..Verification.ShortId], (full, item));
                    built = current = new(events, found);
                }
        return id.Length >= Verification.ShortId && current!.Events.TryGetValue(id[..Verification.ShortId], out var match) &&
            (id.Length == Verification.ShortId || id == match.Id) ? match : null;
    }
}

public sealed partial class ShareEvents(IListings listings, ShareEventIndex index, Catalog catalog, TimeProvider clock)
{
    public const string Event = "event", Film = "film";
    private static readonly SharedEventResult Over = new(null, "This event is over."), Gone = new(null, "This event is no longer listed.");

    public Task<SharedEventResult> Find(string kind, string id, CancellationToken token) =>
        kind == Film ? FindFilm(id, token) : FindEvent(id, token);

    /// <summary>
    /// Where "See the event" goes, or null when the only link is oggio.ca (L2-289 criteria 4 and 5). This is the one
    /// place that decides: the email, the page's preview and the sentence after sending all follow it.
    /// </summary>
    public static string? LinkTo(Listing item) => "https://oggio.ca/e/" + EventPage.Slug(item);

    private async Task<SharedEventResult> FindEvent(string id, CancellationToken token)
    {
        // A plan keeps its ID in capitals and Explore uses the short form.
        if (index.Find(await listings.Upcoming(token), id.ToLowerInvariant()) is not var (full, known)) return Gone;
        var item = known.Item;
        if (item.End <= clock.GetUtcNow()) return Over;
        return new(new(Event, full, item.Title, When(item), item.Venue, "Cost",
            item.Price switch { 0 => "Free", null => "Check price", _ => FormattableString.Invariant($"${item.Price:0.##}") },
            item.ImagePath is { } path && OwnPicture().IsMatch(path) ? path : null, LinkTo(item)), null);
    }

    private async Task<SharedEventResult> FindFilm(string id, CancellationToken token)
    {
        if (!int.TryParse(id, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var number) ||
            await ListedFilms.Find(listings, number, clock.GetUtcNow(), token) is not var (film, over)) return Gone;
        if (over) return Over;
        var time = (film.Runtime / 60, film.Runtime % 60) switch
        {
            (0, var m) => $"{m}m", (var h, 0) => $"{h}h", var (h, m) => $"{h}h {m}m",
        };
        return new(new(Film, number.ToString(CultureInfo.InvariantCulture), film.Title,
            "In theatres from " + film.Release.ToString("ddd d MMMM", CultureInfo.InvariantCulture), "Theatres near you", "Film",
            film.Runtime > 0 ? $"{film.Certificate} · {time}" : film.Certificate, null, $"https://oggio.ca/e/film-{film.Id}"), null);
    }

    /// <summary>The time where the event is, whoever reads it.</summary>
    internal string When(Listing item)
    {
        var near = catalog.Places.Values.MinBy(place => place.KilometresTo(item.Latitude, item.Longitude))!;
        var zone = TimeZoneInfo.FindSystemTimeZoneById(near.Zone);
        DateTimeOffset start = TimeZoneInfo.ConvertTime(item.Start, zone), end = TimeZoneInfo.ConvertTime(item.End, zone);
        static string Text(DateTimeOffset at, string format) => at.ToString(format, CultureInfo.InvariantCulture);
        var until = item.UnknownEnd ? " · end unlisted"
            : " – " + Text(end, end.Date == start.Date ? "h:mm tt" : "ddd d MMMM, h:mm tt");
        return Text(start, "ddd d MMMM · h:mm tt") + until;
    }

    /// <summary>A picture file Oggio hosts, in a format every mail app draws.</summary>
    [GeneratedRegex(@"\A/images/(?:[\w-]+/)*[\w-]+\.(?:jpe?g|png)\z", RegexOptions.IgnoreCase)]
    private static partial Regex OwnPicture();
}
