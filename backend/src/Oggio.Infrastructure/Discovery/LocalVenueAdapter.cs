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
        var events = source.Url.Host switch
        {
            "www.scotiabankarena.com" => Arena(source, page),
            "www.destinationtoronto.com" => Toronto(source, page),
            "tonightlife.co" => Headliners(source, page),
            "andreabocelli.com" => Tour(source, page),
            "tourismhamilton.com" => Hamilton(source, page),
            _ => throw new InvalidDataException("Unknown venue calendar.")
        };
        return events.ToArray();
    }

    private static DateTimeOffset? Local(Source source, string value, string format) =>
        DateTime.TryParseExact(value, format, CultureInfo.InvariantCulture, DateTimeStyles.AllowWhiteSpaces, out var time)
            ? Facts.ParseDate(time.ToString("s", CultureInfo.InvariantCulture), source.Zone) : null;

    private static Listing? Session(Source source, string title, string venue, string? path, DateTimeOffset? start,
        string provider, string category, int min = 18, DateTimeOffset? end = null)
    {
        if (start == null || Attendance.Unavailable(title) || !source.Venues.ContainsKey(venue) ||
            !Uri.TryCreate(source.Url, path, out var url) || url.Host != source.Url.Host) return null;
        var listing = Facts.Make(source, title, venue, url.AbsoluteUri, start,
            end ?? Facts.NextMidnight(start.Value, source.Zone), min: min, unknownEnd: end == null);
        return listing == null ? null : listing with
        {
            Provider = provider, Category = category, Audience = min > 18 ? $"Ages {min}+" : "Check age limits"
        };
    }

    private static IEnumerable<Listing> Arena(Source source, IDocument page)
    {
        var cards = page.QuerySelectorAll(".eventItem");
        if (cards.Length == 0) throw new InvalidDataException("Missing arena schedule.");
        foreach (var card in cards)
        {
            var link = card.QuerySelector("h3.title a");
            var name = Text(link);
            var date = Text(card.QuerySelector(".m-date__singleDate")).Replace(" / ", " ");
            var time = Text(card.QuerySelector(".time .start"));
            if (Attendance.Unavailable(Text(card)) || card.QuerySelector("a.tickets.onsalenow") == null ||
                !name.Contains(" vs ", StringComparison.OrdinalIgnoreCase)) continue;
            var start = Local(source, $"{date} {time}", "dddd MMM d, yyyy h:mm tt");
            if (Session(source, name, source.Venues.Keys.Single(), link?.GetAttribute("href"), start,
                "Scotiabank Arena", "Live sports") is { } game) yield return game;
        }
    }

    private static IEnumerable<Listing> Hamilton(Source source, IDocument page)
    {
        var title = Text(page.QuerySelector("h1.banner__title-content"));
        var venue = Text(page.QuerySelector("a[href^='/partner/']"));
        var date = page.QuerySelector("h2.info__date") ?? throw new InvalidDataException("Missing Hamilton date.");
        var text = string.Join(" ", date.ChildNodes.Select(n => n.TextContent.Trim())).Replace(".", "");
        if (page.QuerySelector("a[href='/events-calendar/category/sports']") == null) yield break;
        var start = Local(source, text, "MMMM d, yyyy h:mm tt");
        if (Session(source, title, venue, source.Url.AbsoluteUri, start, "Tourism Hamilton", "Live sports") is { } game)
            yield return game;
    }

    private static IEnumerable<Listing> Tour(Source source, IDocument page)
    {
        var artist = page.QuerySelector("meta[property='og:site_name']")?.GetAttribute("content");
        var shows = page.QuerySelectorAll("li.m-gig");
        if (artist == null || shows.Length == 0) throw new InvalidDataException("Missing artist tour dates.");
        foreach (var show in shows)
        {
            if (Text(show.QuerySelector(".m-gig__title")) != "Hamilton, Canada" || Attendance.Unavailable(Text(show))) continue;
            var venue = Text(show.QuerySelector(".m-gig__location"));
            var date = show.QuerySelector(".m-gig-detail__description p")?.FirstChild?.TextContent.Trim() ?? "";
            var start = Local(source, Regex.Replace(date, @"(?<=\d)(st|nd|rd|th)\b", ""), "dddd, MMMM d yyyy, h:mm tt");
            var link = show.QuerySelector("a.m-gig__link")?.GetAttribute("href");
            if (Session(source, artist, venue, link, start, artist, "Live music tour") is { } concert) yield return concert;
        }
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
                !raw.Contains("\\\"events\\\":", StringComparison.Ordinal)) continue;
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
                if (venue == null || !source.Venues.TryGetValue(venue, out var place) || title == null ||
                    slug is not { Length: > 0 } || !slug.All(c => char.IsAsciiLetterOrDigit(c) || c == '-') ||
                    !row.TryGetProperty("coordinates", out var point) ||
                    !point.Coordinate("lat", out var lat) || !point.Coordinate("lng", out var lon) ||
                    Math.Abs(lat - place.Latitude) > .002 || Math.Abs(lon - place.Longitude) > .002 ||
                    !row.Instant("startDate", out var start) || !row.TryGetProperty("categories", out var tags) ||
                    tags.ValueKind != JsonValueKind.Array || title.Contains("parking", StringComparison.OrdinalIgnoreCase)) continue;

                bool Has(string tag) => tags.EnumerateArray().Any(t => t.ValueKind == JsonValueKind.String && t.ValueEquals(tag));
                // Prefer the arena's own schedule for games. Syndicated copies can disagree on start times.
                var tour = venue == "Scotiabank Arena" && Has("tours") && title.Contains("VIP Guided Tour", StringComparison.OrdinalIgnoreCase);
                if (!tour && !Has("live-music") && !Has("event-nightlife")) continue;
                var details = row.Field("description") ?? "";
                if (details.Length > 0 && Attendance.Unavailable(details)) continue;
                var ages = title + " " + details;
                var min = ages.Contains("21+") ? 21 : ages.Contains("19+") ? 19 : 18;
                // Some rows span multiple performances or have an inverted end. Keep
                // only the published start. A one-hour ticketing placeholder is also unreliable.
                DateTimeOffset? end = row.Instant("endDate", out var finish) && finish > start &&
                    finish - start <= TimeSpan.FromHours(8) && finish - start != TimeSpan.FromHours(1) ? finish : null;
                if (Session(source, title, venue, "/events/" + slug, start, "Destination Toronto",
                    tour ? "Sports tour" : "Live music", min, end) is { } item) yield return item;
            }
        }
        if (!found) throw new InvalidDataException("Missing Toronto calendar data.");
    }
}
