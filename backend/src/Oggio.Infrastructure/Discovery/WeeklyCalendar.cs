using System.Globalization;
using System.Text.RegularExpressions;
using AngleSharp.Dom;
using AngleSharp.Html.Parser;
using Oggio.Application.Discovery;
using Oggio.Domain;
using PublicHoliday;
using static Oggio.Infrastructure.Discovery.Attendance;

namespace Oggio.Infrastructure.Discovery;

// Public, embedded week view. No booking lookups, instructor names,
// participant information, scripts or account endpoints are needed.
public sealed partial class WeeklyCalendar : IWeeklyCalendar
{
    public string Format => "local-weekly";
    private static readonly CultureInfo English = CultureInfo.InvariantCulture;

    public bool ConfirmsCentre(Source source, string html)
    {
        if (source.Weekly == null || source.Venues.Count != 1 ||
            !html.Contains("</html>", StringComparison.OrdinalIgnoreCase)) return false;
        using var page = new HtmlParser().ParseDocument(html);
        var (key, location) = source.Venues.Single();
        return !CalendarIndex.Restricted(page) &&
            page.QuerySelectorAll("link[rel=canonical]") is [var canonical] &&
            canonical.GetAttribute("href") == source.Weekly.Centre.AbsoluteUri &&
            page.QuerySelectorAll("h1") is [var heading] && WordsIn(heading) == (location.Name ?? key) &&
            page.QuerySelectorAll("address").Any(tag => WordsIn(tag) == location.Street &&
                tag.Closest("[hidden],[aria-hidden=true],template") == null) &&
            page.QuerySelectorAll("iframe[src]").Count(f => f.GetAttribute("src") == source.Url.AbsoluteUri) == 1;
    }

    public IEnumerable<Listing> Parse(Source source, string content)
    {
        if (source.Weekly is not { } policy || source.Venues.Count != 1 ||
            !DateOnly.TryParseExact(source.Url.Segments[^1], "yyyy-MM-dd", English, DateTimeStyles.None, out var first) ||
            first.DayOfWeek != DayOfWeek.Monday || !content.Contains("</html>", StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException("Weekly schedule requires a dated Monday page.");
        var venue = source.Venues.Single().Key;
        using var page = new HtmlParser().ParseDocument(content);
        var headers = page.QuerySelectorAll("#week_schedule > #schedule_header > .day_head");
        var columns = page.QuerySelectorAll("#week_schedule > #schedule_content > .cal_column");
        if (CalendarIndex.Restricted(page) ||
            (page.Title != venue + " - Online Fitness System | Schedule" && page.Title != venue + " Online Fitness | Schedule") ||
            page.QuerySelectorAll(".week-title") is not [var title] || headers.Length != 7 || columns.Length != 7 ||
            !Week(WordsIn(title), policy.Heading, first))
            throw new InvalidDataException("Weekly programme, venue or dates changed.");

        var holidays = Holidays(policy.Province, first);
        var results = new List<Listing>();
        for (var i = 0; i < 7; i++)
        {
            var day = first.AddDays(i);
            var expected = "internal-event-day-" + day.ToString("dd-MM-yyyy", English);
            var slots = columns[i].Children.Where(e => e.ClassList.Contains("class")).ToArray();
            if (headers[i].QuerySelectorAll(".day_name_long") is not [var label] ||
                WordsIn(label) != day.ToString("dd dddd MMM", English) || slots.Length == 0 ||
                slots.Any(slot => !slot.ClassList.Contains(expected) ||
                    slot.ClassList.Count(c => c.StartsWith("internal-event-day-", StringComparison.Ordinal)) != 1))
                throw new InvalidDataException("Unverified weekly schedule column.");
            if (holidays.Contains(day)) continue;
            foreach (var slot in slots)
                if (Session(source, venue, day, slot) is { } listing) results.Add(listing);
        }
        return results.GroupBy(Verification.Key)
            .Where(group => group.Select(item => item.End).Distinct().Count() == 1)
            .Select(group => group.First()).ToArray();
    }

    private static bool Week(string label, string heading, DateOnly day)
    {
        var prefix = heading + " Week ";
        return label.StartsWith(prefix, StringComparison.Ordinal) &&
            int.TryParse(label.AsSpan(prefix.Length), NumberStyles.None, English, out var number) &&
            number == ISOWeek.GetWeekOfYear(day.ToDateTime(TimeOnly.MinValue));
    }

    private static HashSet<DateOnly> Holidays(string province, DateOnly first)
    {
        var calendar = new CanadaPublicHoliday { Province = province };
        return new[] { first.Year, first.AddDays(6).Year }.Distinct()
            .SelectMany(calendar.PublicHolidaysInformation)
            .SelectMany(day => new[] { day.HolidayDate, day.ObservedDate })
            .Select(DateOnly.FromDateTime).ToHashSet();
    }

    // Require a numeric child age band. Registration symbols, trailing
    // qualifications and classes restricted to a group cannot match.
    [GeneratedRegex(@"\A[A-Za-z][A-Za-z &'-]{1,90} \(([0-9]{1,2})\s*[-–]\s*([0-9]{1,2}) (?:yrs?\.?|years?)\)\z",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex ChildBand();

    [GeneratedRegex(@"[ⓡⓢ]|\b(?:girls?|boys?|women|men|adult|team|tryouts?|league|private|register(?:ed)?|registration|lessons?|competition|advanced|members?|full|closed|reserved|rentals?|waitlist|training|adapted)\b",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex RestrictedClass();

    [GeneratedRegex(@"(?:display\s*:\s*none|visibility\s*:\s*hidden)\b",
        RegexOptions.CultureInvariant | RegexOptions.IgnoreCase)]
    private static partial Regex Hidden();

    private static Listing? Session(Source source, string venue, DateOnly day, IElement slot)
    {
        if (slot.ClassList.Length != 2 || slot.Closest("[hidden],[aria-hidden=true],template") != null ||
            Hidden().IsMatch(slot.GetAttribute("style") ?? "") ||
            slot.QuerySelectorAll(".c_holder") is not [var card] ||
            card.Matches("[hidden],[aria-hidden=true],template") ||
            card.QuerySelector("[hidden],[aria-hidden=true],template") != null ||
            card.QuerySelectorAll(".classname") is not [var label] ||
            card.QuerySelectorAll(".time") is not [var hours] ||
            new[] { card, label, hours }.Any(e => Hidden().IsMatch(e.GetAttribute("style") ?? ""))) return null;
        var name = WordsIn(label);
        var ages = ChildBand().Match(name);
        if (!ages.Success || UnavailableIn(card) || RestrictedClass().IsMatch(WordsIn(card)) ||
            !int.TryParse(ages.Groups[1].Value, NumberStyles.None, English, out var min) ||
            !int.TryParse(ages.Groups[2].Value, NumberStyles.None, English, out var max) ||
            min >= 18 || max > 18 || max < min ||
            WordsIn(hours).Split(" - ") is not [var from, var until]) return null;
        DateTimeOffset? Local(string time) => TimeOnly.TryParseExact(time, "hh:mm tt", English,
            DateTimeStyles.None, out var clock)
            ? Facts.ParseDate(FormattableString.Invariant($"{day:yyyy-MM-dd}T{clock:HH:mm}"), source.Zone) : null;
        var item = Facts.Make(source, name, venue, source.Url.AbsoluteUri, Local(from), Local(until),
            min: min, max: max);
        return item == null ? null : item with
        {
            ChildRequired = true, Audience = $"Ages {min}–{max}", Provider = item.Venue
        };
    }
}
