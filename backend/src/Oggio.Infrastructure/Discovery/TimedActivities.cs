using AngleSharp.Dom;
using Oggio.Application.Discovery;
using Oggio.Domain;
using System.Text.RegularExpressions;
using static Oggio.Infrastructure.Discovery.Attendance;

namespace Oggio.Infrastructure.Discovery;

public sealed partial class AccordionCalendar
{
    private IEnumerable<Listing> TimedActivities(Source source, IDocument page)
    {
        if (source.Venues.Count != 1 || page.QuerySelectorAll("h1") is not [var name] ||
            name.NextElementSibling is not { LocalName: "p" } dates || name.Closest(Hidden) != null ||
            !VisibleHeading(name) || name.QuerySelector(HiddenRow) != null ||
            dates.Matches(HiddenRow) || dates.QuerySelector(HiddenRow) != null || UnavailableIn(name) ||
            page.QuerySelectorAll(".cpt-page-container") is not [var body] ||
            body.QuerySelectorAll("aside .side_map .txt") is not [var location] ||
            location.Closest(HiddenRow) != null || location.QuerySelector(HiddenRow) != null ||
            body.QuerySelector(".content > section") is not { } introduction ||
            introduction.Closest(HiddenRow) != null || introduction.QuerySelector(HiddenRow) != null) yield break;
        var (venue, point) = source.Venues.Single();
        var intro = WordsIn(introduction);
        if (point.Street == null || !(WordsIn(location) + " ").StartsWith($"{venue} {point.Street} ", StringComparison.Ordinal) ||
            !intro.Contains(WordsIn(name), StringComparison.Ordinal) || Unavailable(intro) ||
            AgeLimited(intro) || !InPerson(intro, venue) ||
            Admission().Matches(intro) is not [var entry]) yield break;
        var free = entry.Groups[1].Value.Equals("free", StringComparison.OrdinalIgnoreCase) && !intro.Contains('$');
        if (!free && !entry.Groups[1].Value.StartsWith("pay", StringComparison.OrdinalIgnoreCase)) yield break;
        var admission = free ? "Free entry" : "Pay what you can at entry";
        var families = Invitation().IsMatch(intro) || AllAges(intro) ||
            intro.Contains("per family", StringComparison.OrdinalIgnoreCase);
        foreach (var (date, table) in ProgrammeDays(page, body, WordsIn(dates), intro))
        {
            foreach (var row in table.QuerySelectorAll("tbody tr"))
            {
                if (Cells(row, "td") is not [var subject, var when, var cost, var more] ||
                    row.QuerySelector("a,button,form") != null || UnavailableIn(row) ||
                    WordsIn(cost) != "FREE" || WordsIn(when).Split(", ", 2) is not [var period, var room] ||
                    room.Length is 0 or > 100 || Times(date, period, source.Zone) is not { } slot) continue;
                var title = WordsIn(subject).Replace(" :", ":");
                var description = WordsIn(more);
                var evidence = title + " " + description + " " + room;
                if (title.Length is 0 or > 240 || description.Length is 0 or > 2048 ||
                    !InPerson(evidence, room) || AgeLimited(evidence) || RequiresCheck().IsMatch(evidence) ||
                    !(AllAges(description) || Invitation().IsMatch(description) ||
                      families && ChildArea().IsMatch(room))) continue;

                // The public entry fee and the activity fee are separate.
                if (more.QuerySelector("b,strong") != null)
                {
                    foreach (var set in Performers(body, subject, more, date, source, slot, venue, room, free, admission))
                        yield return set;
                    continue;
                }
                if (Qualification().IsMatch(evidence) ||
                    Facts.Make(source, title, venue, null, slot.Start, slot.End, price: free ? 0 : null) is not { } item) continue;
                var fields = new[] { title, description };
                var tags = topics.InFields(fields).Union(activities.InFields(fields)).ToArray();
                yield return item with
                {
                    Provider = source.Credit, Audience = $"{room} · {admission} · confirm ages and space",
                    Category = tags.Length > 0 ? string.Join(", ", tags) : null, Tags = tags
                };
            }
        }
    }

    private static bool VisibleHeading(IElement heading)
    {
        for (IElement? node = heading; node != null; node = node.ParentElement)
            if (node.GetAttribute("style") is { } style && !Spacing().IsMatch(style)) return false;
        return true;
    }

    [GeneratedRegex(@"\A\s*(?:margin|padding)(?:-top|-bottom)?\s*:\s*0(?:px)?\s*;?\s*\z", RegexOptions.CultureInvariant)]
    private static partial Regex Spacing();

    [GeneratedRegex(@"\b(?:entry|admission)(?: to the [\p{L} ]{1,45})? is (free|pay[ -]what[ -]you[ -]can)(?:\.|$)",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Admission();

    [GeneratedRegex(@"\b(?:children['’]s|kids['’]|family) [\p{L} ]+\z",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex ChildArea();

    [GeneratedRegex(@"\$|\b(?:weather permitting|registration|register|workshops?|adults?|seniors?|teens?|youth|ages? \d|" +
        @"months?|years? old|members|requires?|reservations?|ticketed|subject to|closed|except|unavailable|cancelled)\b",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex RequiresCheck();
}
