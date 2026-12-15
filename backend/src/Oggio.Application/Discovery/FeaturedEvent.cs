using Oggio.Domain;

namespace Oggio.Application.Discovery;

public sealed record FeaturedEvent(string Title, DateTimeOffset Start, DateTimeOffset End, string Venue,
    decimal? Price, string Provider, string Url)
{
    internal DateTimeOffset ExpiresAt { get; init; }

    // Only the approved city export reaches here. Keep the shortlist alongside the cached
    // calendar so an event starting between refreshes can give way to the next one.
    internal static FeaturedEvent[] Upcoming(IEnumerable<Listing> listings, DateTimeOffset now, TimeZoneInfo zone)
    {
        DateTimeOffset Local(DateTimeOffset instant) => TimeZoneInfo.ConvertTime(instant, zone);
        var today = Local(now).Date;
        var end = today.AddDays(7);
        var candidates = new List<FeaturedEvent>();
        foreach (var item in listings)
        {
            if (item.Start <= now || item.StartConflict != null || item.MinAge >= 18 ||
                item.Provider == null || string.IsNullOrWhiteSpace(item.Audience) ||
                item.VerifiedAt is not { } verified || !Verification.Fresh(verified, now)) continue;
            var start = Local(item.Start);
            if (start.Date >= end || start.Date == today && Local(verified).Date != today || !IsPublicLink(item)) continue;
            var expiry = verified + Verification.MaxAge;
            if (item.Facility is { } facility)
            {
                if (facility.Status != Notice.NoneListed || facility.CheckedAt is not { } check ||
                    !Verification.Fresh(check, now)) continue;
                if (check < verified) expiry = check + Verification.MaxAge;
            }
            candidates.Add(new(item.Title, start, Local(item.End), item.Venue, item.Price, item.Provider, item.Url)
            {
                ExpiresAt = expiry
            });
        }
        return candidates.OrderBy(item => item.Start.Date)
            .ThenByDescending(item => item.Provider == "Toronto Public Library")
            .ThenBy(item => item.Start)
            .ThenBy(item => item.Title, StringComparer.Ordinal)
            .ThenBy(item => item.Venue, StringComparer.Ordinal)
            .ThenBy(item => item.Url, StringComparer.Ordinal).ToArray();
    }

    // Feature only the public detail routes the two adapters construct, never arbitrary
    // paths or tracking parameters on an otherwise approved host.
    private static bool IsPublicLink(Listing item)
    {
        const string library = "https://tpl.bibliocommons.com/events/";
        const string recreation = "https://www.toronto.ca/explore-enjoy/parks-recreation/places-spaces/parks-and-recreation-facilities/location/?id=";
        return item.Provider switch
        {
            "Toronto Public Library" => item.Url.StartsWith(library, StringComparison.Ordinal) &&
                item.Url[library.Length..] is { Length: 24 } id && id.All(char.IsAsciiHexDigit),
            "Toronto recreation" => item.Url.StartsWith(recreation, StringComparison.Ordinal) &&
                item.Url[recreation.Length..] is { Length: > 0 and <= 12 } id && id.All(char.IsAsciiDigit),
            _ => false
        };
    }
}
