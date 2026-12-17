using System.Text.Json;
using System.Xml.Linq;
using AngleSharp.Html.Parser;
using Microsoft.EntityFrameworkCore;
using Oggio.Application.Discovery;
using Oggio.Domain;

namespace Oggio.Infrastructure.Discovery;

public record SourceMapping(string Url, string Name, string Region, string Zone, string Format,
    string Venue, double? Latitude, double? Longitude, string Credit, string Terms, string Usage)
{
    public bool Supported => Format is "ical" or "rss" or "jsonld";
    public bool Valid => PublicPublisher.Address(Url) &&
        new[] { Name, Region, Zone, Format, Venue, Credit, Terms, Usage }.All(x =>
            x is { Length: <= 240 } && !x.Any(char.IsControl)) &&
        (Latitude == null && Longitude == null || Venue.Trim().Length > 0 &&
            Latitude is >= -90 and <= 90 && Longitude is >= -180 and <= 180);
    public bool Ready => Valid && Supported && PublicPublisher.Address(Terms) &&
        !new[] { Name, Region, Zone, Credit, Usage }.Any(string.IsNullOrWhiteSpace) &&
        TimeZoneInfo.TryFindSystemTimeZoneById(Zone, out _);

    public Source ToSource() => new(Region, Format, new Uri(Url), Zone, true, Terms,
        Latitude is double lat && Longitude is double lon ? new() { [Venue.Trim()] = new(lat, lon) } : [])
        { Credit = Credit, Managed = true };
}

public record SourceRevision(string Id, int Version, SourceMapping Mapping, string Action, string Actor,
    DateTimeOffset ChangedAt, bool Approved, bool Enabled);

public static class ManagedSources
{
    // The key of a saved row. A new key would lose every source staff have added.
    public const string Key = "managed-calendars";
    public static SourceRevision[] Decode(string? json) =>
        json == null ? [] : JsonSerializer.Deserialize<SourceRevision[]>(json)!;

    public static async Task<SourceRevision[]> Read(FamilyDb db, CancellationToken token) =>
        Decode(await db.AdminDocuments.AsNoTracking().Where(d => d.Id == Key).Select(d => d.Data)
            .SingleOrDefaultAsync(token)).DistinctBy(s => s.Id).ToArray();

    public static async Task<Source[]> Active(FamilyDb db, CancellationToken token) =>
        (await Read(db, token)).Where(s => s.Enabled && s.Approved && s.Mapping.Ready)
            .Select(s => s.Mapping.ToSource()).ToArray();

    public static async Task<bool> Owner(FamilyDb db, string? id, CancellationToken token)
    {
        var json = await db.AdminDocuments.AsNoTracking().Where(d => d.Id == "directory")
            .Select(d => d.Data).SingleAsync(token);
        using var entries = JsonDocument.Parse(json);
        return entries.RootElement.EnumerateArray().Any(e => e.GetProperty("Id").GetString() == id &&
            e.GetProperty("Role").GetString() == "Owner" && e.GetProperty("Subject").ValueKind == JsonValueKind.String);
    }
}

public record SourcePreview(string Format, string[] Links, int Accepted, int Rejected,
    int Duplicates, string[] Venues, Listing[] Samples, string? Blocker, bool? LocalTimes = null);

