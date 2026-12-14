using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;
using AngleSharp.Dom;
using AngleSharp.Html.Parser;
using Oggio.Application.Discovery;
using Oggio.Domain;

namespace Oggio.Infrastructure.Discovery;

// Reviewed, single-venue programmes for personal local use. Only read the schedule
// on the registered page. Never follow links or infer daily openings from a season.
public sealed class LocalProgramAdapter : IEventAdapter
{
    public string Format => "local-program";
    private static readonly CultureInfo Culture = CultureInfo.InvariantCulture;

    private static string Text(IElement? element) =>
        string.Join(' ', (element?.TextContent ?? "").Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));

    public IEnumerable<Listing> Parse(Source source, string content)
    {
        if (!content.Contains("</html>", StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException("Incomplete programme page.");
        using var page = new HtmlParser().ParseDocument(content);
        if (SchemaAdapter.NoIndex(page)) return [];

        return source.Url.Host switch
        {
            "oakvilledigest.ca" => Digest(source, page).ToArray(),
            "ca.tickets.secondcity.com" => Shows(source, page).ToArray(),
            "www.thechristmasstory.ca" => Pageant(source, page).ToArray(),
            "www.mississauga.ca" => Museum(source, page).ToArray(),
            "www.rbg.ca" => Gardens(source, page).ToArray(),
            "downeysfarm.com" => Farm(source, page).ToArray(),
            _ => throw new InvalidDataException("Unknown programme publisher.")
        };
    }

    private static IEnumerable<Listing> Digest(Source source, IDocument page)
    {
        var audience = Text(page.QuerySelector(".event-description"));
        if (!Attendance.AllAges(audience) || Attendance.AdultOnly(audience) || Attendance.Unavailable(audience)) yield break;
        foreach (var item in SchemaAdapter.Events(source, page))
        {
            if (item.Url != source.Url.AbsoluteUri || !source.Venues.ContainsKey(item.Venue) ||
                item.MinAge != 0 || item.MaxAge != 120) continue;
            yield return item with
            {
                Provider = "The Oakville Digest", Audience = "All ages",
                Category = audience.Contains("live music", StringComparison.OrdinalIgnoreCase) ? "Live music" : item.Category
            };
        }
    }

    private static IEnumerable<Listing> Shows(Source source, IDocument page)
    {
        using var data = JsonDocument.Parse(page.QuerySelector("script#__NEXT_DATA__")?.TextContent ?? "");
        var events = data.RootElement.GetProperty("props").GetProperty("pageProps").GetProperty("sellerPage").GetProperty("events");
        foreach (var row in events.EnumerateArray())
        {
            var name = row.Field("name");
            var slug = row.Field("url");
            if (name == null || Attendance.Unavailable(name) || Attendance.AdultOnly(name) ||
                row.Field("locationCity") != "Toronto" || row.Field("locationCountry") != "CA" ||
                row.Field("eventType") != "SINGLE" || row.Field("saleStatus") != "onSale" ||
                !row.TryGetProperty("attributes", out var attributes) || attributes.Field("show_type") != "Kids" ||
                row.Field("showStartDate") != "True" || row.Field("showStartTime") != "True" ||
                slug is not { Length: > 0 } || !slug.All(c => char.IsAsciiLetterOrDigit(c) || c == '-') ||
                !row.Instant("start", out var at)) continue;
            // Tickets display minute precision. Internal timestamps include stray seconds
            // and a hidden administrative end time that isn't promised to the audience.
            var start = at.AddTicks(-(at.Ticks % TimeSpan.TicksPerMinute));
            if (Facts.Make(source, name, row.Field("locationName"), "/event/" + slug, start,
                Facts.NextMidnight(start, source.Zone), unknownEnd: true) is { } item)
                yield return item with { Provider = "The Second City", Category = "Theatre", Audience = "Family" };
        }
    }

    private static IEnumerable<Listing> Pageant(Source source, IDocument page)
    {
        var title = page.Title?.Split('|').Last().Trim();
        var venue = source.Venues.Keys.Single();
        if (title == null || !page.QuerySelectorAll("h6").Any(h => Text(h) == venue))
            throw new InvalidDataException("Missing pageant venue.");
        if (Attendance.Unavailable(title) || Attendance.AdultOnly(title)) yield break;
        var description = page.QuerySelector("meta[property='og:description']")?.GetAttribute("content") ?? "";
        if (!description.Contains("Children", StringComparison.OrdinalIgnoreCase) || Attendance.AdultOnly(description) ||
            Attendance.Unavailable(description)) yield break;
        var links = page.QuerySelectorAll("a[href^='https://www.canadahelps.org/en/charities/HolyTrinityTO/events/']");
        foreach (var link in links)
        {
            var url = link.GetAttribute("href")!;
            var year = Regex.Match(url, @"-(\d{4})-").Groups[1].Value;
            if (Attendance.Unavailable(Text(link.Closest("li") ?? link)) ||
                !DateTime.TryParseExact(Text(link) + " " + year, "dddd, MMMM d @ h:mm tt yyyy",
                    Culture, DateTimeStyles.None, out var local) ||
                Facts.ParseDate(local.ToString("s", Culture), source.Zone) is not { } start) continue;
            var timed = description.Contains("an hour and 15 minutes", StringComparison.OrdinalIgnoreCase);
            if (Facts.Make(source, title, venue, url, start, timed ? start.AddMinutes(75) : Facts.NextMidnight(start, source.Zone),
                unknownEnd: !timed) is { } item)
                yield return item with { Provider = title, Category = "Theatre", Audience = "Family" };
        }
    }

    private static IEnumerable<Listing> Museum(Source source, IDocument page)
    {
        var title = Text(page.QuerySelector("h1.event-title"));
        var venue = Text(page.QuerySelector("[aria-label='Event location'] a"));
        if (!source.Venues.ContainsKey(venue) || page.QuerySelector(".recurring-events-schedule") == null)
            throw new InvalidDataException("Missing museum schedule.");
        if (Attendance.Unavailable(title) || Attendance.AdultOnly(title) ||
            Text(page.QuerySelector("[aria-label='Event age groups'] .small")) != "Family") yield break;
        var free = Text(page.QuerySelector(".price-free")) == "Free";
        foreach (var row in page.QuerySelectorAll(".recurring-events-schedule > li"))
        {
            var date = row.QuerySelector("a, .font-weight-bold");
            var time = Text(row.QuerySelector(".event-time")).Replace(".", "").Split(" to ");
            if (Attendance.Unavailable(Text(row)) || time.Length != 2 ||
                !DateOnly.TryParseExact(Text(date), "dddd MMMM d, yyyy", Culture, DateTimeStyles.None, out var day)) continue;
            var url = date?.GetAttribute("href") ?? source.Url.AbsoluteUri;
            if (!Uri.TryCreate(source.Url, url, out var link) || link.GetLeftPart(UriPartial.Path) != source.Url.GetLeftPart(UriPartial.Path))
                continue;
            if (Session(source, title, venue, day, time[0], time[1], link.AbsoluteUri, free ? 0 : null) is { } item)
                yield return item with { Provider = "City of Mississauga", Category = "Arts and culture" };
        }
    }

    private static Listing? Session(Source source, string title, string venue, DateOnly day, string from, string until,
        string? url = null, decimal? price = null)
    {
        DateTimeOffset? At(string time) =>
            TimeOnly.TryParseExact(time.Replace(" ", ""), ["htt", "h:mmtt"], Culture, DateTimeStyles.None, out var clock)
                ? Facts.ParseDate(day.ToDateTime(clock).ToString("s", Culture), source.Zone) : null;
        if (Attendance.Unavailable(title) || Attendance.AdultOnly(title)) return null;
        return Facts.Make(source, title, venue, url, At(from), At(until), price: price) is { } item
            ? item with { Audience = "Family" } : null;
    }

    private static IEnumerable<Listing> Farm(Source source, IDocument page)
    {
        var venue = page.QuerySelector("meta[property='og:site_name']")?.GetAttribute("content");
        var title = Text(page.QuerySelector("h1"));
        var banner = page.QuerySelectorAll("div.x_elementToProof").Select(Text)
            .Select(t => Regex.Match(t, @"\b(\d{4}) \| (\d{1,2}(?::\d{2})?[ap]m) [–-] (\d{1,2}(?::\d{2})?[ap]m)$"))
            .FirstOrDefault(m => m.Success);
        if (venue == null || banner == null) throw new InvalidDataException("Missing farm hours.");
        if (!page.Body!.TextContent.Contains("family-friendly", StringComparison.OrdinalIgnoreCase)) yield break;
        var year = banner.Groups[1].Value;
        var dates = page.QuerySelectorAll("div.x_elementToProof").SingleOrDefault(e => Text(e) == year + " Santa Dates");
        var rows = dates?.ParentElement?.ParentElement?.NextElementSibling?.QuerySelectorAll("p")
            ?? throw new InvalidDataException("Missing farm dates.");
        foreach (var row in rows)
        {
            var pair = Regex.Match(Text(row), @"^([A-Za-z]+) (\d{1,2}) & (\d{1,2})$");
            if (!pair.Success) continue;
            foreach (var number in new[] { pair.Groups[2], pair.Groups[3] })
            {
                if (DateOnly.TryParseExact($"{pair.Groups[1]} {number} {year}", "MMM d yyyy", Culture, DateTimeStyles.None, out var day)
                    && Session(source, title, venue, day, banner.Groups[2].Value, banner.Groups[3].Value) is { } item)
                    yield return item with { Provider = venue, Category = "Farm animals" };
            }
        }
    }

    private static IEnumerable<Listing> Gardens(Source source, IDocument page)
    {
        var title = Text(page.QuerySelector("h1"));
        var dates = page.QuerySelectorAll("h2").SingleOrDefault(h => Text(h).EndsWith(" Operational Dates", StringComparison.Ordinal));
        var venue = source.Venues.Keys.Single();
        var location = page.QuerySelectorAll("li").FirstOrDefault(li => Text(li).StartsWith($"Location: {venue} (", StringComparison.Ordinal));
        var hours = Regex.Match(Text(location?.NextElementSibling), @"^Time: (\d{1,2}:\d{2}) to (\d{1,2}(?::\d{2})?) p\.m\.");
        if (dates?.NextElementSibling is not { LocalName: "ul" } list || !hours.Success ||
            !int.TryParse(Text(dates).Split(' ')[0], out var year)) throw new InvalidDataException("Missing garden schedule.");
        if (!page.Body!.TextContent.Contains("Child (age", StringComparison.OrdinalIgnoreCase)) yield break;
        var closures = Text(list.NextElementSibling);
        if (!closures.StartsWith("This activity is NOT available:", StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException("Missing garden closures.");
        DateOnly WinterDate(string name, string number)
        {
            var calendarYear = name == "January" ? year + 1 : year;
            return DateOnly.TryParseExact($"{name} {number} {calendarYear}", "MMMM d yyyy", Culture, DateTimeStyles.None, out var date)
                ? date : throw new InvalidDataException("Unrecognised garden date.");
        }
        var excluded = new HashSet<DateOnly>();
        var month = "";
        foreach (var part in closures.Split(':', 2)[1].TrimEnd('.', ' ').Split(',', StringSplitOptions.TrimEntries))
        {
            var pieces = part.Split(' ');
            if (pieces.Length > 2) throw new InvalidDataException("Unrecognised garden closure.");
            if (pieces.Length == 2) month = pieces[0];
            excluded.Add(WinterDate(month, pieces[^1]));
        }
        foreach (var row in list.Children)
        {
            if (Attendance.Unavailable(Text(row))) continue;
            var range = Regex.Match(Text(row.QuerySelector("strong")), @"^([A-Za-z]+) (\d{1,2})(?:[–-]| to )(\d{1,2})$");
            var name = range.Groups[1].Value;
            var first = WinterDate(name, range.Groups[2].Value);
            var last = WinterDate(name, range.Groups[3].Value);
            if (last < first) throw new InvalidDataException("Invalid garden date range.");
            for (var day = first; day <= last; day = day.AddDays(1))
            {
                if (!excluded.Contains(day) &&
                    Session(source, title, venue, day, hours.Groups[1].Value + "pm", hours.Groups[2].Value + "pm") is { } item)
                    yield return item with { Provider = "Royal Botanical Gardens", Category = "Nature walk" };
            }
        }
    }
}
