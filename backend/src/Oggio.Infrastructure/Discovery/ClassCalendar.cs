using System.Globalization;
using System.Text.RegularExpressions;
using AngleSharp.Dom;
using Oggio.Application.Discovery;
using Oggio.Domain;
using static Oggio.Infrastructure.Discovery.Attendance;

namespace Oggio.Infrastructure.Discovery;

// Squarespace event lists mix past events, adult sessions and children's
// workshops. Only follow a dated upcoming title, never a checkout or export.
public sealed partial class ClassCalendar(Catalog catalog, TimeProvider? clock = null) : ISeriesCalendar
{
    public string Format => "local-classes";
    private static readonly CultureInfo English = CultureInfo.InvariantCulture;
    private readonly InterestMatcher activities = new(catalog.ActivityKeywords.Keys,
        catalog.ActivityKeywords, includeName: false);

    private sealed record Appointment(DateOnly Day, DateTimeOffset Start, DateTimeOffset End);
    private sealed record Admission(int Minimum, int Maximum, decimal Amount);
    private sealed record ClassLink(Uri Page, Appointment When, string VenueKey, Admission Ticket)
        : CalendarLink(Page, When.Day, false)
    {
        [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
        public string[]? Topics { get; init; }
    }

    public IEnumerable<Listing> Parse(Source source, string content) =>
        throw new InvalidDataException("Workshop details require an upcoming calendar card.");

    private static Appointment? ReadTime(IElement row, string zone)
    {
        if (row.QuerySelectorAll("time.event-date") is not [var label] ||
            row.QuerySelectorAll("time.event-time-localized-start") is not [var start] ||
            row.QuerySelectorAll("time.event-time-localized-end") is not [var end] ||
            !DateOnly.TryParseExact(WordsIn(label), "dddd, MMMM d, yyyy", English, DateTimeStyles.None, out var date))
            return null;
        var day = date.ToString("yyyy-MM-dd", English);
        DateTimeOffset? Time(IElement clock) => clock.GetAttribute("datetime") == day &&
            TimeOnly.TryParseExact(WordsIn(clock), "h:mm tt", English, DateTimeStyles.None, out var t)
            ? Facts.ParseDate(day + "T" + t.ToString("HH:mm", English), zone) : null;
        return label.GetAttribute("datetime") == day &&
            Time(start) is { } from && Time(end) is { } until && until > from
            ? new(date, from, until) : null;
    }

    [GeneratedRegex(@"\bages?\s*:?\s*(\d{1,2})\s*[-–]\s*(\d{1,2})\b",
        RegexOptions.CultureInvariant | RegexOptions.IgnoreCase)]
    private static partial Regex Range();

    [GeneratedRegex(@"\$([1-9]\d{0,3}(?:\.\d{2})?)(?!\d|[.,]\d)(\s*(?:/|per )\s*child\b)?",
        RegexOptions.CultureInvariant | RegexOptions.IgnoreCase)]
    private static partial Regex Cost();

    [GeneratedRegex(@"\b(?:adult[s]? only|sold[ -]?out|wait[ -]?list|rescheduled|no children|additional (?:fee|charge)|" +
        @"per adult|per family|per person|months? old|registration required by|USD)\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Restrictions();

    private static Admission? Ticket(string text)
    {
        if (text.Length > 8000 || Unavailable(text) || Restrictions().IsMatch(text) ||
            Range().Matches(text) is not [var ages] || AgeLimited(text.Remove(ages.Index, ages.Length)) ||
            !int.TryParse(ages.Groups[1].Value, out var low) ||
            !int.TryParse(ages.Groups[2].Value, out var high) || high < low || high > 17) return null;
        var prices = Cost().Matches(text);
        if (prices.Count != text.Count(c => c == '$') || prices.Where(m => m.Groups[2].Success).ToArray() is not [var ticket] ||
            !decimal.TryParse(ticket.Groups[1].Value, NumberStyles.AllowDecimalPoint, English, out var amount) ||
            prices.Any(m => !decimal.TryParse(m.Groups[1].Value, NumberStyles.AllowDecimalPoint, English, out var other) ||
                other != amount)) return null;
        return new(low, high, amount);
    }

    [GeneratedRegex(@"[^\p{L}\p{N}]+")]
    private static partial Regex Separator();

    private static bool Visible(IElement row) => row.Closest("[hidden], [aria-hidden=true], template, del") == null &&
        row.QuerySelector("del, s, strike") == null && !UnavailableIn(row);

    public CalendarOverview Index(Source source, string content, DateOnly first)
    {
        if (source.DetailPath == null || source.Series is not { } rules)
            throw new InvalidDataException("Missing workshop index scope.");
        if (rules.FeaturedClasses) return Featured(source, content, first);
        using var page = CalendarIndex.Canonical(content, source.Url, allowEmptyBase: true);
        if (page.QuerySelectorAll(".eventlist--upcoming") is not [var list])
            throw new InvalidDataException("Missing upcoming workshops.");
        if (list.ChildElementCount == 0 && string.IsNullOrWhiteSpace(list.TextContent))
            return new([], []) { ConfirmedEmpty = true };
        var dated = false;
        var cards = new List<(ClassLink Link, int Rank)>();
        var blocked = new HashSet<Uri>();
        foreach (var (url, _, anchor) in CalendarIndex.Links(page, source.Url, source.Url, source.DetailPath))
        {
            if (url.Query.Length != 0 || !anchor.ClassList.Contains("eventlist-title-link") ||
                anchor.Closest("article.eventlist-event--upcoming") is not { } card || card.ParentElement != list) continue;
            if (ReadTime(card, source.Zone) is not { } when)
            {
                blocked.Add(url);
                continue;
            }
            dated = true;
            var title = WordsIn(anchor);
            var words = Separator().Split(title);
            var rank = Array.FindIndex(rules.Priority, tag => words.Contains(tag, StringComparer.OrdinalIgnoreCase));
            if (when.Day.DayNumber - first.DayNumber is < 0 or >= 30 || rank < 0 ||
                title.Length is < 1 or > 240 || !Visible(card) || AgeLimited(title) ||
                card.QuerySelectorAll(".eventlist-meta-address") is not [var place] ||
                card.QuerySelectorAll(".eventlist-excerpt") is not [var summary] ||
                Ticket(WordsIn(card)) is not { } ticket)
            {
                blocked.Add(url);
                continue;
            }
            var key = WordsIn(place).Split(" (map)", 2)[0];
            if (WordsIn(place) != key && WordsIn(place) != key + " (map)" ||
                !source.Venues.TryGetValue(key, out var venue) || venue.Street == null ||
                !InPerson(title, key) || !Summary(WordsIn(summary), when, key, venue.Street, source.Zone))
            {
                blocked.Add(url);
                continue;
            }
            cards.Add((new ClassLink(url, when, key, ticket)
                { Slot = new(title, when.Start, when.End, venue.Name ?? key, false) }, rank));
        }
        if (!dated) throw new InvalidDataException("Missing dated workshop cards.");
        var links = cards.Where(c => !blocked.Contains(c.Link.Url)).GroupBy(c => c.Link.Url)
            .Where(g => g.Count() == 1).Select(g => g.Single())
            .OrderBy(c => c.Link.When.Day.DayNumber - first.DayNumber >= 14)
            .ThenBy(c => c.Rank).ThenBy(c => c.Link.When.Start).Select(c => c.Link);
        return new([], [.. links]) { ConfirmedEmpty = true };
    }
}
