using Oggio.Application.Discovery;
using Oggio.Domain;
using System.Globalization;
namespace Oggio.Infrastructure.Discovery;

public static class Facts
{
    private static readonly string[] ClockFormats = ["yyyy-MM-ddTHH:mm", "yyyy-MM-ddTHH:mm:ss.FFFFFFF"];
    private static readonly string[] OffsetFormats = ["yyyy-MM-ddTHH:mmzzz", "yyyy-MM-ddTHH:mm:ss.FFFFFFFzzz"];

    public static DateTimeOffset? ParseDate(string? value, string zone)
    {
        if (value is not { Length: >= 16 and <= 64 }) return null;
        value = value.Trim();
        var culture = CultureInfo.InvariantCulture;
        // General-purpose parsers can silently supply today's date or the server's time zone.
        if (value.EndsWith('Z')) value = value[..^1] + "+00:00";
        if (value.Length >= 22 && value[^6] is '+' or '-')
            return DateTimeOffset.TryParseExact(value, OffsetFormats, culture, DateTimeStyles.None, out var dto) ? dto : null;
        if (!DateTime.TryParseExact(value, ClockFormats, culture, DateTimeStyles.None, out var date) &&
            !DateTime.TryParseExact(value, "MMMM d, yyyy - h:mmtt", culture, DateTimeStyles.None, out date)) return null;
        var tz = TimeZoneInfo.FindSystemTimeZoneById(zone);
        return tz.IsInvalidTime(date) || tz.IsAmbiguousTime(date) ? null : new DateTimeOffset(TimeZoneInfo.ConvertTimeToUtc(DateTime.SpecifyKind(date, DateTimeKind.Unspecified), tz));
    }

    public static DateTimeOffset? NextMidnight(DateTimeOffset start, string zone)
    {
        var local = TimeZoneInfo.ConvertTimeBySystemTimeZoneId(start, zone);
        if (local.Date == DateTime.MaxValue.Date) return null;
        return ParseDate(local.Date.AddDays(1).ToString("s", CultureInfo.InvariantCulture), zone);
    }

    public static bool PublicLink(string? value) =>
        value is { Length: > 0 and <= 2048 } && Uri.TryCreate(value, UriKind.Absolute, out var uri) && Public(uri);

    private static bool Public(Uri uri)
    {
        if (uri.Scheme != "https" || !uri.IsDefaultPort || uri.UserInfo.Length != 0 || uri.IsLoopback ||
            uri.HostNameType != UriHostNameType.Dns || uri.AbsoluteUri.Length > 2048) return false;
        var host = uri.IdnHost.TrimEnd('.');
        var dot = host.LastIndexOf('.');
        return dot > 0 && host[(dot + 1)..] is not ("local" or "internal" or "localhost" or "test" or "invalid");
    }

    public static Listing? Make(Source source, string? name, string? venue, string? url, DateTimeOffset? start, DateTimeOffset? end, double? lat = null, double? lon = null, decimal? price = null, int min = 0, int max = 120, bool unknownEnd = false)
    {
        if (string.IsNullOrWhiteSpace(name) || name.Length > 240 || string.IsNullOrWhiteSpace(venue) || venue.Length > 240 ||
            start == null || end == null || end <= start || end - start > TimeSpan.FromDays(1) ||
            min < 0 || max > 120 || min > max || price < 0) return null;
        if (!Uri.TryCreate(source.Url, url ?? source.Url.AbsoluteUri, out var link) || !Public(link)) return null;
        if (source.Managed && !PublicPublisher.Address(link.AbsoluteUri))
            throw new InvalidDataException("Unsafe public event link.");
        venue = venue.Trim();
        if (source.Venues.TryGetValue(venue, out var point)) { lat ??= point.Latitude; lon ??= point.Longitude; venue = point.Name ?? venue; }
        if (lat is not (>= -90 and <= 90) || lon is not (>= -180 and <= 180)) return null;
        name = string.Join(" ", name.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
        if (!Attendance.InPerson(name, venue)) return null;
        return new(name, start.Value, end.Value, venue, lat.Value, lon.Value, link.AbsoluteUri, price, min, max, [], null, UnknownEnd: unknownEnd);
    }
}
