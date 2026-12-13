using Oggio.Application.Discovery;
using Oggio.Domain;
using System.Globalization;
namespace Oggio.Infrastructure.Discovery;

public static class Facts
{
    public static DateTimeOffset? ParseDate(string? value, string zone)
    {
        if (string.IsNullOrWhiteSpace(value) || !value.Contains(':')) return null;
        var culture = CultureInfo.InvariantCulture;
        if (value.EndsWith('Z') || value.LastIndexOfAny(['+', '-']) > value.IndexOf(':'))
            return DateTimeOffset.TryParse(value, culture, DateTimeStyles.None, out var dto) ? dto : null;
        if (!DateTime.TryParse(value, culture, DateTimeStyles.None, out var date) &&
        !DateTime.TryParseExact(value, "MMMM d, yyyy - h:mmtt", culture, DateTimeStyles.None, out date)) return null;
        var tz = TimeZoneInfo.FindSystemTimeZoneById(zone);
        return tz.IsInvalidTime(date) ? null : new DateTimeOffset(TimeZoneInfo.ConvertTimeToUtc(DateTime.SpecifyKind(date, DateTimeKind.Unspecified), tz));
    }
    public static Listing? Make(Source source, string? name, string? venue, string? url, DateTimeOffset? start, DateTimeOffset? end, double? lat = null, double? lon = null, decimal? price = null, int min = 0, int max = 120, bool unknownEnd = false)
    {
        if (string.IsNullOrWhiteSpace(name) || string.IsNullOrWhiteSpace(venue) || start == null || end == null || end <= start || end - start > TimeSpan.FromDays(1)) return null;
        if (!Uri.TryCreate(source.Url, url ?? source.Url.AbsoluteUri, out var link) || link.Scheme is not ("http" or "https") || link.UserInfo.Length != 0) return null;
        venue = venue.Trim();
        if (source.Venues.TryGetValue(venue, out var point)) { lat ??= point.Latitude; lon ??= point.Longitude; venue = point.Name ?? venue; }
        if (lat is not (>= -90 and <= 90) || lon is not (>= -180 and <= 180)) return null;
        return new(string.Join(" ", name.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)), start.Value, end.Value, venue, lat.Value, lon.Value, link.AbsoluteUri, price, min, max, [], null, UnknownEnd: unknownEnd);
    }
}
