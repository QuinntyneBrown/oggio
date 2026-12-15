using System.Net;
using System.Text.Json;
using Oggio.Application.Discovery;
using Oggio.Domain;

namespace Oggio.Infrastructure.Discovery;

public sealed class SharedEventsAdapter : IPagedCalendar
{
    public string Format => "shared-events";
    internal static readonly CalendarArea Area = new(42, 45, -81, -77);

    public Uri Page(Source source, DateOnly first, string? cursor)
    {
        // Only add dates and an opaque cursor to the configured public endpoint. Never follow a feed-supplied URL.
        var window = FormattableString.Invariant($"&startDate={first:yyyy-MM-dd}&endDate={first.AddDays(30):yyyy-MM-dd}");
        var after = cursor is null ? "" : "&after=" + Uri.EscapeDataString(cursor);
        return new(source.Url.AbsoluteUri + window + after);
    }

    public string? NextCursor(string content, int page = 1)
    {
        using var document = JsonDocument.Parse(content);
        if (!document.RootElement.TryGetProperty("next_cursor", out var cursor) || cursor.ValueKind == JsonValueKind.Null)
            return null;
        if (cursor.ValueKind != JsonValueKind.String || cursor.GetString() is not { Length: <= 512 } next)
            throw new InvalidDataException("Invalid events cursor.");
        return next.Length == 0 ? null : next;
    }

    public IEnumerable<Listing> Parse(Source source, string content)
    {
        using var document = JsonDocument.Parse(content);
        var category = source.Url.Query.TrimStart('?').Split('&').FirstOrDefault(p => p.StartsWith("domain=", StringComparison.Ordinal)) switch
        {
            "domain=music" => "Live music",
            "domain=arts" => "Arts",
            "domain=community" => "Community",
            "domain=culture" => "Culture",
            _ => null
        };
        foreach (var row in document.RootElement.GetProperty("items").EnumerateArray())
        {
            // Shared Events Library licences can differ even within one page.
            if (row.Field("sel:licenseStatus") != "cc0" || row.Field("license") != "https://creativecommons.org/publicdomain/zero/1.0/" ||
                row.Field("@type") != "Event" || row.Field("allDay") is not (null or "False") ||
                row.Field("eventStatus") is not (null or "EventScheduled" or "https://schema.org/EventScheduled") ||
                row.Field("eventAttendanceMode") is not (null or "OfflineEventAttendanceMode" or "https://schema.org/OfflineEventAttendanceMode") ||
                !row.TryGetProperty("location", out var place) || place.ValueKind != JsonValueKind.Object ||
                !place.TryGetProperty("geo", out var geo) || !geo.Coordinate("latitude", out var lat) ||
                !geo.Coordinate("longitude", out var lon) || !Area.Contains(lat, lon)) continue;

            var name = WebUtility.HtmlDecode(row.Field("name"));
            var venue = WebUtility.HtmlDecode(place.Field("name"));
            if (Attendance.Unavailable(name) || Attendance.Unavailable(venue)) continue;
            var url = row.Field("url");
            if (!Facts.PublicLink(url))
            {
                url = row.Field("@id");
                if (!Facts.PublicLink(url) || new Uri(url!).Host != source.Url.Host || !new Uri(url!).AbsolutePath.StartsWith("/events/", StringComparison.Ordinal)) continue;
            }
            // The library's direct feed carries age and capacity information that would be lost in an aggregate.
            if (new Uri(url!).Host == "tpl.bibliocommons.com") continue;

            if (!row.Instant("startDate", out var start)) continue;
            var unknown = !row.TryGetProperty("endDate", out var finish) || finish.ValueKind == JsonValueKind.Null;
            DateTimeOffset? end = unknown ? Facts.NextMidnight(start, source.Zone) :
                row.Instant("endDate", out var time) ? time : null;

            var family = Attendance.Unrestricted(name!);
            if (Facts.Make(source, name, venue, url, start, end, lat, lon, min: family ? 0 : Attendance.AdultMinimum(name!), unknownEnd: unknown) is { } item)
                yield return item with
                {
                    Provider = "Togather", Category = category, Audience = family ? "All ages" : "Check age limits",
                    Tags = row.TryGetProperty("keywords", out var keywords) && keywords.ValueKind == JsonValueKind.Array
                        ? keywords.EnumerateArray().Where(k => k.ValueKind == JsonValueKind.String)
                            .Take(24).Select(k => k.GetString()!).ToArray() : []
                };
        }
    }
}
