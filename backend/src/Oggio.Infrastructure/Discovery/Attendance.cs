using System.Text.RegularExpressions;
using AngleSharp.Dom;

namespace Oggio.Infrastructure.Discovery;

internal static partial class Attendance
{
    [GeneratedRegex(@"\b(cancelled|canceled|postponed|sold[ -]?out|private (rental|event|function)|members only|registration (?:is |is now )?(?:closed|full)|(?:event|session) is full|join the wait ?list|wait ?list only|online only|virtual only|test event|annulée?s?|reportée?s?|à guichets fermés|complet|complète)\b",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Status();

    public static bool Unavailable(string? name) => string.IsNullOrWhiteSpace(name) || Status().IsMatch(name);

    // Adjacent elements may have no intervening whitespace. Preserve word
    // boundaries around a status even when the preceding time ends in "pm".
    public static bool UnavailableIn(IElement row) => Unavailable(WordsIn(row));

    public static string WordsIn(IElement row)
    {
        var stack = new Stack<INode>();
        stack.Push(row);
        var words = new List<string>();
        while (stack.TryPop(out var current))
        {
            if (current is IElement { LocalName: "script" or "style" or "template" }) continue;
            if (current is IText text) words.Add(text.Data);
            else for (var child = current.LastChild; child != null; child = child.PreviousSibling) stack.Push(child);
        }
        var content = string.Join(' ', words);
        return string.Join(' ', content.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
    }

    // Aggregators can attach a city's coordinates and an offline flag to a
    // webcast or a holiday closure. Keep topics such as online safety and VR.
    [GeneratedRegex(@"^(?:(?:virtual|online|en ligne)\s*[:–—-]|closed(?:$| for\b| today\b| until\b))|" +
        @"\(\s*(?:closed|online|virtual|en ligne)\s*\)|\b(?:venue|facility|library|centre|center) (?:is )?closed\b|" +
        @"\b(?:(?:virtual|online) (?:event|session|conference|workshop|class|seminar|concert|performance|screening)|" +
        @"(?:virtual|online) presentation|webinar|zoom meeting|via zoom|on zoom|webinaire|sur zoom|en ligne (?:seulement|uniquement))\b",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex NoOuting();

    [GeneratedRegex(@"^(?:online|virtual|zoom|webcast|livestream|en ligne|tba|tbd|to be (?:announced|determined))$",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex NoLocation();

    public static bool InPerson(string title, string venue) =>
        !NoOuting().IsMatch(title) && !NoLocation().IsMatch(venue) && !NoOuting().IsMatch(venue);

    [GeneratedRegex(@"\b(1[89]|21)\s*\+|\badults?[ -]only\b|\bmust be (18|19|21)\b",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex AdultRestriction();

    public static bool AdultOnly(string name) => AdultRestriction().IsMatch(name);

    public static int AdultMinimum(string evidence)
    {
        var minimum = 18;
        foreach (Match match in AdultRestriction().Matches(evidence))
        {
            var number = match.Groups[1].Success ? match.Groups[1] : match.Groups[2];
            if (number.Success) minimum = Math.Max(minimum, int.Parse(number.Value, System.Globalization.CultureInfo.InvariantCulture));
        }
        return minimum;
    }
    [GeneratedRegex(@"\b(all[ -]ages|tous les âges|tous âges)\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex AllAgesPattern();

    public static bool AllAges(string name) => AllAgesPattern().IsMatch(name);

    // "All ages 12 and up" and "all ages, must be 19+" are not unrestricted.
    [GeneratedRegex(@"\b(?:ages?\s*[:(]?\s*\d|aged?\s+\d|\d{1,2}\s*(?:\+|years?\s+old|and (?:up|over|older))|under \d{1,2}\b|must be \d|no minors\b|age restricted\b)",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex AgeQualifier();

    public static bool AgeLimited(string text) => AdultOnly(text) || AgeQualifier().IsMatch(text);

    public static bool Unrestricted(string text) => AllAges(text) && !AgeLimited(text);
}
