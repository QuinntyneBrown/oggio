using System.Globalization;
using System.Net;
using System.Text.Json.Nodes;
using AngleSharp.Dom;
using Oggio.Application.Discovery;
using Oggio.Domain;
using static Oggio.Infrastructure.Discovery.Attendance;

namespace Oggio.Infrastructure.Discovery;

// The Events Calendar publishes month cells and a structured index. Use
// both to select public, timed, single-day events before reading details.
public sealed partial class MonthCalendar(Catalog catalog) : ISeriesCalendar, ICombinedCalendar, IAppointmentCalendar
{
    public string Format => "local-month";
    private static readonly CultureInfo English = CultureInfo.InvariantCulture;
    private readonly InterestMatcher topics = new(catalog.ActivityKeywords.Keys,
        catalog.ActivityKeywords, includeName: false);

    private sealed record Event(string Title, string Venue, string Street, string City, double Lat, double Lon,
        DateTimeOffset Start, DateTimeOffset End, decimal? Price, int Low, int High);

    private sealed record Card(Uri Page, DateOnly Date, Event Summary, string[] Categories, bool CheckClasses)
        : CalendarLink(Page, Date, false)
    {
        public bool ConfirmedHours { get; init; }
        // The parent hours do not verify individual class times or fees.
        public override bool PublishesSchedule() => !CheckClasses && base.PublishesSchedule();

        public override bool Matches(Listing item) => base.Matches(item) ||
            CheckClasses && item.Price == null && item.TicketQuote is { Minimum: > 0, Extras: "per child" } &&
            item.ChildRequired && item.MaxAge < 18 && !item.UnknownEnd && item.Venue == Slot?.Venue &&
            item.Start >= Summary.Start && item.End <= Summary.End && item.Start < item.End;
    }

    public IEnumerable<Listing> Parse(Source source, string content) =>
        throw new InvalidDataException("An individual event requires a matching month cell.");

    private static DateTimeOffset? Time(JsonNode? value, string zone) =>
        value is JsonValue field && field.TryGetValue<string>(out var stamp) &&
        stamp.Length is >= 22 and <= 48 && stamp[^6] is '+' or '-' &&
        Facts.ParseDate(stamp, zone) is { } at && at.Second == 0 && at.Ticks % TimeSpan.TicksPerMinute == 0 &&
        at.EqualsExact(TimeZoneInfo.ConvertTimeBySystemTimeZoneId(at, zone)) ? at : null;

    private static bool Coordinate(JsonNode? value, out double number) =>
        double.TryParse(value?.ToString(), NumberStyles.Float, English, out number) && double.IsFinite(number);

    private static string? Field(JsonNode? node) => node is JsonValue field &&
        field.TryGetValue<string>(out var value) ? WebUtility.HtmlDecode(value).Trim() : null;

    private static Event? Confirm(Source source, Uri page, SchemaAdapter.ScheduledEvent entry)
    {
        var data = entry.Data;
        var title = WebUtility.HtmlDecode(entry.Name).Trim();
        if (Field(data["url"]) != page.AbsoluteUri || title.Length is < 1 or > 240 || Unavailable(title) ||
            Field(data["eventAttendanceMode"]) != "https://schema.org/OfflineEventAttendanceMode" ||
            Field(data["eventStatus"]) != "https://schema.org/EventScheduled" ||
            Time(data["startDate"], source.Zone) is not { } start ||
            Time(data["endDate"], source.Zone) is not { } end || start >= end || start.Date != end.Date ||
            data["offers"] is not JsonObject offer || Field(offer["@type"]) != "Offer" ||
            Field(offer["priceCurrency"]) != "CAD" || entry.Price < 0 || Field(offer["url"]) != page.AbsoluteUri ||
            Field(offer["availability"]) is not ("inStock" or "InStock" or "https://schema.org/InStock") ||
            Field(entry.Location["@type"]) != "Place" ||
            Field(entry.Location["name"]) is not { Length: > 0 and <= 240 } venue ||
            entry.Location["address"] is not JsonObject address ||
            Field(address["streetAddress"]) is not { Length: > 0 and <= 160 } street || !street.Any(char.IsAsciiDigit) ||
            Field(address["addressLocality"]) is not { Length: > 0 and <= 80 } city ||
            entry.Location["geo"] is not JsonObject geo || !Coordinate(geo["latitude"], out var latitude) ||
            !Coordinate(geo["longitude"], out var longitude) || !source.AcceptsLocation(venue, latitude, longitude) ||
            entry.MinAge is < 0 or >= 18 || entry.MaxAge > 120 || entry.MinAge > entry.MaxAge ||
            !InPerson(title, venue)) return null;
        if (entry.Price == null && (source.Series?.Appointments is not { Approved: true } board ||
            board.Venue != venue || board.Street != street || board.City != city || data["isAccessibleForFree"] != null ||
            !string.Equals(Field(offer["price"]), "included in admission", StringComparison.OrdinalIgnoreCase))) return null;
        return new(title, venue, street, city, latitude, longitude, start, end, entry.Price, entry.MinAge, entry.MaxAge);
    }

    private static bool Clock(IElement field, DateTimeOffset expected) =>
        field.GetAttribute("datetime") == expected.ToString("HH:mm", English) &&
        TimeOnly.TryParseExact(WordsIn(field), "h:mm tt", English, DateTimeStyles.None, out var t) &&
        t.ToTimeSpan() == expected.TimeOfDay;

