using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;
using Oggio.Application.Discovery;
using Oggio.Domain;

namespace Oggio.Infrastructure.Discovery;

public sealed partial class LibraryAdapter : IPagedCalendar
{
    public string Format => "toronto-library";
    private const int Days = 30;

    // Ask for the week on both sides so that a holiday at a window edge
    // has exactly the same comparison days as in the full calendar.
    public Uri Page(Source source, DateOnly first, string? cursor)
    {
        if (cursor != null) throw new InvalidDataException("Unexpected library cursor.");
        var margin = source.HolidayProvince == null ? 0 : LibraryHours.ComparisonDays;
        return CityData.Dates(source.Url, "StartDateLocal", first.AddDays(-margin), Days + 2 * margin);
    }

    public string? NextCursor(string content, int page = 1) => null;

    public IEnumerable<Listing> ParsePage(Source source, DateOnly first, string content)
    {
        var zone = TimeZoneInfo.FindSystemTimeZoneById(source.Zone);
        foreach (var listing in Parse(source, content))
        {
            var day = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(listing.Start, zone).DateTime);
            if (day.DayNumber - first.DayNumber is >= 0 and < Days) yield return listing;
        }
    }

    public IEnumerable<Listing> Parse(Source source, string content)
    {
        using var document = JsonDocument.Parse(content);
        var sessions = Sessions(document, source).ToArray();
        var held = LibraryHours.Uncertain(source.HolidayProvince, sessions);
        var dated = source.Url.Query.Contains("LastUpdatedOn", StringComparison.Ordinal);
        foreach (var session in sessions)
        {
            var row = session.Row;
            var updated = row.Field("LastUpdatedOn");
            var changed = updated == null ? null : Facts.ParseDate(updated, source.Zone);
            if (changed == null && (dated || updated != null)) continue;
            var id = row.Field("EventID");
            var title = row.Field("Title");
            if (id is not { Length: 24 } || !id.All(char.IsAsciiHexDigit) ||
                !False(row.Field("IsFull")) || !False(row.Field("RegistrationClosed")) ||
                row.Field("RegistrationIsFull") is { } full && full != "None" && !False(full) ||
                Attendance.Unavailable(title) || Audience(row.Field("Audiences"), title!) is not { } audience) continue;

            const string site = "https://tpl.bibliocommons.com";
            var url = site + "/events/" + id;
            var code = source.Venues[session.Branch].BranchCode;
            if (Facts.Make(source, title, session.Branch, url, Facts.ParseDate(row.Field("StartTime")!, source.Zone),
                Facts.ParseDate(row.Field("EndTime")!, source.Zone),
                price: FreeProgram(title!, audience.Min) ? 0 : null, min: audience.Min, max: audience.Max) is { } item)
                yield return item with
                {
                    HoursUncertain = held.Contains(session.Start),
                    PublisherUpdatedAt = changed,
                    VenueCalendarUrl = Venue.ValidCode(code) ? site + "/v2/events?locations=" + code : null,
                    Category = row.Field("EventTypes") is { Length: <= 180 } category ? category : null,
                    Audience = Experience().IsMatch(title!) ? audience.Label + " · check prerequisites" : audience.Label,
                    ChildRequired = !audience.Adults,
                    Provider = Publisher
                };
        }
    }

    // An activity that is full or outside a family's age band still counts
    // toward the branch's published timetable.
    private static IEnumerable<LibraryHours.Session> Sessions(JsonDocument document, Source source)
    {
        foreach (var row in CityData.Records(document, "EventID", "LocationName", "Title", "Status", "IsFull",
            "RegistrationClosed", "RegistrationIsFull", "Audiences", "StartTime", "EndTime", "StartDateLocal"))
        {
            if (row.Field("Status") is not ("ACTIVE" or "UPCOMING") ||
                row.Field("LocationName") is not { } branch || !source.Venues.ContainsKey(branch) ||
                !DateTime.TryParseExact(row.Field("StartTime"), "s", CultureInfo.InvariantCulture, DateTimeStyles.None, out var start) ||
                !DateTime.TryParseExact(row.Field("EndTime"), "s", CultureInfo.InvariantCulture, DateTimeStyles.None, out var end) ||
                end <= start || start.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) != row.Field("StartDateLocal")) continue;
            yield return new(row, branch, start, end, bool.TryParse(row.Field("IsRecurring"), out var flag) ? flag : null);
        }
    }

    private static bool False(string? text) => bool.TryParse(text, out var flag) && !flag;

    // CKAN has no price column. Only claim the named programs covered by the
    // library's Ready for Reading / Leading to Reading and Ontario's EarlyON guidance.
    private static bool FreeProgram(string title, int minimumAge) => title switch
    {
        "Baby Time" or "Toddler Time" or "Preschool Time" or "Family Time" or "Baby & Toddler Time" => minimumAge <= 5,
        "EarlyON Together Time" or "EarlyON Music and Movement" or "EarlyON Baby Lap Time" or
        "EarlyON Family Resource Program" or "EarlyON Play & Learn" or "EarlyON Story, Craft & Play" or
        "EarlyON Family Fun Time" => minimumAge <= 6,
        "Leading to Reading" => minimumAge == 6,
        _ => false
    };

    [GeneratedRegex(@"\b(?:intermediate|advanced|experienced (?:players|participants)|prerequisites?)\b",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Experience();

    [GeneratedRegex(@"\b(?<low>\d{1,2})\s*(?:\+|&\s*up\b)|" +
        @"(?:\bage[sd]?\s*:?\s+|\(\s*)(?<low>\d{1,2})\s*(?:" +
        @"(?:[-–—]|to\b|through\b)\s*(?<high>\d{1,2})(?!\d|:\d|\s*[ap]\.?m\b)|(?:and|or)\s+(?:up|over|older|above)\b)",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex AgeRule();

    [GeneratedRegex(@"\b(?:grades?\s*:?\s*\d|\d+\s*\+?\s*(?:months?|weeks?)\b)",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex OtherUnit();

    [GeneratedRegex(@"\b(?:age[sd]?\s*:?\s*\(?\d|under \d|\d+[- ]years?[- ]olds?\b)",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex OtherLimit();

    // The open feed's "preschool" bucket covers five years. Apply the library's more
    // specific Ready for Reading guidance, including the exact month boundary in the UI.
    private static (int Min, int Max, bool Adults, string Label)? Audience(string? value, string title)
    {
        if (Bands(value) is not { } band) return null;
        var rules = AgeRule().Matches(title);
        if (rules.Count > 1 || OtherUnit().IsMatch(title)) return null;
        var remainder = rules.Count == 0 ? title : title.Remove(rules[0].Index, rules[0].Length);
        if (OtherLimit().IsMatch(remainder)) return null;
        if (title.Equals("After School Club", StringComparison.OrdinalIgnoreCase))
            return band.Min <= 6 && band.Max >= 12 ? (6, 12, false, "Ages 6–12") : null;
        if (band.Min == 0)
        {
            if (title.StartsWith("Baby Time", StringComparison.OrdinalIgnoreCase))
                return rules.Count == 0 ? (0, 1, false, "Birth to 18 months") : null;
            if (title.Equals("Toddler Time", StringComparison.OrdinalIgnoreCase)) return (1, 3, false, "19 months to 3 years");
            if (title.Equals("Baby & Toddler Time", StringComparison.OrdinalIgnoreCase)) return (0, 3, false, "Babies and toddlers");
            if (title.Equals("Preschool Time", StringComparison.OrdinalIgnoreCase)) return (3, 5, false, "Ages 3–5");
            if (title.Equals("Family Time", StringComparison.OrdinalIgnoreCase)) return (0, 5, false, "Ages 0–5");
        }
        if (rules.Count == 0) return band.Min >= 18 ? band :
            (band.Min, band.Max, band.Adults, $"Library audience group · {band.Label} · confirm exact ages");
        var rule = rules[0];
        if (!int.TryParse(rule.Groups["low"].Value, out var from) || from > 18) return null;
        var upper = 120;
        var high = rule.Groups["high"];
        if (high.Success && !int.TryParse(high.Value, out upper)) return null;
        var min = Math.Max(from, band.Min);
        var max = Math.Min(upper, band.Max);
        if (max < min) return null;
        var adults = band.Adults && upper == 120;
        return (min, max, adults, max == 120 ? $"Ages {min}+" : $"Ages {min}–{max}" + (adults ? " and adults" : ""));
    }

    // Never fill a gap between two eligible groups.
    private static (int Min, int Max, bool Adults, string Label)? Bands(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return null;
        var adults = false;
        var preschool = false;
        var school = false;
        var teens = false;
        foreach (var band in value.Split(',', StringSplitOptions.TrimEntries))
        {
            switch (band)
            {
                case "Adults (18+)": adults = true; break;
                case "Preschool Children (0-5)": preschool = true; break;
                case "School Age Children (6-12)": school = true; break;
                case "Teens (13-17)": teens = true; break;
                case "Older Adults": case "Younger Adults (18-24)": break;
                default: return null;
            }
        }
        if (preschool && teens && !school) return null;
        if (!preschool && !school && !teens) return adults ? (18, 120, true, "Adults 18+") : null;
        var min = preschool ? 0 : school ? 6 : 13;
        var max = teens ? 17 : school ? 12 : 5;
        return (min, max, adults, $"Ages {min}–{max}" + (adults ? " and adults" : ""));
    }
}
