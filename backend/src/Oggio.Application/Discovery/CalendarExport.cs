using System.Text.Json;
using Oggio.Domain;

namespace Oggio.Application.Discovery;

public sealed record CityCalendar(byte[] Bytes, DateTimeOffset ExpiresAt)
{
    internal FeaturedEvent[] Candidates { get; init; } = [];
}

// Export only the public facts of the explicitly selected calendar. A library
// file is independent of every other subscription, including its expiration.
public static class CalendarExport
{
    public static Source[] Sources(Registry registry, PublicLibrary? library = null)
    {
        if (library != null)
        {
            var sources = registry.Sources.Where(source => source.Approved && PublicLibrary.For(source) == library).ToArray();
            return sources.Length == 1 ? sources : throw new InvalidDataException("Missing or duplicate library calendar.");
        }
        var selected = registry.Sources.Where(source => source.Approved &&
            source.Region == "Toronto" && source.Zone == "America/Toronto" &&
            source.Url.Host == "ckan0.cf.opendata.inter.prod-toronto.ca" &&
            source.Format is "toronto-drop-in" or "toronto-library").ToArray();
        if (selected.Length != 2 || selected[0].Format == selected[1].Format)
            throw new InvalidDataException("Both Toronto city calendars must be approved.");
        return selected;
    }

    public static async Task<CityCalendar> Create(Registry registry, IFeedStore store, DateTimeOffset now, CancellationToken token, PublicLibrary? library = null)
    {
        var zone = TimeZoneInfo.FindSystemTimeZoneById("America/Toronto");
        DateTimeOffset Local(DateTimeOffset instant) => TimeZoneInfo.ConvertTime(instant, zone);
        var end = Local(now).Date.AddDays(30);
        var listings = new List<Listing>();
        var asOf = now;
        foreach (var source in Sources(registry, library))
        {
            var url = source.Url.AbsoluteUri;
            var data = await store.Find(url, token);
            if (data == null || data.Source != url || !Verification.Fresh(data.CheckedAt, now) ||
                !Verification.Fresh(data.AsOf(), now))
                throw new InvalidDataException("Missing or expired public calendar.");
            if (data.AsOf() < asOf) asOf = data.AsOf();
            var tpl = source.Format == "toronto-library";
            var provider = library?.Provider ?? (tpl ? "Toronto Public Library" : "Toronto recreation");
            var origin = library?.Host ?? (tpl ? "tpl.bibliocommons.com" : "www.toronto.ca");
            foreach (var item in data.Listings)
            {
                if (item.Start < now || Local(item.Start).Date >= end) continue;
                if (item.Provider != provider || item.UnknownEnd || item.End <= item.Start ||
                    !Uri.TryCreate(item.Url, UriKind.Absolute, out var link) ||
                    link.Scheme != "https" || link.Host != origin || !link.IsDefaultPort || link.UserInfo.Length != 0 ||
                    library != null && !PublicLibrary.IsEventLink(link))
                    throw new InvalidDataException("Unexpected public calendar record.");
                listings.Add(item);
            }
        }
        if (listings.Count > (library == null ? 48000 : 500) || library == null && listings.Count == 0) throw new InvalidDataException("Unexpected public calendar size.");
        // Share each repeated activity's title, link, venue and audience across its sessions.
        var events = listings.GroupBy(item => new
        {
            item.Title, item.Venue, item.Url, item.Category, item.Audience, item.Provider,
            item.MinAge, item.MaxAge, item.Price
        }).Select(group => new
        {
            details = group.Key,
            times = group.Select(item => new[] { Local(item.Start), Local(item.End) })
        });
        var bytes = JsonSerializer.SerializeToUtf8Bytes(new { version = 1, asOf, count = listings.Count, events },
            JsonSerializerOptions.Web);
        if (bytes.Length > 4 * 1024 * 1024) throw new InvalidDataException("Public calendar exceeds 4 MiB.");
        return new(bytes, asOf + Verification.MaxAge)
        {
            Candidates = library == null ? FeaturedEvent.Upcoming(listings, now, zone) : []
        };
    }
}
