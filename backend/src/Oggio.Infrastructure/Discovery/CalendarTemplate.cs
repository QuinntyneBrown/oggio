using System.Globalization;
using System.Net;
using AngleSharp.Dom;
using Oggio.Application.Discovery;
using Oggio.Domain;

namespace Oggio.Infrastructure.Discovery;

// Read the public Add to Calendar template in place. Never follow a
// calendar link or send dates, addresses or family information to Google.
internal static class CalendarTemplate
{
    public const string Panel = "[aria-label='Event details']";
    private const string Link = "a[href^='https://calendar.google.com/calendar/render?']";

    public static Listing[] Sessions(Source source, IDocument page)
    {
        if (CalendarIndex.Restricted(page) || page.QuerySelectorAll(Panel) is not [var panel] ||
            page.QuerySelectorAll("link[rel=canonical]") is not [var canonical] ||
            !Uri.TryCreate(canonical.GetAttribute("href"), UriKind.Absolute, out var current) || current != source.Url ||
            panel.Closest("section,article,main") is not { } section ||
            panel.QuerySelectorAll(Link) is not [var add] || add.GetAttribute("href") is not { } href ||
            !Facts.PublicLink(href) || Parameters(new(href)) is not { } fields ||
            !fields.TryGetValue("text", out var title) || Attendance.Unavailable(title) ||
            page.Body == null || !Attendance.WordsIn(page.Body).Contains(title, StringComparison.OrdinalIgnoreCase) ||
            !fields.TryGetValue("location", out var address) || !source.Venues.TryGetValue(address, out var place) ||
            !fields.TryGetValue("dates", out var dates) || dates.Split('/') is not [var from, var until] ||
            Instant(from) is not { } start || Instant(until) is not { } end || end <= start ||
            Repetitions(fields.GetValueOrDefault("recur")) is not { } count) return [];
        var evidence = Attendance.WordsIn(section);
        if (Attendance.Unavailable(evidence) || Attendance.AgeLimited(evidence) || !Attendance.InPerson(evidence, address) ||
            !(Attendance.AllAges(evidence) || evidence.Contains("all children are welcome", StringComparison.OrdinalIgnoreCase)))
            return [];

        var pairs = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var key in panel.QuerySelectorAll("dl dt"))
        {
            if (key.NextElementSibling is not { LocalName: "dd" } value ||
                !pairs.TryAdd(Attendance.WordsIn(key), Attendance.WordsIn(value).Replace(" ,", ","))) return [];
        }
        var schedule = pairs.Where(p => p.Key is "Time" or "Hours" or "Event" or "Market").ToArray();
        if (schedule is not [var printed] || WorkshopHours.Hours(printed.Value) is not { } hours ||
            count > 1 && !printed.Value.EndsWith(count == 2 ? "both days" : "daily", StringComparison.OrdinalIgnoreCase) ||
            pairs.Where(p => p.Key is "Where" or "Address" or "Location").Select(p => p.Value).ToArray()
                is not [var location] || location != address ||
            place.Name is { } venue && !Attendance.WordsIn(panel).Contains(venue, StringComparison.Ordinal))
            return [];
        var free = pairs.Where(p => p.Key is "Admission" or "Entry" or "Cost" or "Price").Select(p => p.Value)
            .ToArray() is ["Free admission" or "Free"];
        var zone = TimeZoneInfo.FindSystemTimeZoneById(source.Zone);
        var first = TimeZoneInfo.ConvertTime(start, zone);
        if (!PrintedDates(panel, first, count)) return [];
        var result = new List<Listing>();
        for (var i = 0; i < count; i++)
        {
            var begins = TimeZoneInfo.ConvertTime(start.AddDays(i), zone);
            var ends = TimeZoneInfo.ConvertTime(end.AddDays(i), zone);
            if (begins.Date != ends.Date || begins.Date != first.Date.AddDays(i) ||
                begins.TimeOfDay != hours.Open.ToTimeSpan() || ends.TimeOfDay != hours.Close.ToTimeSpan() ||
                Facts.Make(source, title, address, null, begins, ends, price: free ? 0 : null) is not { } item) return [];
            result.Add(item with { Audience = "Families · check registration", Provider = source.Url.IdnHost,
                Category = printed.Key is "Time" or "Hours" or "Event" ? null : printed.Key });
        }
        return result.ToArray();
    }

    private static Dictionary<string, string>? Parameters(Uri url)
    {
        if (url.Fragment.Length != 0) return null;
        var fields = new Dictionary<string, string>();
        foreach (var part in url.Query[1..].Split('&'))
        {
            if (part.Split('=', 2) is not [var key, var value] ||
                key is not ("action" or "text" or "dates" or "location" or "recur") ||
                !fields.TryAdd(key, WebUtility.UrlDecode(value))) return null;
        }
        return fields.GetValueOrDefault("action") == "TEMPLATE" ? fields : null;
    }

    private static int? Repetitions(string? rule)
    {
        if (rule == null) return 1;
        const string prefix = "RRULE:FREQ=DAILY;COUNT=";
        return rule.StartsWith(prefix, StringComparison.Ordinal) &&
            int.TryParse(rule.AsSpan(prefix.Length), NumberStyles.None, CultureInfo.InvariantCulture, out var days) &&
            days is >= 2 and <= 7 ? days : null;
    }

    private static DateTimeOffset? Instant(string text) =>
        DateTimeOffset.TryParseExact(text, "yyyyMMdd'T'HHmmss'Z'", CultureInfo.InvariantCulture,
            DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal, out var time) &&
            time.Year < DateTime.MaxValue.Year ? time : null;

    private static bool PrintedDates(IElement panel, DateTimeOffset first, int count)
    {
        var last = first.AddDays(count - 1);
        var culture = CultureInfo.InvariantCulture;
        var range = first.ToString("MMMM d", culture);
        var days = first.ToString("dddd", culture);
        if (count > 1)
        {
            if (last.Year != first.Year) return false;
            range += "-" + last.ToString(first.Month == last.Month ? "%d" : "MMMM d", culture);
            days += (count == 2 ? " & " : "-") + last.ToString("dddd", culture);
        }
        range += ", " + last.ToString("yyyy", culture);
        return panel.QuerySelectorAll("p,time").Select(Attendance.WordsIn)
            .Select(text => text.Replace("\u2060", "").Replace('–', '-').Replace('—', '-'))
            .Any(text => text == range || text == days + ", " + range);
    }
}
