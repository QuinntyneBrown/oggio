using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;
using AngleSharp.Dom;
using Oggio.Application.Discovery;
using Oggio.Domain;
using static Oggio.Infrastructure.Discovery.Attendance;

namespace Oggio.Infrastructure.Discovery;

// Modern Events Calendar embeds a whole timetable and Event records in
// one page. Supplement drop-in feeds with visits and month-limited groups.
// Never load the scripts, individual event pages or booking services.
public sealed partial class CentreCalendar(Catalog catalog) : IEventAdapter
{
    public string Format => "local-centre";
    private readonly InterestMatcher topics = new(catalog.Interests, catalog.Keywords);
    private readonly InterestMatcher activities = new(catalog.ActivityKeywords.Keys, catalog.ActivityKeywords, false);
    private static readonly CultureInfo English = CultureInfo.InvariantCulture;

    public IEnumerable<Listing> Parse(Source source, string content)
    {
        if (source.Programmes is not [{ Free: true } policy] || source.Venues.Count != 1)
            throw new InvalidDataException("Missing centre programme policy.");
        var (venue, place) = source.Venues.Single();
        // The CMS and its calendar extension may both emit the same
        // canonical link. Every supplied address must match the centre.
        using var page = CalendarIndex.Canonical(content, source.Url, allowRepeatedCanonical: true);
        if (page.QuerySelectorAll("h1") is not [var title] || WordsIn(title) != venue ||
            page.QuerySelectorAll(".mec-month-container") is not [var month] ||
            Month().Match(month.Id ?? "") is not { Success: true } date)
            throw new InvalidDataException("Unexpected centre timetable.");
        var structured = new List<(string Link, JsonElement Item)>();
        foreach (var script in page.QuerySelectorAll("script[type='application/ld+json']"))
        {
            using var data = JsonDocument.Parse(script.TextContent);
            var item = data.RootElement;
            if (item.Field("@type") != "Event" || item.Field("url") is not { } link) continue;
            structured.Add((link, item.Clone()));
        }
        var rows = month.QuerySelectorAll("article.mec-timetable-event");
        if (structured.Count == 0 || rows.Length == 0)
            throw new InvalidDataException("Missing centre calendar evidence.");

        var zone = TimeZoneInfo.FindSystemTimeZoneById(source.Zone);
        var events = structured.ToLookup(e => e.Link, e => e.Item, StringComparer.Ordinal);
        foreach (var (row, anchor, link, item, repeats) in Sessions(rows, events, date.Groups[1].Value))
        {
            if (!Uri.TryCreate(link, UriKind.Absolute, out var url) || url.AbsoluteUri != link ||
                !Facts.PublicLink(link) || url.IdnHost != source.Url.IdnHost ||
                !ActivityPath().IsMatch(url.PathAndQuery) || url.Fragment.Length != 0) continue;
            var name = WordsIn(anchor);
            if (name.Length is < 1 or > 240 || name != Clean(item.Field("name")) ||
                row.Closest("[hidden],[aria-hidden=true],template") != null ||
                row.QuerySelector("[hidden],[aria-hidden=true],del,s,strike") != null ||
                (anchor.GetAttribute("rel") ?? "").Contains("nofollow", StringComparison.OrdinalIgnoreCase) ||
                UnavailableIn(row) || row.QuerySelectorAll(".mec-timetable-event-location") is not [var location] ||
                WordsIn(location) != venue || !Confirmed(item, venue, place.Street!, link) ||
                !Schedule(row, date, item, zone, out var from, out var to)) continue;

            var description = Clean(item.Field("description"));
            var evidence = name + " " + description;
            if (description.Length is < 1 or > 2048 || Unavailable(evidence) || AgeLimited(evidence) ||
                !InPerson(name, venue) || !InPerson(description, venue) ||
                !Family().IsMatch(description)) continue;
            var months = InfantLimit(name, venue, description);
            if (months == null && !WholeGroup(name, venue, description, policy.MaxAge) &&
                (repeats || Limited().IsMatch(evidence))) continue;

            if (Facts.Make(source, name, venue, link, from, to, price: 0,
                min: policy.MinAge, max: months != null ? 0 : policy.MaxAge) is not { } listing) continue;
            string[] fields = [name, description];
            var tags = topics.InFields(fields).Concat(activities.InFields(fields)).Prepend(policy.Category).Distinct().ToArray();
            yield return listing with
            {
                Provider = venue, Category = string.Join(", ", tags), Tags = tags,
                ChildRequired = true, BirthToMonths = months, Audience = months != null
                    ? $"Birth to {months} months · {policy.Audience} · check age in months, space and registration"
                    : $"{policy.Audience} · check space and registration"
            };
        }
    }

