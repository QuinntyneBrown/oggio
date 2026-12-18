using System.Globalization;
using System.Net;
using System.Text;
using System.Text.Json;
using Oggio.Application.Events;

namespace Oggio.Api;

/// <summary>
/// What a link to an event says before any script runs (L2-299): the family app's document with the event's
/// own title, description, picture and canonical address. Every value is public and the same for every caller.
/// </summary>
public sealed class EventDocument(AppShell shell)
{
    public const int MostListed = 50_000;

    public string Site => shell.Site;

    public string Address(string slug) => $"{Site}/e/{slug}";

    /// <summary>The document for an event's public answer. Null is an unknown or expired event (404).</summary>
    public (string Html, string Tag) For(EventPageFile? page) =>
        page == null ? shell.Missing() : Known(JsonDocument.Parse(page.Bytes).RootElement);

    private (string Html, string Tag) Known(JsonElement facts)
    {
        string? Text(JsonElement from, string name) =>
            from.ValueKind == JsonValueKind.Object && from.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString() : null;
        // The answer holds the start in the event's own time zone.
        var start = facts.GetProperty("start").GetDateTimeOffset();
        var day = start.ToString("ddd d MMMM", CultureInfo.InvariantCulture);
        var price = !facts.TryGetProperty("price", out var cost) ? "Check price"
            : cost.GetDecimal() == 0 ? "Free" : FormattableString.Invariant($"From ${cost.GetDecimal():0.##}");
        var title = $"{Text(facts, "title")} · {day} | Oggio";
        var summary = facts.TryGetProperty("details", out var details) ? Text(details, "summary") : null;
        var description = summary ?? $"{day} · {start.ToString("h:mm tt", CultureInfo.InvariantCulture)} · {Text(facts, "venue")} · {price}";
        var address = Address(Text(facts, "slug")!);
        // Only a photo Oggio hosts, with words for it. Never a picture from another host.
        var (image, alt) = ($"{Site}/og-image.png", "Oggio — events in the GTA, picked for your family");
        if (facts.TryGetProperty("photos", out var photos) && photos.GetArrayLength() > 0 &&
            Text(photos[0], "src") is { } src && src.StartsWith('/') && !src.StartsWith("//", StringComparison.Ordinal) &&
            Text(photos[0], "alt") is { Length: > 0 } words)
            (image, alt) = (Site + src, words);

        return shell.Write(new(title, description, address, image, alt) { Hidden = Text(facts, "status") == "cancelled" });
    }

    /// <summary>
    /// Every published collection, then every upcoming event, with its last publish or check (L2-299 criterion 6,
    /// L2-334 criterion 5). Collections come first, so the limit never drops one.
    /// </summary>
    public string Sitemap(IEnumerable<(string Slug, DateTimeOffset PublishedAt)> collections, IEnumerable<(string Slug, DateTimeOffset CheckedAt)> events)
    {
        var xml = new StringBuilder("<?xml version=\"1.0\" encoding=\"UTF-8\"?>\n<urlset xmlns=\"http://www.sitemaps.org/schemas/sitemap/0.9\">\n");
        var list = collections.ToList();
        // The list page is there once there is a collection to list.
        var pages = (list.Count == 0 ? [] : new[] { (Address: Site + "/collections", At: list.Max(x => x.PublishedAt)) })
            .Concat(list.Select(item => (Address: $"{Site}/c/{item.Slug}", At: item.PublishedAt)))
            .Concat(events.Select(item => (Address: Address(item.Slug), At: item.CheckedAt)));
        foreach (var (address, at) in pages.Take(MostListed))
            xml.Append("<url><loc>").Append(WebUtility.HtmlEncode(address)).Append("</loc><lastmod>")
                .Append(at.UtcDateTime.ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", CultureInfo.InvariantCulture)).Append("</lastmod></url>\n");
        return xml.Append("</urlset>\n").ToString();
    }

    /// <summary>One VEVENT (L2-295 criterion 3). Nothing in it varies between callers.</summary>
    public string Calendar(Domain.Listing item, string shortId, string slug, DateTimeOffset checkedAt)
    {
        static string Utc(DateTimeOffset at) => at.UtcDateTime.ToString("yyyyMMdd'T'HHmmss'Z'", CultureInfo.InvariantCulture);
        static string Plain(string text) => text.Replace("\\", "\\\\").Replace(";", "\\;").Replace(",", "\\,")
            .Replace("\r\n", "\\n").Replace("\n", "\\n").Replace("\r", "\\n");
        var file = new StringBuilder();
        void Line(string line)
        {
            // RFC 5545: at most 75 octets a line. Longer lines continue after a line break and a space.
            var bytes = 0;
            foreach (var rune in line.EnumerateRunes())
            {
                if (bytes + rune.Utf8SequenceLength > 73) { file.Append("\r\n "); bytes = 1; }
                file.Append(rune.ToString());
                bytes += rune.Utf8SequenceLength;
            }
            file.Append("\r\n");
        }
        Line("BEGIN:VCALENDAR");
        Line("VERSION:2.0");
        Line("PRODID:-//Oggio//Event page//EN");
        Line("BEGIN:VEVENT");
        Line($"UID:{shortId}@oggio.ca");
        Line("DTSTAMP:" + Utc(checkedAt));
        Line("DTSTART:" + Utc(item.Start));
        Line("DTEND:" + Utc(item.UnknownEnd ? item.Start.AddHours(1) : item.End));
        Line("SUMMARY:" + Plain(item.Title));
        Line("LOCATION:" + Plain(item.Venue));
        Line("URL:" + Address(slug));
        Line("END:VEVENT");
        Line("END:VCALENDAR");
        return file.ToString();
    }
}

/// <summary>
/// L2-301 criterion 5: at most 120 reads of the public event and collection pages from one address in any 60 seconds.
/// The area lists, photos and a household's own reads are counted elsewhere or not at all.
/// </summary>
public sealed class EventPageLimiter(TimeProvider clock, int allowed = EventPageLimiter.Default) : SlidingWindow(clock, allowed, TimeSpan.FromSeconds(60))
{
    public const int Default = 120;

    private static bool Counted(PathString path) =>
        path.StartsWithSegments("/e") || path.StartsWithSegments("/c") || path == "/sitemap.xml" ||
        path.StartsWithSegments("/api/collections") ||
        path.StartsWithSegments("/api/events", out var rest) && rest.Value is { Length: > 1 } tail && tail != "/areas" &&
            !tail.Contains("/photos/", StringComparison.Ordinal) && !tail.EndsWith("/fit", StringComparison.Ordinal);

    public static void Use(WebApplication app) =>
        app.Use(async (context, next) =>
        {
            var request = context.Request;
            if ((HttpMethods.IsGet(request.Method) || HttpMethods.IsHead(request.Method)) && Counted(request.Path) &&
                context.RequestServices.GetRequiredService<EventPageLimiter>().TrySpend(CreationLimiter.Address(context)) is { } wait)
            {
                await WriteLimiter.Refuse(context, wait, "Too many requests. Try again in a moment.");
                return;
            }
            await next();
        });
}
