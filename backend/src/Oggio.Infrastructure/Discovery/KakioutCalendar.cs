using System.Globalization;
using System.Text.Json;
using Oggio.Application.Discovery;
using Oggio.Domain;

namespace Oggio.Infrastructure.Discovery;

// Public family listings only. Keep ongoing programmes whose original start
// precedes the rolling window. Never follow cursors, offers or affiliate links.
public sealed partial class KakioutCalendar : IPagedCalendar
{
    public string Format => "local-kakiout";

    public Uri Page(Source source, DateOnly first, string? cursor)
    {
        if (cursor != null && (!int.TryParse(cursor, NumberStyles.None, CultureInfo.InvariantCulture, out var n)
            || n is < 2 or > 12)) throw new InvalidDataException("Invalid event page number.");
        var query = FormattableString.Invariant($"&family=1&per_page=100&to={first.AddDays(29):yyyy-MM-dd}");
        return new(source.Url.AbsoluteUri + query + (cursor == null ? "" : "&page=" + cursor));
    }

    public string? NextCursor(string content, int page = 1)
    {
        using var json = JsonDocument.Parse(content);
        var root = json.RootElement;
        if (root.ValueKind != JsonValueKind.Object || !root.TryGetProperty("meta", out var meta) ||
            Number(meta, "current_page") != page || Number(meta, "per_page") != 100 ||
            Number(meta, "total") is not (>= 0 and <= 1200) || Number(meta, "last_page") is not (>= 1 and <= 12) ||
            !root.TryGetProperty("data", out var data) || data.ValueKind != JsonValueKind.Array)
            throw new InvalidDataException("Missing or excessive event pages.");
        var total = Number(meta, "total");
        var last = Number(meta, "last_page");
        if (last != Math.Max(1, (total + 99) / 100) || page > last || page < 1 ||
            data.GetArrayLength() != Math.Min(100, total - (page - 1) * 100))
            throw new InvalidDataException("Truncated event page.");
        return page == last ? null : (page + 1).ToString(CultureInfo.InvariantCulture);
    }

    private static int Number(JsonElement root, string field) =>
        root.ValueKind == JsonValueKind.Object && root.TryGetProperty(field, out var value) &&
        value.ValueKind == JsonValueKind.Number && value.TryGetInt32(out var n) ? n : -1;

    private static bool Is(JsonElement row, string key, JsonValueKind type) =>
        row.ValueKind == JsonValueKind.Object && row.TryGetProperty(key, out var value) && value.ValueKind == type;

    private static string? English(JsonElement row, string name) =>
        row.TryGetProperty(name, out var text) && Is(text, "en", JsonValueKind.String) ? text.Field("en") : null;

    public IEnumerable<Listing> Parse(Source source, string content)
    {
        using var json = JsonDocument.Parse(content);
        var root = json.RootElement;
        var city = source.Url.Query[6..];
        if (root.ValueKind != JsonValueKind.Object || !root.TryGetProperty("meta", out var meta) ||
            meta.Field("path") != source.Url.GetLeftPart(UriPartial.Path) || !Is(root, "data", JsonValueKind.Array) ||
            root.GetProperty("data").GetArrayLength() > 100) throw new InvalidDataException("Wrong family event page.");
        var entries = root.GetProperty("data").EnumerateArray().Where(row => row.ValueKind == JsonValueKind.Object)
            .GroupBy(row => row.Field("slug"), StringComparer.OrdinalIgnoreCase);
        foreach (var group in entries)
        {
            if (group.Key is not { Length: > 0 and <= 180 } slug ||
                !slug.All(c => char.IsAsciiLetterOrDigit(c) || c == '-') || group.Count() != 1) continue;
            var row = group.Single();
            var url = new Uri(source.Url, "/" + city + "/events/" + slug);
            if (row.Field("url") != url.AbsoluteUri || row.Field("city") != city ||
                row.Field("timezone") != source.Zone || row.Field("status") != "published" ||
                row.Field("attendance_mode") != "offline" || !Is(row, "family_friendly", JsonValueKind.True) ||
                !Is(row, "all_day", JsonValueKind.False) || !Is(row, "age_restriction", JsonValueKind.Null) ||
                !(Is(row, "ticket_status", JsonValueKind.Null) || row.Field("ticket_status") == "on_sale") ||
                English(row, "title") is not { Length: > 0 and <= 240 } title ||
                English(row, "summary") is not { Length: > 0 and <= 2048 } summary ||
                Attendance.Unavailable(title) || Attendance.Unavailable(summary) ||
                Attendance.AgeLimited(title + " " + summary) ||
                !row.Instant("starts_at", out var first) || !row.Instant("ends_at", out var last) || first >= last ||
                !row.TryGetProperty("venue", out var place) || place.ValueKind != JsonValueKind.Object ||
                place.Field("city") != city || English(place, "name") is not { Length: > 0 and <= 240 } venue ||
                !Attendance.InPerson(title, venue) || !Attendance.InPerson(summary, venue)) continue;
            var lat = (double?)null;
            var lon = (double?)null;
            if (place.Coordinate("latitude", out var y) && place.Coordinate("longitude", out var x))
            {
                if (!source.AcceptsLocation(venue, y, x)) continue;
                lat = y;
                lon = x;
            }
            else if (!source.Venues.ContainsKey(venue) || !Is(place, "latitude", JsonValueKind.Null) ||
                !Is(place, "longitude", JsonValueKind.Null)) continue;
            foreach (var listing in Occurrences(source, row, title, venue, url, first, last, lat, lon))
                yield return listing;
        }
    }
}