    // A repeating event uses one URL for the whole series. Join by its
    // published local day first. Never expand a recurrence or infer a
    // missing time, and reject ambiguous days even if one clock matches.
    private static IEnumerable<(IElement Row, IElement Anchor, string Link, JsonElement Item, bool Repeats)> Sessions(
        IEnumerable<IElement> rows, ILookup<string, JsonElement> events, string calendar)
    {
        var cards = rows.Select(row => (Row: row, Links: row.QuerySelectorAll(".mec-timetable-event-title a[href]")))
            .Where(card => card.Links.Length == 1)
            .GroupBy(card => card.Links[0].GetAttribute("href")!);
        var prefix = $"mec_weekly_view_date_events{calendar}_";
        foreach (var group in cards)
        {
            var records = events[group.Key];
            if (records.Count() != group.Count()) continue;
            var byDay = records.ToLookup(item => item.Field("startDate") is { Length: >= 10 } start
                ? prefix + start[..10].Replace("-", "") : null);
            foreach (var day in group.GroupBy(c => c.Row.Closest(".mec-timetable-events-list")?.Id))
            {
                if (day.Key == null || day.Count() != 1 || byDay[day.Key].Count() != 1) continue;
                var (row, anchors) = day.Single();
                yield return (row, anchors[0], group.Key, byDay[day.Key].Single(), group.Count() > 1);
            }
        }
    }

    // Only a complete first year fits a whole-year profile. The age band
    // must immediately follow this activity's name, not a sibling activity.
    private static int? InfantLimit(string name, string venue, string description)
    {
        var match = Birth().Match(description);
        if (!match.Success || !int.TryParse(match.Groups[1].Value, CultureInfo.InvariantCulture, out var months) ||
            months is < 12 or >= 24 || description[..match.Index] != Subject(name, venue)) return null;
        var other = name + " " + description[(match.Index + match.Length)..];
        return Limited().IsMatch(InfantTerms().Replace(other, " ")) || OtherLimit().IsMatch(other) ? null : months;
    }

    private static string Subject(string name, string venue)
    {
        var at = name.LastIndexOf(" (", StringComparison.Ordinal);
        if (at < 1 || !name.EndsWith(')') || at + 3 >= name.Length) return name;
        var place = name[(at + 2)..^1];
        return venue == place || venue.StartsWith(place + " ", StringComparison.Ordinal) ? name[..at] : name;
    }

    // A repeated activity can carry its own explicit age range. Only
    // accept the entire reviewed programme band, with no other limits.
    private static bool WholeGroup(string name, string venue, string description, int maximum)
    {
        var match = BirthYears().Match(description);
        if (!match.Success || description[..match.Index] != Subject(name, venue) ||
            !int.TryParse(match.Groups[1].Value, CultureInfo.InvariantCulture, out var high) ||
            high != maximum) return false;
        var remaining = name + " " + description[(match.Index + match.Length)..];
        return !Limited().IsMatch(remaining) && !OtherLimit().IsMatch(remaining);
    }

