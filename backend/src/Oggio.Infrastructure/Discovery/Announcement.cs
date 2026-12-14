using System.Globalization;
using System.Text.RegularExpressions;
using AngleSharp.Dom;
using Oggio.Application.Discovery;
using Oggio.Domain;

namespace Oggio.Infrastructure.Discovery;

public sealed partial class LocalProgramAdapter
{
    [GeneratedRegex(@"\b(?:Monday|Tuesday|Wednesday|Thursday|Friday|Saturday|Sunday), [A-Za-z]{3,9} \d{1,2}, \d{4}\b",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex NoticeDate();

    [GeneratedRegex(@"\bif (?:the|this) (?:event|program(?:me)?|session) is cancell?ed (?:due to|because of)\b",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Contingency();

    [GeneratedRegex(@"\b(?:meet (?:at|inside|outside|in)|meeting (?:place|point|location):) ",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex MeetingPoint();

    // Single-session announcements written in WordPress content blocks.
    // A menu entry is a lead, not proof of a date or a registration link.
    private IEnumerable<Listing> Announcement(Source source, IDocument page)
    {
        if (CalendarIndex.Restricted(page) ||
            page.QuerySelectorAll("link[rel=canonical]") is not [var canonical] ||
            canonical.GetAttribute("href") != source.Url.AbsoluteUri ||
            page.QuerySelectorAll("h1") is not [var heading]) yield break;
        var title = Attendance.WordsIn(heading);
        var summaries = page.QuerySelectorAll(".kc_text_block h2").Select(Attendance.WordsIn)
            .Where(line => NoticeDate().IsMatch(line)).Take(2).ToArray();
        if (summaries is not [var summary] || NoticeDate().Matches(summary) is not [var date] ||
            !DateOnly.TryParseExact(date.Value, "dddd, MMMM d, yyyy", Culture,
                DateTimeStyles.None, out var day) || WorkshopHours.Hours(summary) is not { } range) yield break;
        var paragraphs = page.QuerySelectorAll(".kc_text_block").Select(Attendance.WordsIn).ToArray();
        var evidence = title + " " + string.Join(' ', paragraphs);
        if (Attendance.Unavailable(Contingency().Replace(evidence, "")) ||
            !Attendance.Unrestricted(evidence) || MeetingPoint().Matches(evidence) is not [var point]) yield break;
        var where = evidence[(point.Index + point.Length)..];
        var places = source.Venues.Keys.Where(v => where.StartsWith(v, StringComparison.OrdinalIgnoreCase) &&
            (where.Length == v.Length || ".,!".Contains(where[v.Length]))).ToArray();
        if (places is not [var venue] || !Attendance.InPerson(evidence, venue)) yield break;
        DateTimeOffset? Local(TimeOnly time) =>
            Facts.ParseDate(day.ToDateTime(time).ToString("s", Culture), source.Zone);
        if (Local(range.Open) is not { } start || Local(range.Close) is not { } end) yield break;
        var zone = TimeZoneInfo.FindSystemTimeZoneById(source.Zone);
        if (Facts.Make(source, title, venue, null, TimeZoneInfo.ConvertTime(start, zone),
            TimeZoneInfo.ConvertTime(end, zone)) is not { } item) yield break;
        var donation = summary.Contains("donat", StringComparison.OrdinalIgnoreCase);
        var topics = activities?.InFields(paragraphs) ?? [];
        yield return item with
        {
            Provider = source.Url.IdnHost,
            Audience = donation ? "All ages · donation requested · check registration" : "All ages · check fees and registration",
            Category = topics.Length == 0 ? null : string.Join(", ", topics)
        };
    }
}
