using System.Globalization;
using Calendar = Ical.Net.Calendar;
using Oggio.Application.Discovery;
using Oggio.Domain;

namespace Oggio.Infrastructure.Discovery;

// Public "Add To Calendar" feeds. Unlike the companion RSS feeds, iCal carries
// the branch, GEO and real UTC instants. The numeric UID is the event page ID.
public sealed class LibraryCalendarAdapter(Catalog? catalog = null) : IEventAdapter
{
    private readonly InterestMatcher? activities = catalog == null ? null :
        new(catalog.ActivityKeywords.Keys, catalog.ActivityKeywords, includeName: false);
    public string Format => "library-ical";

    public IEnumerable<Listing> Parse(Source source, string content) => Read(source, content).Listings;

    public (IEnumerable<Listing> Listings, DateTimeOffset? GeneratedAt) Read(Source source, string content)
    {
        var library = PublicLibrary.For(source) ?? throw new InvalidDataException("Unknown library calendar.");
        var provider = library.Provider;
        var lines = content.Trim().Split('\n', StringSplitOptions.TrimEntries);
        var count = lines.Count(line => line == "BEGIN:VEVENT");
        if (lines[0] != "BEGIN:VCALENDAR" || lines[^1] != "END:VCALENDAR" ||
            lines.Count(line => line == "BEGIN:VCALENDAR") != 1 ||
            !lines.Contains($"PRODID:-//{provider}//Event Calendar//EN") ||
            !lines.Contains("METHOD:PUBLISH") || count > 500 || count != lines.Count(line => line == "END:VEVENT"))
            throw new InvalidDataException("Incomplete library calendar.");

        // These subscriptions generate a UTC DTSTAMP for each session at export.
        // Do not treat the time of download as proof that a cached export is new.
        DateTimeOffset? generated = null;
        var stamps = 0;
        foreach (var line in lines.Where(line => line.StartsWith("DTSTAMP:", StringComparison.Ordinal)))
        {
            stamps++;
            if (!DateTimeOffset.TryParseExact(line[8..], "yyyyMMdd'T'HHmmss'Z'", CultureInfo.InvariantCulture,
                DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal, out var stamp))
                throw new InvalidDataException("Invalid library timestamp.");
            if (generated == null || stamp < generated) generated = stamp;
        }
        var calendar = Calendar.Load(content.Trim());
        if (calendar == null || calendar.Method != "PUBLISH" || calendar.Events.Count != count || stamps != count)
            throw new InvalidDataException("Unexpected library export.");

        var records = new List<Listing>();
        foreach (var item in CalendarAdapter.Confirmed(calendar))
        {
            if (item.Status != "CONFIRMED" || item.Uid is not { Length: > 0 and <= 12 } id ||
                !id.All(char.IsAsciiDigit) || item.GeographicLocation is not { } point ||
                item.DtStart!.TzId != "UTC" || item.DtEnd!.TzId != "UTC" ||
                item.Location?.Split(" - ", 2)[0].Trim() is not { Length: > 0 } branch ||
                !source.Venues.TryGetValue(branch, out var mapped) ||
                !(Math.Abs(point.Latitude - mapped.Latitude) < .001 && Math.Abs(point.Longitude - mapped.Longitude) < .001))
                continue;
            var title = item.Summary!.Trim();
            var description = item.Description?.Trim() ?? "";
            if (title.Any(char.IsControl) || description.Length > 4096 ||
                description.Length > 0 && Attendance.Unavailable(description) ||
                LibraryAudience.Match(source.Region, title, description) is not { } band) continue;
            var url = new Uri(source.Url, "/event/" + id).AbsoluteUri;
            if (Facts.Make(source, title, branch, url, item.DtStart.AsUtc, item.DtEnd.AsUtc,
                price: band.Free ? 0 : null, min: band.Min, max: band.Max) is { } listing)
                records.Add(listing with
                {
                    Category = activities?.InFields([description]) is { Length: > 0 } topics
                        ? "Library, " + string.Join(", ", topics) : "Library",
                    Provider = provider,
                    PublisherVenue = listing.Venue == branch ? null : branch,
                    Audience = band.Label,
                    ChildRequired = band.ChildRequired
                });
        }
        return (records, generated);
    }
}