    private static string Clean(string? text) =>
        string.Join(' ', (text ?? "").Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));

    private static bool Confirmed(JsonElement item, string venue, string street, string page) =>
        item.Field("@context") is "https://schema.org" or "http://schema.org" &&
        item.Field("eventStatus") == "https://schema.org/EventScheduled" &&
        item.Field("eventAttendanceMode") == "https://schema.org/OfflineEventAttendanceMode" &&
        item.TryGetProperty("location", out var location) && location.Field("@type") == "Place" &&
        Clean(location.Field("name")) == venue && Clean(location.Field("address")) == street &&
        item.TryGetProperty("offers", out var offer) && offer.Field("url") == page &&
        offer.Field("availability") == "https://schema.org/InStock" && offer.Field("price") is "0" or "0.00";

    private static bool Schedule(IElement row, Match month, JsonElement item, TimeZoneInfo zone,
        out DateTimeOffset start, out DateTimeOffset end)
    {
        start = end = default;
        if (row.QuerySelectorAll(".mec-timetable-event-time") is not [var time] ||
            WordsIn(time).Split(" - ") is not [var first, var last] ||
            !TimeOnly.TryParseExact(first, "h:mm tt", English, DateTimeStyles.None, out var a) ||
            !TimeOnly.TryParseExact(last, "h:mm tt", English, DateTimeStyles.None, out var b) || b <= a ||
            item.Field("startDate") is not { } scheduled || item.Field("endDate") is not { } finish ||
            !DateTimeOffset.TryParseExact(scheduled, "yyyy-MM-dd'T'HH:mm:sszzz", English, DateTimeStyles.None, out start) ||
            !DateTimeOffset.TryParseExact(finish, "yyyy-MM-dd'T'HH:mm:sszzz", English, DateTimeStyles.None, out end) ||
            start.Date != end.Date || start.Offset != end.Offset || zone.GetUtcOffset(start) != start.Offset ||
            zone.GetUtcOffset(end) != end.Offset || start.TimeOfDay != a.ToTimeSpan() || end.TimeOfDay != b.ToTimeSpan())
            return false;
        var day = start.ToString("yyyyMMdd", English);
        var calendar = month.Groups[1].Value;
        return day[..6] == month.Groups[2].Value &&
            row.ClassList.Contains($"mec-timetable-day-{calendar}-{day}") &&
            row.Closest(".mec-timetable-events-list")?.Id == $"mec_weekly_view_date_events{calendar}_{day}";
    }

    [GeneratedRegex(@"\Amec_timetable_month_(mec[0-9]{1,8})_([0-9]{6})\z")]
    private static partial Regex Month();

    [GeneratedRegex(@"\A/events/[a-z0-9-]{1,180}/\z")]
    private static partial Regex ActivityPath();

    private const RegexOptions IgnoreCase = RegexOptions.IgnoreCase | RegexOptions.CultureInvariant;

    [GeneratedRegex(@"\b(?:children|families|caregivers?|little ones?)\b", IgnoreCase)]
    private static partial Regex Family();

    [GeneratedRegex(@" \(Birth to ([1-9][0-9]?) months\) ", IgnoreCase)]
    private static partial Regex Birth();

    [GeneratedRegex(@" \(Birth to ([1-9][0-9]?) years\) ", IgnoreCase)]
    private static partial Regex BirthYears();

    [GeneratedRegex(@"\b(?:babies|baby|infants?|similar ages|age-appropriate)\b", IgnoreCase)]
    private static partial Regex InfantTerms();

    [GeneratedRegex(@"\d|\b(?:birth|weeks?|minimum|maximum|younger|older|starting at|up to|under|over|" +
        @"siblings?|crawlers?|walkers?|crawling|walking|must|prerequisites?|pre-?register(?:ed|ing)?|enroll?ment)\b", IgnoreCase)]
    private static partial Regex OtherLimit();

    [GeneratedRegex(@"\$|[<>]|\b(?:ages?|months?|years?|babies|baby|infants?|toddlers?|preschool(?:ers?)?|only|exclusive|restricted|fees?|payment|registration (?:is )?required|wait ?list|without children)\b", IgnoreCase)]
    private static partial Regex Limited();
}
