using System.Text.Json;
using AngleSharp.Dom;
using Oggio.Application.Discovery;
using Oggio.Domain;

namespace Oggio.Infrastructure.Discovery;

public sealed partial class LocalVenueAdapter
{
    private sealed record Entry(Uri Url, string Title, string Venue, double Latitude, double Longitude,
        DateTimeOffset Start, DateTimeOffset? End, string Description, string[] Tags)
    {
        public bool Has(string tag) => Tags.Contains(tag);
    }

    // Decode the publisher's public event data once for both complete sessions
    // and runs with separate time tables. Retain no page or description.
    private static IEnumerable<Entry> Entries(Source source, IDocument page)
    {
        var found = false;
        foreach (var record in CalendarFrames.Read(page, "events"))
        {
            if (record.ValueKind != JsonValueKind.Array || record.GetArrayLength() != 4 ||
                record[3].ValueKind != JsonValueKind.Object || !record[3].TryGetProperty("events", out var events) ||
                events.ValueKind != JsonValueKind.Array) continue;
            found = true;
            foreach (var row in events.EnumerateArray())
            {
                if (row.Field("venue") is not { Length: > 0 and <= 240 } venue ||
                    row.Field("title") is not { Length: > 0 and <= 240 } title ||
                    row.Field("slug") is not { Length: > 0 and <= 180 } slug ||
                    !slug.All(c => char.IsAsciiLetterOrDigit(c) || c == '-') ||
                    !row.TryGetProperty("coordinates", out var point) ||
                    !point.Coordinate("lat", out var lat) || !point.Coordinate("lng", out var lon) ||
                    !source.AcceptsLocation(venue, lat, lon) ||
                    !row.Instant("startDate", out var start) || !row.TryGetProperty("categories", out var tags) ||
                    tags.ValueKind != JsonValueKind.Array || tags.GetArrayLength() > 24 ||
                    tags.EnumerateArray().Any(t => t.ValueKind != JsonValueKind.String) ||
                    title.Contains("parking", StringComparison.OrdinalIgnoreCase) ||
                    Attendance.Unavailable(title) || !Attendance.InPerson(title, venue)) continue;
                var details = row.Field("description") ?? "";
                if (details.Length > 0 && (Attendance.Unavailable(details) || !Attendance.InPerson(details, venue))) continue;
                var url = new Uri(source.Url, (source.DetailPath ?? "/events/") + slug);
                yield return new(url, title, venue, lat, lon, start,
                    row.Instant("endDate", out var finish) && finish > start ? finish : null,
                    details, tags.EnumerateArray().Select(t => t.GetString()!).ToArray());
            }
        }
        if (!found) throw new InvalidDataException("Missing tourism calendar data.");
    }

    private static IEnumerable<Listing> Direct(Source source, IEnumerable<Entry> entries)
    {
        foreach (var e in entries)
        {
            var familyFilm = e.Has("film-media") && e.Has("event-kids-family") && !e.Has("event-nightlife");
            // Prefer the arena's own schedule for games. Syndicated copies can disagree on start times.
            var tour = e.Venue == "Scotiabank Arena" && e.Has("tours") &&
                e.Title.Contains("VIP Guided Tour", StringComparison.OrdinalIgnoreCase);
            var category = tour ? "Sports tour" : familyFilm ? "Movies" : e.Has("live-music") ? "Live music" :
                e.Has("event-nightlife") ? "Nightlife" : e.Has("festivals") ? "Festival" :
                e.Has("arts-culture") ? "Arts and culture" : e.Has("family") ? "Family" : null;
            if (category == null) continue;
            var ages = e.Title + " " + e.Description;
            var min = !e.Has("event-nightlife") && Attendance.Unrestricted(ages) ? 0 : Attendance.AdultMinimum(ages);
            // A one-hour ticketing placeholder is unreliable.
            var end = e.End - e.Start <= TimeSpan.FromHours(8) && e.End - e.Start != TimeSpan.FromHours(1)
                ? e.End : null;
            if (familyFilm)
            {
                if (!end.HasValue || string.IsNullOrWhiteSpace(e.Description) || e.Description.StartsWith('$')) continue;
                if (!Attendance.AgeLimited(ages)) min = 0;
            }
            if (Session(source, e.Title, e.Venue, e.Url.AbsoluteUri, e.Start, "Destination Toronto",
                category, min, end, e.Latitude, e.Longitude) is { } item)
                yield return item with
                {
                    Audience = familyFilm && min == 0 ? "Family screening · check rating and accompaniment" : item.Audience,
                    Tags = e.Tags
                };
        }
    }
}
