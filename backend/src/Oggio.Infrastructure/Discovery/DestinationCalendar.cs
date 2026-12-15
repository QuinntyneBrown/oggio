using System.Text.Json;
using AngleSharp.Dom;
using AngleSharp.Html.Parser;
using Oggio.Application.Discovery;
using Oggio.Domain;

namespace Oggio.Infrastructure.Discovery;

public sealed partial class LocalVenueAdapter
{
    private sealed record Entry(Uri Url, string Title, string Venue, double Latitude, double Longitude,
        DateTimeOffset Start, DateTimeOffset? End, string Description, string[] Tags)
    {
        public bool Has(string tag) => Tags.Contains(tag);
        [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
        public bool Free { get; init; }
    }

    private sealed record Run(Entry Card, DateOnly First, DateOnly Last, int PriorityGroup)
        : CalendarLink(Card.Url, First, true)
    {
        public DateTimeOffset[] Times { get; init; } = [];
        public override object Evidence() => Times.Length > 0 ? new { Card, Times } : Card;
        public override bool PublishesSchedule() => Card.End != null;
    }

    public CalendarOverview Index(Source source, string content, DateOnly first)
    {
        if (source.Series is not { } rules || source.DetailPath == null ||
            !content.Contains("</html>", StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException("Missing series index.");
        using var page = new HtmlParser().ParseDocument(content);
        if (CalendarIndex.Restricted(page)) throw new InvalidDataException("Restricted calendar.");

        var denied = page.QuerySelectorAll("a[rel][href]")
            .Where(a => a.GetAttribute("rel")!.Contains("nofollow", StringComparison.OrdinalIgnoreCase))
            .Select(a => Uri.TryCreate(source.Url, a.GetAttribute("href"), out var url) ? url.AbsolutePath : null)
            .OfType<string>().ToHashSet();
        var zone = TimeZoneInfo.FindSystemTimeZoneById(source.Zone);
        DateOnly Day(DateTimeOffset t) => DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(t, zone).DateTime);

        var single = new List<Entry>();
        var series = new List<Run>();
        foreach (var e in Entries(source, page))
        {
            if (denied.Contains(e.Url.AbsolutePath)) continue;
            var reviewed = rules.FamilyAdmission.ContainsKey(e.Venue);
            if (e.End is not { } end || Day(e.Start) == Day(end) ||
                !(e.Has("event-kids-family") || reviewed && e.Has("exhibition")))
            {
                single.Add(e);
                continue;
            }
            // A date envelope may start months ago. Resolve ongoing and
            // upcoming series only, without turning the edges into sessions.
            var start = Day(e.Start);
            var last = Day(end);
            if (last < first || start.DayNumber - first.DayNumber >= 30 || e.Has("event-nightlife") ||
                Attendance.AdultOnly(e.Description + " " + e.Title)) continue;
            var priority = Array.FindIndex(rules.Priority, e.Has);
            var group = reviewed ? -1 : priority < 0 ? rules.Priority.Length : priority;
            series.Add(new(e, start < first ? first : start, last, group));
        }
        // Conflicting cards for the same page need a new calendar check.
        var runs = series.GroupBy(s => s.Url).Where(g => g.Count() == 1).Select(g => g.Single());
        // The first round normally covers one programme per venue. Allow a
        // second if its heading explicitly names a different family activity.
        // A venue with many similar exhibits still cannot fill the round.
        bool Later(Run run) => run.First.DayNumber - first.DayNumber >= 14;
        IEnumerable<(Run item, int rank)> Spread(IEnumerable<Run> venue)
        {
            var named = new HashSet<string>(StringComparer.Ordinal);
            var extra = false;
            var rank = 0;
            foreach (var run in venue.OrderBy(Later).ThenBy(s => s.PriorityGroup)
                .ThenBy(s => s.Last).ThenBy(s => s.First).ThenBy(s => s.Url.AbsolutePath, StringComparer.Ordinal))
            {
                if (!extra && !Later(run) && activities != null)
                {
                    var count = named.Count;
                    named.UnionWith(activities.InFields([run.Card.Title]));
                    if (rank > 0 && named.Count > count)
                    {
                        extra = true;
                        yield return (run, 0);
                        continue;
                    }
                }
                yield return (run, rank++);
            }
        }
        var grouped = runs.GroupBy(run => run.Card.Venue, StringComparer.OrdinalIgnoreCase)
            .SelectMany(Spread)
            .OrderBy(x => Later(x.item)).ThenBy(x => x.rank)
            .ThenBy(x => x.item.PriorityGroup).ThenBy(x => x.item.Last).ThenBy(x => x.item.First)
            .ThenBy(x => x.item.Url.AbsolutePath, StringComparer.Ordinal);
        return new(Direct(source, single).ToArray(), [.. grouped.Select(x => x.item)]);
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
                    details, tags.EnumerateArray().Select(t => t.GetString()!).ToArray())
                {
                    Free = row.TryGetProperty("otherFeatures", out var features) &&
                        features.ValueKind == JsonValueKind.Array && features.GetArrayLength() == 1 &&
                        features[0].ValueKind == JsonValueKind.String && features[0].GetString() == "free"
                };
            }
        }
        if (!found) throw new InvalidDataException("Missing tourism calendar data.");
    }

    private IEnumerable<Listing> Direct(Source source, IEnumerable<Entry> entries)
    {
        foreach (var e in entries)
        {
            var familyFilm = e.Has("film-media") && e.Has("event-kids-family") && !e.Has("event-nightlife");
            if (!familyFilm && e.Has("event-kids-family") && !e.Has("event-nightlife") &&
                FamilyInvitation().IsMatch(e.Description))
            {
                foreach (var session in FamilySessions(source, e)) yield return session;
                continue;
            }
            // Prefer the arena's own schedule for games. Syndicated copies can disagree on start times.
            var tour = e.Has("tours") && source.Venues.ContainsKey(e.Venue) && SportsVenue().IsMatch(e.Venue) &&
                e.Title.Contains(e.Venue, StringComparison.OrdinalIgnoreCase) && GuidedTour().IsMatch(e.Title);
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
