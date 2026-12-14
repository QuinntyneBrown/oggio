using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;
using AngleSharp.Dom;
using AngleSharp.Html.Parser;
using Oggio.Application.Discovery;
using Oggio.Domain;

namespace Oggio.Infrastructure.Discovery;

// Personal local calendars only. An adult listing never establishes eligibility for a child.
public sealed class LocalVenueAdapter : IEventAdapter
{
    public string Format => "local-venue";
    private static string Text(IElement? element) =>
        string.Join(' ', (element?.TextContent ?? "").Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));

    public IEnumerable<Listing> Parse(Source source, string content)
    {
        if (!content.Contains("</html>", StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException("Truncated venue calendar.");
        using var page = new HtmlParser().ParseDocument(content);
        if (SchemaAdapter.NoIndex(page)) return [];
        var events = source.AccompaniedTeamGames != null ? Arena(source, page) : source.Url.Host switch
        {
            "www.destinationtoronto.com" => Toronto(source, page),
            "tonightlife.co" => Headliners(source, page),
            "tourismhamilton.com" => Hamilton(source, page),
            _ => throw new InvalidDataException("Unknown venue calendar.")
        };
        return events.ToArray();
    }

    private static DateTimeOffset? Local(Source source, string value, string format) =>
        DateTime.TryParseExact(value, format, CultureInfo.InvariantCulture, DateTimeStyles.AllowWhiteSpaces, out var time)
            ? Facts.ParseDate(time.ToString("s", CultureInfo.InvariantCulture), source.Zone) : null;

    private static Listing? Session(Source source, string title, string venue, string? path, DateTimeOffset? start,
        string provider, string category, int min = 18, DateTimeOffset? end = null, double? lat = null, double? lon = null)
    {
        if (start == null || Attendance.Unavailable(title) ||
            (lat.HasValue && lon.HasValue ? !source.AcceptsLocation(venue, lat.Value, lon.Value) : !source.Venues.ContainsKey(venue)) ||
            !Uri.TryCreate(source.Url, path, out var url) || url.Host != source.Url.Host) return null;
        var listing = Facts.Make(source, title, venue, url.AbsoluteUri, start,
            end ?? Facts.NextMidnight(start.Value, source.Zone), lat, lon, min: min, unknownEnd: end == null);
        return listing == null ? null : listing with
        {
            Provider = provider, Category = category, Audience = min == 0 ? "All ages" :
                min > 18 ? $"Ages {min}+" : "Check age limits"
        };
    }

    private static IEnumerable<Listing> Arena(Source source, IDocument page)
    {
        var venue = source.Venues.Keys.Single();
        var cards = page.QuerySelectorAll(".eventItem");
        if (cards.Length == 0) throw new InvalidDataException("Missing arena schedule.");
        foreach (var card in cards)
        {
            var link = card.QuerySelector("h3.title a");
            var name = Text(link);
            var date = Text(card.QuerySelector(".m-date__singleDate")).Replace(" / ", " ");
            var time = Text(card.QuerySelector(".time .start"));
            var evidence = Text(card);
            if (link?.GetAttribute("href") is not { Length: > 0 } path ||
                !Uri.TryCreate(source.Url, path, out var detail) || detail.AbsolutePath == source.Url.AbsolutePath ||
                detail.Fragment.Length > 0 || Attendance.Unavailable(evidence) || card.QuerySelector("a.tickets.onsalenow") == null ||
                !name.Contains(" vs ", StringComparison.OrdinalIgnoreCase)) continue;
            var start = Local(source, $"{date} {time}", "dddd MMM d, yyyy h:mm tt");
            // The arena's child ticket policy applies to regular team games.
            // A matchup title alone is insufficient for a family recommendation.
            var supervised = card.ClassList.Contains("team") && !Attendance.AgeLimited(evidence);
            if (Session(source, name, venue, path, start,
                venue, "Live sports", supervised ? 0 : Attendance.AdultMinimum(evidence)) is { } game)
                yield return supervised ? game with { Audience = "Children with an adult · check ticket requirements" } : game;
        }
    }

    private static IEnumerable<Listing> Hamilton(Source source, IDocument page)
    {
        var title = Text(page.QuerySelector("h1.banner__title-content"));
        var venue = Text(page.QuerySelector("a[href^='/partner/']"));
        var date = page.QuerySelector("h2.info__date") ?? throw new InvalidDataException("Missing Hamilton date.");
        var text = string.Join(" ", date.ChildNodes.Select(n => n.TextContent.Trim())).Replace(".", "");
        var category = page.QuerySelector("a[href='/events-calendar/category/sports']") != null ? "Live sports" :
            page.QuerySelector("a[href='/events-calendar/category/music']") != null ? "Arena concert" : null;
        if (category == null) yield break;
        var start = Local(source, text, "MMMM d, yyyy h:mm tt");
        if (Session(source, title, venue, source.Url.AbsoluteUri, start, "Tourism Hamilton", category) is { } show)
            yield return show;
    }

    private static IEnumerable<Listing> Headliners(Source source, IDocument page)
    {
        var sections = page.QuerySelectorAll("section[aria-labelledby^='d-']");
        if (sections.Length == 0) throw new InvalidDataException("Missing nightlife calendar.");
        foreach (var section in sections)
        {
            var date = section.GetAttribute("aria-labelledby")![2..];
            foreach (var card in section.QuerySelectorAll("article"))
            {
                if (!card.QuerySelectorAll("span").Any(span => Text(span) == "Headliner") ||
                    Attendance.Unavailable(Text(card))) continue;
                var link = card.QuerySelector("h3 a");
                var path = link?.GetAttribute("href");
                if (path == null || !path.StartsWith("/events/", StringComparison.Ordinal) ||
                    !path.EndsWith("-" + date, StringComparison.Ordinal)) continue;
                var venue = Text(card.QuerySelector("h3 + p span"));
                var clock = Text(link?.ParentElement?.PreviousElementSibling).Replace(".", "");
                var value = $"{date} {clock}";
                var start = Local(source, value, "yyyy-MM-dd h tt") ?? Local(source, value, "yyyy-MM-dd h:mm tt");
                if (Session(source, Text(link), venue, path, start, "Tonightlife", "Live music headliner", 19) is { } show)
                    yield return show;
            }
        }
    }

    // The public calendar includes upcoming events as JSON in a Next.js data frame.
    // Decode the two JSON layers without evaluating scripts or requesting detail pages.
    private static IEnumerable<Listing> Toronto(Source source, IDocument page)
    {
        const string prefix = "self.__next_f.push(";
        var found = false;
        foreach (var script in page.QuerySelectorAll("script"))
        {
            var raw = script.TextContent.Trim().TrimEnd(';');
            if (!raw.StartsWith(prefix, StringComparison.Ordinal) || !raw.EndsWith(')') ||
                !raw.Contains("\\\"events\\\":", StringComparison.Ordinal) &&
                !raw.Contains("\\u0022events\\u0022:", StringComparison.Ordinal)) continue;
            using var frame = JsonDocument.Parse(raw.AsMemory(prefix.Length, raw.Length - prefix.Length - 1));
            var payload = frame.RootElement[1].GetString() ?? throw new InvalidDataException("Missing calendar frame.");
            using var data = JsonDocument.Parse(payload.AsMemory(payload.IndexOf(':') + 1));
            var record = data.RootElement;
            if (record.ValueKind != JsonValueKind.Array || record.GetArrayLength() != 4 ||
                record[3].ValueKind != JsonValueKind.Object || !record[3].TryGetProperty("events", out var events)) continue;
            found = true;
            foreach (var row in events.EnumerateArray())
            {
                var venue = row.Field("venue");
                var title = row.Field("title");
                var slug = row.Field("slug");
                if (string.IsNullOrWhiteSpace(venue) || title == null ||
                    slug is not { Length: > 0 } || !slug.All(c => char.IsAsciiLetterOrDigit(c) || c == '-') ||
                    !row.TryGetProperty("coordinates", out var point) ||
                    !point.Coordinate("lat", out var lat) || !point.Coordinate("lng", out var lon) ||
                    !row.Instant("startDate", out var start) || !row.TryGetProperty("categories", out var tags) ||
                    tags.ValueKind != JsonValueKind.Array || title.Contains("parking", StringComparison.OrdinalIgnoreCase)) continue;

                bool Has(string tag) => tags.EnumerateArray().Any(t => t.ValueKind == JsonValueKind.String && t.ValueEquals(tag));
                var familyFilm = Has("film-media") && Has("event-kids-family") && !Has("event-nightlife");
                // Prefer the arena's own schedule for games. Syndicated copies can disagree on start times.
                var tour = venue == "Scotiabank Arena" && Has("tours") && title.Contains("VIP Guided Tour", StringComparison.OrdinalIgnoreCase);
                var category = tour ? "Sports tour" : familyFilm ? "Movies" : Has("live-music") ? "Live music" :
                    Has("event-nightlife") ? "Nightlife" : Has("festivals") ? "Festival" :
                    Has("arts-culture") ? "Arts and culture" : Has("family") ? "Family" : null;
                if (category == null) continue;
                var details = row.Field("description") ?? "";
                if (details.Length > 0 && (Attendance.Unavailable(details) || !Attendance.InPerson(details, venue))) continue;
                var ages = title + " " + details;
                var min = !Has("event-nightlife") && Attendance.Unrestricted(ages) ? 0 : Attendance.AdultMinimum(ages);
                // Some rows span multiple performances or have an inverted end. Keep
                // only the published start. A one-hour ticketing placeholder is also unreliable.
                DateTimeOffset? end = row.Instant("endDate", out var finish) && finish > start &&
                    finish - start <= TimeSpan.FromHours(8) && finish - start != TimeSpan.FromHours(1) ? finish : null;
                // A single screening in the publisher's children's programme
                // still needs a resolved description and no narrower limit.
                if (familyFilm)
                {
                    if (!end.HasValue || string.IsNullOrWhiteSpace(details) || details.StartsWith('$')) continue;
                    if (!Attendance.AgeLimited(ages)) min = 0;
                }
                if (Session(source, title, venue, "/events/" + slug, start, "Destination Toronto",
                    category, min, end, lat, lon) is { } item)
                    yield return item with
                    {
                        Audience = familyFilm && min == 0 ? "Family screening · check rating and accompaniment" : item.Audience,
                        Tags = tags.EnumerateArray().Where(t => t.ValueKind == JsonValueKind.String)
                            .Take(24).Select(t => t.GetString()!).ToArray()
                    };
            }
        }
        if (!found) throw new InvalidDataException("Missing Toronto calendar data.");
    }
}
