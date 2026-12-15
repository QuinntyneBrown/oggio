using System.Globalization;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using AngleSharp.Dom;
using Oggio.Application.Discovery;
using Oggio.Domain;
using static Oggio.Infrastructure.Discovery.Attendance;

namespace Oggio.Infrastructure.Discovery;

// A date-only Event is not a set of timed occurrences. Expand it only
// when the same publisher gives a daily schedule in the visible answer
// and in the structured question, at the reviewed street address.
public sealed partial class LocalSchemaAdapter
{
    private static IEnumerable<Listing> DailyAnswers(Source source, IDocument page,
        IEnumerable<SchemaAdapter.ScheduledEvent> events)
    {
        if (CalendarIndex.Restricted(page) || page.QuerySelector("base") != null) yield break;
        foreach (var (item, name, place, _, low, high) in events)
        {
            if (!CalendarDate(item["startDate"], out var first) ||
                !CalendarDate(item["endDate"], out var last) ||
                last < first || last.DayNumber - first.DayNumber >= 62 ||
                low != 0 || high != 120 || item["eventSchedule"] != null || item["offers"] != null ||
                item["subEvent"] != null || item["previousStartDate"] != null || item["audience"] != null ||
                item["eventStatus"] == null || item["eventAttendanceMode"] == null ||
                item["mainEntityOfPage"]?.ToString() != source.Url.AbsoluteUri ||
                item["description"]?.ToString() is not { Length: > 0 and <= 2048 } summary ||
                place["name"]?.ToString() is not { } venue || !source.Venues.TryGetValue(venue, out var point) ||
                point.Street is not { Length: > 0 } street || place["address"] is not JsonObject address ||
                address["streetAddress"]?.ToString() != street || place["geo"] != null ||
                VisibleAnswer(page, item, name, summary, source.Url) is not { } anchor ||
                !InPerson(summary, venue) || !AllAges(summary) && !FamilyInvitation().IsMatch(summary)) continue;

            var range = first.ToString("dddd, MMMM d, yyyy", CultureInfo.InvariantCulture) + " to " +
                last.ToString("dddd, MMMM d, yyyy", CultureInfo.InvariantCulture);
            var prefix = $"From {range}, from ";
            if (!summary.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)) continue;
            var times = DailyHours().Match(summary, prefix.Length);
            var addressText = $"{venue}, {street}";
            var tail = summary[(times.Index + times.Length)..];
            var midnight = times.Groups[2].Value.Equals("midnight", StringComparison.OrdinalIgnoreCase);
            if (!times.Success || !tail.StartsWith(addressText, StringComparison.Ordinal) ||
                tail.Length > addressText.Length && tail[addressText.Length] is not (' ' or '.') ||
                ChangedHours().IsMatch(tail[addressText.Length..]) ||
                !Clock(times.Groups[1].Value, out var opens) ||
                !Clock(times.Groups[2].Value, out var closes) || closes <= opens && !midnight) continue;
            for (var number = first.DayNumber; number <= last.DayNumber; number++)
            {
                var day = DateOnly.FromDayNumber(number);
                DateTimeOffset? At(TimeOnly time) => Facts.ParseDate(
                    day.ToDateTime(time).ToString("s", CultureInfo.InvariantCulture), source.Zone);
                if (At(opens) is not { } start) continue;
                var end = midnight ? Facts.NextMidnight(start, source.Zone) : At(closes);
                if (Facts.Make(source, name, venue, anchor, start, end) is { } entry)
                    yield return entry with { Provider = source.Url.Host, Audience = "Family" };
            }
        }
    }

    private static string? VisibleAnswer(IDocument page, JsonObject item, string title, string summary, Uri home)
    {
        if (item.Parent is not JsonArray graph ||
            graph.OfType<JsonObject>().Count(x => x["name"]?.ToString() == title) != 1 ||
            graph.OfType<JsonObject>().Where(x => x["@type"]?.ToString() == "FAQPage").Take(2).ToArray()
                is not [var faq] || faq["mainEntity"] is not JsonArray questions ||
            item["url"]?.ToString() is not { } url || !Facts.PublicLink(url)) return null;

        var candidates = questions.OfType<JsonObject>().Where(q => q["@type"]?.ToString() == "Question" &&
            q["name"]?.ToString() is { } heading && (heading.Equals($"When is the {title}?", StringComparison.OrdinalIgnoreCase) ||
                heading.Equals($"When is {title}?", StringComparison.OrdinalIgnoreCase)));
        if (candidates.Take(2).ToArray() is not [var question] ||
            question["acceptedAnswer"] is not JsonObject answer || answer["@type"]?.ToString() != "Answer" ||
            answer["text"]?.ToString() is not { Length: <= 3072 } detail ||
            !(detail == summary || detail.StartsWith(summary + " ", StringComparison.Ordinal)) ||
            question["@id"]?.ToString() is not { } id || !id.StartsWith(home.AbsoluteUri + "#", StringComparison.Ordinal))
            return null;
        var fragment = id[(home.AbsoluteUri.Length + 1)..];
        const string hidden = "[hidden],[aria-hidden=true],template,del,s,strike,[style]";
        if (fragment.Length is < 1 or > 100 || !fragment.All(c => char.IsAsciiLetterOrDigit(c) || c is '-' or '_') ||
            page.QuerySelectorAll($"[id='{fragment}']") is not [var block] || block.Closest("main") == null ||
            block.Closest(hidden) != null || block.QuerySelectorAll(hidden).Any(n => n.LocalName != "svg" || WordsIn(n) != "") ||
            block.QuerySelectorAll("h2,h3,h4") is not [var heading] || WordsIn(heading) != question["name"]!.ToString() ||
            block.QuerySelector("p") is not { } text || WordsIn(text) != summary ||
            block.QuerySelectorAll("a[href]").Select(n => n.GetAttribute("href")).Distinct().ToArray() is not [var href] ||
            href != url) return null;
        var evidence = WordsIn(block) + " " + detail;
        return Unavailable(evidence) || AgeLimited(evidence) || !InPerson(evidence, title) || LimitedAudience().IsMatch(evidence) ||
            ChangedHours().IsMatch(evidence.Replace(summary, " ", StringComparison.Ordinal)) ? null : "#" + fragment;
    }

    private static bool CalendarDate(JsonNode? value, out DateOnly date) =>
        DateOnly.TryParseExact(value?.ToString(), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out date);

    private static bool Clock(string value, out TimeOnly time)
    {
        if (value.Equals("noon", StringComparison.OrdinalIgnoreCase)) { time = new(12, 0); return true; }
        if (value.Equals("midnight", StringComparison.OrdinalIgnoreCase)) { time = default; return true; }
        return TimeOnly.TryParseExact(value.Replace(".", ""), ["h tt", "h:mm tt"],
            CultureInfo.InvariantCulture, DateTimeStyles.None, out time);
    }

    private const string Hour = @"(noon|midnight|[0-9]{1,2}(?::[0-9]{2})? [ap]\.?m\.?)";
    [GeneratedRegex(@"\G" + Hour + " to " + Hour + " daily, at ", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex DailyHours();

    [GeneratedRegex(@"\b(?:bring (?:the |your )?(?:whole )?family|families (?:are )?welcome|family[- ]friendly)\b",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex FamilyInvitation();

    [GeneratedRegex(@"\b(?:not (?:a |to )?(?:bring|family|for|all)|no (?:kids|children|minors)|" +
        @"must be|minimum age|restricted to|unaccompanied|adults? only)\b",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex LimitedAudience();

    [GeneratedRegex(@"\b(?:except(?:ions?)?|excluding|closed|closures?|blackouts?|hours vary|weekends?|weekdays?|changes?|instead|" +
        @"nights? off|no (?:show|event|performance|session)|unavailable|cancelled|rescheduled|reduced hours|" +
        @"(?:jan|feb|mar|apr|may|jun|jul|aug|sep|oct|nov|dec)[a-z]*\.? \d{1,2}|" +
        @"opens?|closes?|until|through|midnight|noon|monday|tuesday|wednesday|thursday|friday|saturday|sunday)\b|" +
        @"\b\d{4}-\d\d-\d\d\b|\b\d{1,2}(?::\d\d|\s*[ap]\.?m\b)", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex ChangedHours();
}