public sealed class SourceReader(IFetcher fetcher, IEnumerable<IEventAdapter> adapters, TimeProvider clock)
{
    public async Task<SourcePreview> Preview(SourceMapping mapping, CancellationToken token)
    {
        static SourcePreview Block(string reason) => new("", [], 0, 0, 0, [], [], reason);
        if (!mapping.Valid || string.IsNullOrWhiteSpace(mapping.Zone) || !TimeZoneInfo.TryFindSystemTimeZoneById(mapping.Zone, out _))
            return Block("Blocked address or invalid time zone");
        var source = mapping.ToSource() with { Terms = "Public preview only", Format = "preview" };
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(token);
        deadline.CancelAfter(TimeSpan.FromSeconds(35));
        try
        {
            var download = await fetcher.Read(source, null, deadline.Token);
            if (download?.Body is not { } raw)
                return Block(fetcher is PoliteFetcher polite && polite.Blocked(source.Url.IdnHost)
                    ? "Blocked by publisher policy" : "Publisher unavailable");
            var body = raw.Trim();
            string format;
            bool? local = null;
            string[] venues = [], links = [];
            int count;
            if (body.StartsWith("BEGIN:VCALENDAR", StringComparison.OrdinalIgnoreCase))
            {
                if (!body.EndsWith("END:VCALENDAR", StringComparison.OrdinalIgnoreCase)) return Block("Incomplete feed");
                format = "ical";
                var lines = body.Split('\n');
                local = lines.Any(line => line.StartsWith("DTSTART:", StringComparison.OrdinalIgnoreCase)
                    && !line.TrimEnd().EndsWith('Z'));
                count = lines.Count(l => l.TrimEnd().Equals("BEGIN:VEVENT", StringComparison.OrdinalIgnoreCase));
                venues = lines.Where(l => l.StartsWith("LOCATION:", StringComparison.OrdinalIgnoreCase))
                    .Select(l => l[9..].Trim()).Distinct().Take(8).ToArray();
            }
            else if (!body.Contains("<!DOCTYPE", StringComparison.OrdinalIgnoreCase) &&
                (body.Contains("<rss", StringComparison.OrdinalIgnoreCase) || body.Contains("<feed", StringComparison.OrdinalIgnoreCase)))
            {
                format = "rss";
                var xml = XDocument.Parse(body);
                if (xml.Root?.Name.LocalName is not ("feed" or "rss")) return Block("Needs a new adapter");
                count = xml.Descendants().Count(e => e.Name.LocalName is "item" or "entry");
                venues = xml.Descendants().Where(e => e.Name.LocalName is "location" or "where")
                    .Select(e => e.Attribute("valueString")?.Value ?? e.Value).Distinct().Take(8).ToArray();
            }
            else
            {
                using var html = new HtmlParser().ParseDocument(body);
                if (SchemaAdapter.NoIndex(html)) return Block("Blocked by publisher policy");
                links = html.QuerySelectorAll("link[rel=alternate],a[href]").Select(e => e.GetAttribute("href"))
                    .Where(l => l != null && new[] { ".ics", "rss", "atom", "ical" }.Any(x => l.Contains(x, StringComparison.OrdinalIgnoreCase)))
                    .Select(l => Uri.TryCreate(source.Url, l, out var url) ? url.AbsoluteUri : "")
                    .Where(PublicPublisher.Address).Distinct().Take(8).ToArray();
                if (html.QuerySelector("script[type='application/ld+json']") == null)
                    return Block("Needs a new adapter or a direct feed link") with { Links = links };
                format = "jsonld";
                count = SchemaAdapter.Scheduled(html).Count();
            }
            var parsed = adapters.Single(a => a.Format == format).Parse(source with { Format = format }, body)
                .Where(l => l.End > clock.GetUtcNow()).ToArray();
            var unique = parsed.DistinctBy(Verification.Key).ToArray();
            if (unique.Any(l => !PublicPublisher.Address(l.Url)))
                return Block("Blocked event link. Verify public listing URLs.");
            return new(format, links, unique.Length, Math.Max(count - parsed.Length, 0), parsed.Length - unique.Length,
                venues.Where(v => v.Length is > 0 and <= 240).ToArray(), unique.Take(6).ToArray(),
                count == 0 && unique.Length == 0 ? "No events in this source" :
                unique.Length == 0 ? "No usable events. Check dates and venue coordinates." :
                mapping.Format != format ? "Confirm the detected adapter and revalidate" : null, local);
        }
        catch (OperationCanceledException) when (!token.IsCancellationRequested) { return Block("Publisher timed out"); }
        catch (HttpRequestException) { return Block("Blocked or inaccessible publisher"); }
        catch (Exception) when (!token.IsCancellationRequested) { return Block("Could not read this source. Check the feed or adapter."); }
    }
}