    private static string[] Categories(IElement article)
    {
        const string prefix = "tribe_events_cat-";
        return [.. article.ClassList.Where(c => c.StartsWith(prefix, StringComparison.Ordinal))
            .Select(c => c[prefix.Length..]).Where(c => c.Length is > 0 and <= 64 &&
                c.All(x => char.IsAsciiLetterOrDigit(x) || x == '-')).Distinct().Order(StringComparer.Ordinal)];
    }

    public CalendarOverview Index(Source source, string content, DateOnly first)
    {
        if (source.DetailPath == null || source.Series is not { } rules)
            throw new InvalidDataException("Missing month calendar scope.");
        using var doc = CalendarIndex.Canonical(content, new(source.Url, source.DetailPath));
        if (doc.QuerySelectorAll("time.tribe-events-c-top-bar__datepicker-time") is not [var month] ||
            month.GetAttribute("datetime") != first.ToString("yyyy-MM", English) ||
            month.QuerySelectorAll(".tribe-events-c-top-bar__datepicker-desktop") is not [var caption] ||
            WordsIn(caption) != first.ToString("MMMM yyyy", English))
            throw new InvalidDataException("Incorrect calendar month.");

        // A heading can survive a failed page load. Only accept an empty
        // result when every day in the requested month was published.
        if (doc.QuerySelectorAll("table.tribe-events-calendar-month") is not [var grid])
            throw new InvalidDataException("Missing monthly calendar grid.");
        var cells = grid.QuerySelectorAll("[id^=tribe-events-calendar-day-]").Select(c => c.Id).ToHashSet();
        var beginning = first.AddDays(1 - first.Day);
        for (var date = beginning; date.Month == beginning.Month; date = date.AddDays(1))
            if (!cells.Contains("tribe-events-calendar-day-" + date.ToString("yyyy-MM-dd", English)))
                throw new InvalidDataException("Incomplete monthly calendar grid.");
        var events = SchemaAdapter.Scheduled(doc).ToLookup(e => Field(e.Data["url"]), StringComparer.Ordinal);
        if (events.Count == 0 && grid.QuerySelector("article.tribe-events-calendar-month__calendar-event") != null)
            throw new InvalidDataException("Missing structured monthly calendar.");
        var cards = new List<(int Rank, Card Link)>();
        var seen = new HashSet<string>();
        var duplicates = new HashSet<string>();
        var appointments = rules.Appointments?.Approved == true;
        foreach (var (url, slug, anchor) in CalendarIndex.Links(doc, source.Url, source.Url, source.DetailPath, appointments))
        {
            if (url.Query.Length != 0 || !anchor.ClassList.Contains("tribe-events-calendar-month__calendar-event-title-link") ||
                anchor.Closest("article.tribe-events-calendar-month__calendar-event.status-publish") is not { } row ||
                !grid.Contains(row)) continue;
            if (!seen.Add(url.AbsolutePath)) { duplicates.Add(url.AbsolutePath); continue; }
            var tags = Categories(row);
            var rank = Array.FindIndex(rules.Priority, tag => tags.Contains(tag, StringComparer.OrdinalIgnoreCase));
            if (rank < 0 || anchor.GetAttribute("rel") != "bookmark" ||
                anchor.Closest("[hidden], [aria-hidden=true], template, del") != null || UnavailableIn(row) ||
                events[url.AbsoluteUri].ToArray() is not [var entry] || Confirm(source, url, entry) is not { } e ||
                e.Start.Month != first.Month || e.Start.Year != first.Year || WordsIn(anchor) != e.Title ||
                row.Closest("[id^=tribe-events-calendar-day-]")?.Id !=
                    "tribe-events-calendar-day-" + e.Start.ToString("yyyy-MM-dd", English) ||
                row.QuerySelectorAll(".tribe-events-calendar-month__calendar-event-datetime time") is not [var begins, var ends] ||
                !Clock(begins, e.Start) || !Clock(ends, e.End) || tags.Contains("free") && e.Price != 0) continue;
            var day = DateOnly.FromDateTime(e.Start.Date);
            if (day.DayNumber - first.DayNumber is < 0 or >= 30) continue;
            var dated = appointments && AppointmentBoard.Occurrence(slug, out var occurrence) && occurrence == day;
            if (e.Price == null ? !dated || !row.ClassList.Contains("tribe-recurring-event") || !tags.Contains("kids")
                : slug.Contains('/')) continue;
            var classes = e.Price == 0 && rules.Companion?.Approved == true && tags.Contains("kids");
            cards.Add((rank, new Card(url, day, e, tags, classes)
            {
                Slot = new(e.Title, e.Start, e.End, source.Venues.GetValueOrDefault(e.Venue)?.Name ?? e.Venue, e.Price == 0)
            }));
        }
        var selected = cards.Where(c => !duplicates.Contains(c.Link.Url.AbsolutePath))
            .OrderBy(c => c.Link.Date.DayNumber - first.DayNumber >= 14)
            .ThenBy(c => c.Rank).ThenBy(c => c.Link.Summary.Start).Select(c => c.Link);
        var next = new Uri(source.Url, source.DetailPath + "month/" + first.AddMonths(1).ToString("yyyy-MM", English) + "/");
        return new([], [.. selected])
        {
            ConfirmedEmpty = true,
            NextMonth = doc.QuerySelectorAll("a.tribe-events-c-top-bar__nav-link--next[rel=next]") is [var link] &&
                link.GetAttribute("href") == next.AbsoluteUri ? next : null
        };
    }
}
