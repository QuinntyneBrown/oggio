using System.Globalization;
using System.Text.RegularExpressions;
using AngleSharp.Dom;
using AngleSharp.Html.Parser;
using Oggio.Application.Discovery;
using Oggio.Domain;
using static Oggio.Infrastructure.Discovery.Attendance;

namespace Oggio.Infrastructure.Discovery;

// One public page can cover many parks and repeat the same activity on
// several dates. Read each panel independently. No calendar-file requests.
public sealed partial class AccordionCalendar(Catalog catalog) : IEventAdapter
{
    public string Format => "local-accordion";
    private readonly InterestMatcher topics = new(catalog.Interests, catalog.Keywords);
    private readonly InterestMatcher activities = new(catalog.ActivityKeywords.Keys, catalog.ActivityKeywords, false);
    private const string Hidden = "[hidden],[aria-hidden=true],template,del,s,strike";
    private static readonly CultureInfo English = CultureInfo.InvariantCulture;

    [GeneratedRegex(@"\ADate: ([A-Za-z]+ \d{1,2}, \d{4}) Time: (\d{1,2}:\d\d [AP]M) - (\d{1,2}:\d\d [AP]M)\z")]
    private static partial Regex Interval();

    [GeneratedRegex(@"\b(?:family[ -]friendly|for (?:the (?:entire |whole )?family|families)|you and your family|families (?:are )?(?:welcome|invited))\b",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Invitation();

    // The calendar interval may include setup or arrival. Leave sessions
    // with another advertised time or a narrower audience for review.
    [GeneratedRegex(@"\b(?:\d{1,2}(?::\d\d\b|(?:[:.]\d\d)?\s*[ap]\.?m\b)|" +
        @"(?:adults?|teens?|youth|seniors?|children|kids)[ -]only\b|for (?:adults|teens|seniors)\b|no (?:kids|children)\b)",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Qualification();

    public IEnumerable<Listing> Parse(Source source, string content)
    {
        if (source.DetailPath != null)
        {
            using var programme = CalendarIndex.Canonical(content, source.Url);
            foreach (var activity in TimedActivities(source, programme)) yield return activity;
            yield break;
        }
        if (!content.Contains("</html>", StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException("Incomplete event calendar.");
        using var page = new HtmlParser().ParseDocument(content);
        if (CalendarIndex.Restricted(page) || page.QuerySelectorAll("main #accordionEvents") is not [var root] ||
            root.Closest(Hidden) != null || root.ChildElementCount is 0 or > 501 ||
            root.FirstElementChild is { LocalName: "h2" } caption && UnavailableIn(caption))
            throw new InvalidDataException("Restricted or unrecognised event calendar.");
        var panels = root.Children.Skip(root.FirstElementChild!.LocalName == "h2" ? 1 : 0).ToArray();
        if (panels.Length is 0 or > 500 || panels.Any(c => !c.ClassList.Contains("accordion-item")))
            throw new InvalidDataException("Missing event panels.");
        var ids = page.QuerySelectorAll("[id]").ToLookup(e => e.Id);
        foreach (var panel in panels)
        {
            if (panel.Matches(Hidden) || panel.QuerySelector(Hidden) != null || UnavailableIn(panel) ||
                panel.Children is not [var head, var body] || head.Id is not { } heading ||
                !heading.StartsWith("heading", StringComparison.Ordinal) || heading.Length is < 8 or > 18 ||
                !heading[7..].All(char.IsAsciiDigit) || ids[heading].Count() != 1 ||
                body.Id != "collapse" + heading[7..] || ids[body.Id].Count() != 1 ||
                body.GetAttribute("aria-labelledby") != heading ||
                head.QuerySelectorAll("button") is not [var button] ||
                button.GetAttribute("aria-controls") != body.Id || button.GetAttribute("data-bs-target") != "#" + body.Id ||
                button.QuerySelectorAll("strong") is not [var park, var label] || WordsIn(label) != "Event Title :" ||
                body.QuerySelectorAll(".accordion-body > div > p.mb-0") is not [var details] ||
                body.QuerySelectorAll(".accordion-body > div.mt-2") is not [var description] ||
                Interval().Match(WordsIn(details)) is not { Success: true } match) continue;
            var venue = WordsIn(park);
            if (!source.Venues.ContainsKey(venue) ||
                !DateOnly.TryParseExact(match.Groups[1].Value, "MMMM d, yyyy", English, DateTimeStyles.None, out var day)) continue;
            var prefix = day.ToString("dddd, MMMM d, yyyy", English) + " - " + match.Groups[2].Value +
                " - " + venue + " - Event Title : ";
            var text = WordsIn(button);
            if (!text.StartsWith(prefix, StringComparison.Ordinal)) continue;
            var title = text[prefix.Length..];
            var invitation = WordsIn(description);
            var words = WordsIn(panel);
            if (invitation.Length is 0 or > 2048 || AgeLimited(words) || !InPerson(words, venue) ||
                Qualification().IsMatch(invitation) || Qualification().IsMatch(title) ||
                !(AllAges(invitation) || Invitation().IsMatch(invitation))) continue;
            DateTimeOffset? At(int index) => Facts.ParseDate(match.Groups[1].Value + " - " +
                match.Groups[index].Value.Replace(" ", ""), source.Zone);
            if (Facts.Make(source, title, venue, "#" + heading, At(2), At(3)) is { } item)
            {
                var tags = topics.InFields([invitation]).Union(activities.InFields([invitation])).ToArray();
                yield return item with { Provider = source.Credit, Audience = "Family · check admission and conditions",
                    Category = tags.Length > 0 ? string.Join(", ", tags) : null, Tags = tags };
            }
        }
    }
}
