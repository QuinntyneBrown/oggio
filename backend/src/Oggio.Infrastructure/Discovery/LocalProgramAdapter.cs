using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;
using AngleSharp.Dom;
using AngleSharp.Html.Parser;
using Oggio.Application.Discovery;
using Oggio.Domain;

namespace Oggio.Infrastructure.Discovery;

// Reviewed programmes for personal local use. Never infer daily openings from a season.
public sealed partial class LocalProgramAdapter(Catalog? catalog = null) : ICardCalendar, IClosureReader
{
    private readonly InterestMatcher? activities = catalog == null ? null :
        new(catalog.ActivityKeywords.Keys, catalog.ActivityKeywords, includeName: false);
    private readonly InterestMatcher? genres = catalog == null ? null :
        new(catalog.Interests, catalog.Keywords);
    public string Format => "local-program";
    private static readonly CultureInfo Culture = CultureInfo.InvariantCulture;

    private static string Text(IElement? element) =>
        string.Join(' ', (element?.TextContent ?? "").Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));

    public IEnumerable<Listing> Parse(Source source, string content) => Detail(source, content).Listings;

    public CalendarDetail Detail(Source source, string content)
    {
        if (!content.Contains("</html>", StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException("Incomplete programme page.");
        using var page = new HtmlParser().ParseDocument(content);
        if (SchemaAdapter.NoIndex(page)) return new([]);

        if (source.DayCards != null) throw new InvalidDataException("This programme requires a dated calendar card.");
        if (source.EventMenu != null) return new(Announcement(source, page).ToArray());
        if (source.DetailPath != null && page.QuerySelector("section.event-hero") != null)
            return new(ProgrammePage(source, page).ToArray());
        if (source.DetailPath == null && page.QuerySelector(CalendarTemplate.Panel) != null)
            return new(CalendarTemplate.Sessions(source, page).ToArray());
        if (source.DetailPath == null && page.QuerySelectorAll("main section h2")
            .Any(h => SeasonYear().IsMatch(Attendance.WordsIn(h)))) return new(Performances(source, page).ToArray());

        if (source.Url.Host == "www.mississauga.ca")
            return WithAudienceCheck(source, page, City(source, page).ToArray());

        return new(source.Url.Host switch
        {
            "ca.tickets.secondcity.com" => Shows(source, page).ToArray(),
            "www.thechristmasstory.ca" => Pageant(source, page).ToArray(),
            "www.rbg.ca" when page.QuerySelectorAll("h2").Any(h =>
                Text(h).EndsWith(" Operational Dates", StringComparison.Ordinal)) => Gardens(source, page).ToArray(),
            "downeysfarm.com" when page.Body!.TextContent.Contains("Santa Dates", StringComparison.Ordinal) =>
                Farm(source, page).ToArray(),
            "www.rbg.ca" or "downeysfarm.com" => LocalSchemaAdapter.Events(source, page).ToArray(),
            _ => throw new InvalidDataException("Unknown programme publisher.")
        });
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
                yield return item with
                {
                    Provider = "The Second City", Category = "Theatre", Audience = "Family",
                    TicketQuote = row.Field("currency") == "CAD" &&
                        row.TryGetProperty("startingPrice", out var amount) && amount.ValueKind == JsonValueKind.Number &&
                        amount.TryGetDecimal(out var low) && low is > 0 and < 100000 && low == decimal.Round(low, 2)
                        ? new(low, null, null) : null
                };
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

    // The main description applies to the whole run. An independently
    // dated section (including its nested biographies) does not.
    [GeneratedRegex(@"\b(?:\d{4}-\d{2}-\d{2}|(?:Jan(?:uary)?|Feb(?:ruary)?|Mar(?:ch)?|Apr(?:il)?|May|June?|July?|" +
        @"Aug(?:ust)?|Sep(?:t(?:ember)?)?|Oct(?:ober)?|Nov(?:ember)?|Dec(?:ember)?)\.? +(?:0?[1-9]|[12][0-9]|3[01])(?:st|nd|rd|th)?)\b",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex CalendarDate();

    private static IEnumerable<string> SharedActivities(IDocument page)
    {
        static bool Dated(IElement section) =>
            section.LocalName == "time" || section.QuerySelector("time[datetime]") != null ||
            CalendarDate().IsMatch(Text(section));

        foreach (var body in page.QuerySelectorAll(".event-content"))
        {
            var excluded = 7;
            foreach (var node in body.Children)
            {
                if (node.LocalName is "h1" or "h2" or "h3" or "h4" or "h5" or "h6")
                {
                    var depth = node.LocalName[1] - '0';
                    if (depth > excluded) continue;
                    excluded = Dated(node) || node.NextElementSibling is { LocalName: "p" or "time" } first &&
                        Dated(first) ? depth : 7;
                    continue;
                }
                if (excluded < 7) continue;
                if (node.LocalName == "p" && !Dated(node)) yield return Text(node);
                if (node.LocalName == "ul")
                    foreach (var point in node.Children.Where(e => e.LocalName == "li" && !Dated(e)))
                        yield return Text(point);
            }
        }
    }

    private IEnumerable<Listing> City(Source source, IDocument page)
    {
        if (source.Guide is { Approved: true, VenueCalendar: { } policy } &&
            source.Url.AbsolutePath.StartsWith(policy.DetailPath, StringComparison.Ordinal))
        {
            if (VenueProgramme(source, policy, page) is { } result) yield return result;
            yield break;
        }
        var title = Text(page.QuerySelector("h1.event-title"));
        var venue = Text(page.QuerySelector("[aria-label='Event location'] a"));
        if (title.Length == 0) throw new InvalidDataException("Missing event title.");
        if (!source.Venues.ContainsKey(venue) || Attendance.Unavailable(title) || Attendance.AdultOnly(title)) yield break;
        var agePanels = page.QuerySelectorAll("[aria-label='Event age groups']");
        var audience = agePanels is [var panel] && panel.QuerySelectorAll(".small") is [var group]
            ? Text(group) : "";
        var recurring = page.QuerySelector(".recurring-events-schedule") != null;
        if (agePanels.Length > 0 && audience is not ("Family" or "All Ages" or "All ages")) yield break;
        var family = recurring ? SupervisedDropIn(page, title, venue) : null;
        if (family != null)
            audience = family.NoAdvanceRegistration
                ? "Family · adult supervision required · no advance registration"
                : "Family · adult supervision required";
        else if (agePanels.Length == 0) yield break;
        var tags = Text(page.QuerySelector("[aria-label='Event categories'] .small")).Split(',', StringSplitOptions.TrimEntries);
        var (free, donation, quote) = TicketPrices.Visible(page);
        if (agePanels.Length == 0 && family != null && page.QuerySelector(".price,.price-free") == null) free = family.Free;
        var descriptions = recurring ? SharedActivities(page) :
            page.QuerySelectorAll(".event-content > p, .event-content > ul > li").Select(Text);
        var topics = activities?.InFields(tags.Concat(descriptions)) ?? [];
        var performance = tags.Contains("Music") && !tags.Contains("Exhibitions") && !recurring;
        Listing Label(Listing item) => item with
        {
            Provider = "City of Mississauga",
            Category = string.Join(", ", topics.Prepend(item.Category ?? (performance ? "Live music" : "Arts and culture")).Distinct()),
            Audience = audience, Tags = [.. item.Tags, .. tags],
            DonationRequested = donation, TicketQuote = item.Price == null ? quote : null
        };
        if (!recurring)
        {
            // A one-off performance has a single published time pair in JSON-LD.
            foreach (var item in SchemaAdapter.Events(source, page))
            {
                if (item.Title != title || item.Venue != venue || item.MinAge != 0 || item.MaxAge != 120 ||
                    !source.AcceptsLocation(venue, item.Latitude, item.Longitude) ||
                    new Uri(item.Url).GetLeftPart(UriPartial.Path) != source.Url.GetLeftPart(UriPartial.Path)) continue;
                var price = free && item.Price > 0 || !free && item.Price == 0 && page.QuerySelector(".price,.price-free") != null
                    ? null : free ? 0 : item.Price;
                yield return Label(item with { Price = price, Url = source.Url.AbsoluteUri });
            }
            yield break;
        }
        foreach (var item in RecurringSessions(source, page, title, venue, free, family != null))
            yield return Label(item);
    }

    private static IEnumerable<Listing> RecurringSessions(Source source, IDocument page,
        string title, string venue, bool free, bool confirmStart)
    {
        foreach (var row in page.QuerySelectorAll(".recurring-events-schedule > li"))
        {
            const string hidden = "[hidden],[aria-hidden=true],template,del,s,strike";
            if (row.Closest(hidden) != null || row.QuerySelector(hidden) != null ||
                row.QuerySelectorAll("a, .font-weight-bold") is not [var date] ||
                row.QuerySelectorAll(".event-time") is not [var interval]) continue;
            var time = Text(interval).Replace(".", "").Split(" to ");
            if (Attendance.UnavailableIn(row) || time.Length != 2 ||
                !DateOnly.TryParseExact(Text(date), "dddd MMMM d, yyyy", Culture, DateTimeStyles.None, out var day)) continue;
            var url = date.GetAttribute("href") ?? source.Url.AbsoluteUri;
            if (!Uri.TryCreate(source.Url, url, out var link) || link.GetLeftPart(UriPartial.Path) != source.Url.GetLeftPart(UriPartial.Path))
                continue;
            if (Session(source, title, venue, day, time[0], time[1], link.AbsoluteUri, free ? 0 : null) is { } item &&
                (!confirmStart || CalendarIndex.SessionStart(link, source.Zone) == item.Start))
                yield return item;
        }
    }

    private static Listing? Session(Source source, string title, string venue, DateOnly day, string from, string until,
        string? url = null, decimal? price = null)
    {
        DateTimeOffset? At(string time) =>
            TimeOnly.TryParseExact(time.Replace(" ", ""), ["htt", "h:mmtt"], Culture, DateTimeStyles.None, out var clock)
                ? Facts.ParseDate(day.ToDateTime(clock).ToString("s", Culture), source.Zone) : null;
        if (Attendance.Unavailable(title) || Attendance.AdultOnly(title)) return null;
        return Facts.Make(source, title, venue, url, At(from), At(until), price: price);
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
                    yield return item with { Audience = "Family", Provider = venue, Category = "Farm animals" };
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
                    yield return item with { Audience = "Family", Provider = "Royal Botanical Gardens", Category = "Nature walk" };
            }
        }
    }
}
