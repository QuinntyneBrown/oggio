using System.Globalization;
using System.Text.RegularExpressions;
using AngleSharp.Dom;
using Oggio.Application.Discovery;
using Oggio.Domain;

namespace Oggio.Infrastructure.Discovery;

public sealed partial class LocalProgramAdapter
{
    [GeneratedRegex(@"\b(?:whole family|family[ -]friendly|for (?:the entire family|families)|families welcome)\b",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex FamilyVisit();

    // The programme can include a reception, seating or a Q&A. Preserve
    // its published hours separately from the confirmed performance start.
    private IEnumerable<Listing> ProgrammePage(Source source, IDocument page)
    {
        const string hidden = "[hidden],[aria-hidden=true],template,del,s,strike";
        if (CalendarIndex.Restricted(page) || page.QuerySelectorAll("section.event-hero") is not [var panel] ||
            page.QuerySelectorAll("link[rel=canonical]") is not [var canonical] ||
            canonical.GetAttribute("href") != source.Url.AbsoluteUri ||
            panel.QuerySelectorAll("h1") is not [var name] ||
            panel.QuerySelectorAll("time") is not [var when] ||
            when.Closest(hidden) != null || when.QuerySelector(hidden) != null || name.Closest(hidden) != null ||
            when.GetAttribute("datetime") is not { } machine ||
            Facts.ParseDate(machine, source.Zone) is not { } start) yield break;
        var place = panel.QuerySelectorAll("a[href]").Where(a =>
            Uri.TryCreate(source.Url, a.GetAttribute("href"), out var url) &&
            Facts.PublicLink(url.AbsoluteUri) && url.IdnHost == source.Url.IdnHost &&
            url != source.Url && url.AbsolutePath.Length > 1)
            .Select(Attendance.WordsIn).Where(source.Venues.ContainsKey).Distinct().ToArray();
        var evidence = Attendance.WordsIn(panel);
        if (place is not [var venue] || Attendance.Unavailable(evidence) || Attendance.AgeLimited(evidence) ||
            !Attendance.InPerson(evidence, venue) ||
            !(Attendance.AllAges(evidence) || FamilyVisit().IsMatch(evidence))) yield break;
        var local = TimeZoneInfo.ConvertTimeBySystemTimeZoneId(start, source.Zone);
        if (!Agrees(Attendance.WordsIn(when), local, source.Zone, out var window)) yield break;
        var title = Attendance.WordsIn(name);
        var topics = source.ConfirmStarts ? activities?.InFields(panel.QuerySelectorAll("p")
            .Where(p => p.Closest(hidden) == null && p.QuerySelector(hidden) == null)
            .Select(Attendance.WordsIn).Prepend(title)) ?? [] : [];
        if (Facts.Make(source, title, venue, source.Url.AbsoluteUri, start,
            Facts.NextMidnight(start, source.Zone), unknownEnd: true) is { } item)
            yield return item with
            {
                Audience = "Family programme · check tickets and age guidance", Provider = source.Url.IdnHost,
                ProgrammeWindow = window,
                Category = topics.Length == 0 ? null : string.Join(", ", topics),
                Tags = source.ConfirmStarts ? [] : activities?.InFields([evidence]) ?? []
            };
    }

    private static bool Agrees(string label, DateTimeOffset start, string zone, out ProgrammeWindow? window)
    {
        window = null;
        if (label.Split('•', StringSplitOptions.TrimEntries) is not [var day, var hours] ||
            day != start.ToString("MMM d", Culture) && day != start.ToString("MMMM d", Culture)) return false;
        var values = hours.Split(['-', '–'], StringSplitOptions.TrimEntries);
        if (values.Length is < 1 or > 2 || values.Any(string.IsNullOrWhiteSpace)) return false;
        var time = values[0];
        if (values.Length == 2 && !time.EndsWith("M", StringComparison.OrdinalIgnoreCase))
        {
            if (values[1].Length < 3) return false;
            time += values[1][^2..];
        }
        static bool Clock(string value, out TimeOnly t) => TimeOnly.TryParseExact(
            value, ["htt", "h:mmtt", "h tt", "h:mm tt"], Culture, DateTimeStyles.AllowWhiteSpaces, out t);
        if (!Clock(time, out var shown) || start.TimeOfDay != shown.ToTimeSpan()) return false;
        if (values.Length == 2 && Clock(values[1], out var until) &&
            Facts.ParseDate(start.ToString("yyyy-MM-dd", Culture) + "T" + until.ToString("HH:mm", Culture), zone)
                is { } end && end > start && end - start <= TimeSpan.FromHours(12))
            window = new(start, end);
        return true;
    }
}
