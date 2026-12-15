using System.Globalization;
using System.Text.RegularExpressions;
using AngleSharp.Dom;
using Oggio.Application.Discovery;
using Oggio.Domain;
using static Oggio.Infrastructure.Discovery.Attendance;

namespace Oggio.Infrastructure.Discovery;

public sealed partial class ClassCalendar
{
    private readonly InterestMatcher topics = new(catalog.Interests, catalog.Keywords);
    private readonly InterestMatcher headings = new(catalog.SearchKeywords.Keys, catalog.SearchKeywords);

    [GeneratedRegex(@"\b(?:Monday|Tuesday|Wednesday|Thursday|Friday|Saturday|Sunday), [A-Za-z]+ \d{1,2}\b(?:,? \d{4}\b)?",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex ClassDate();

    [GeneratedRegex(@"\A[^\p{L}\p{N}]+")]
    private static partial Regex Decoration();

    [GeneratedRegex(@"\b\d{1,2}:\d\d\s*[AP]M\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex ClockLabel();

    // A heading that omits the year can only nominate a candidate. The
    // event page must independently give the exact year and both offsets.
    private static Appointment? Upcoming(string text, DateOnly first, string zone)
    {
        if (ClassDate().Matches(text) is not [var date] || ClockLabel().Count(text) != 2 ||
            WorkshopHours.Hours(text) is not { } times) return null;
        for (var i = 0; i < 30; i++)
        {
            var day = first.AddDays(i);
            var name = day.ToString("dddd, MMMM d", English);
            if (!date.Value.Equals(name, StringComparison.OrdinalIgnoreCase) &&
                !date.Value.Equals(day.ToString("dddd, MMMM d, yyyy", English), StringComparison.OrdinalIgnoreCase)) continue;
            DateTimeOffset? At(TimeOnly t) => Facts.ParseDate(day.ToDateTime(t).ToString("s", English), zone);
            if (At(times.Open) is { } start && At(times.Close) is { } end && end > start)
                return new(day, start, end);
        }
        return null;
    }

    private static string Label(IElement element) => Decoration().Replace(WordsIn(element), "");

    private ClassLink? FeaturedCard(Source source, IElement block, Uri url, DateOnly first)
    {
        if (block.QuerySelectorAll("h2") is not [var title] || !Visible(block) ||
            block.QuerySelector("[hidden], [aria-hidden=true], section, template") != null ||
            block.QuerySelectorAll("a[href]").Length != 1) return null;
        var name = Label(title);
        var text = WordsIn(block);
        if (name.Length is 0 or > 240 || text.Length > 8000 || text.Count(c => c == '$') != 1 ||
            Ticket(text) is not { Amount: > 0 } admission || Upcoming(text, first, source.Zone) is not { } when)
            return null;

        // Match a complete, independently mapped location line, including
        // the locality. Never use the organisation's footer or default site.
        var lines = block.QuerySelectorAll("p, li, address, div").Where(e => e.ChildElementCount == 0)
            .Select(Label).Where(source.Venues.ContainsKey).ToArray();
        if (lines is not [var key] || !InPerson(text, key)) return null;
        var activitiesShown = block.QuerySelectorAll("h3").Select(WordsIn).Prepend(name).ToArray();
        return new(url, when, key, admission)
        {
            Slot = new(name, when.Start, when.End, source.Venues[key].Name ?? key, false),
            Topics = [.. topics.InFields(activitiesShown).Union(activities.InFields(activitiesShown))
                .Union(headings.InFields(activitiesShown))]
        };
    }

    private CalendarOverview Featured(Source source, string content, DateOnly first)
    {
        using var page = CalendarIndex.Canonical(content, source.Url);
        if (page.QuerySelector("section h2") == null)
            throw new InvalidDataException("Missing featured programme sections.");
        var links = CalendarIndex.Links(page, source.Url, source.Url, source.DetailPath!)
            .Where(x => x.Url.Query.Length == 0 && x.Anchor.Closest("section") != null)
            .GroupBy(x => x.Url).Where(g => g.Count() == 1)
            .Select(g => FeaturedCard(source, g.Single().Anchor.Closest("section")!, g.Key, first))
            .OfType<ClassLink>().OrderBy(c => c.When.Day.DayNumber - first.DayNumber >= 14)
            .ThenByDescending(c => source.Series!.Priority.Intersect(Separator().Split(c.Slot!.Title),
                StringComparer.OrdinalIgnoreCase).Any()).ThenBy(c => c.When.Start);
        // A seasonal site may be advertising only multi-week programmes.
        return new([], [.. links]) { ConfirmedEmpty = true };
    }
}
