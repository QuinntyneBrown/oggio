using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using AngleSharp.Dom;
using Oggio.Application.Discovery;
using static Oggio.Infrastructure.Discovery.Attendance;

namespace Oggio.Infrastructure.Discovery;

public sealed partial class MonthCalendar
{
    private sealed record Candidate(Uri Url, string Title, string Address, string Host);
    private sealed record ClassTerms(int Minutes, int Low, int High, string[] Topics);

    [GeneratedRegex(@"[\p{L}\p{N}]+")]
    private static partial Regex Tokens();

    private static bool SameEventName(string title, string other)
    {
        static string[] Words(string name) =>
            [.. Tokens().Matches(name.ToUpperInvariant()).Select(m => m.Value)];
        var a = Words(title);
        var b = Words(other);
        if (a.SequenceEqual(b)) return a.Length != 0;
        if (a.Length < 2 || a.Length != b.Length) return false;
        var differences = a.Zip(b).Where(pair => pair.First != pair.Second).ToArray();
        return differences is [var difference] && difference.First.Length >= 4 && difference.Second.Length >= 4 &&
            (difference.First == difference.Second + "S" || difference.Second == difference.First + "S");
    }

    private static Candidate? SameEvent(Event e, SchemaAdapter.ScheduledEvent row, Uri url)
    {
        var data = row.Data;
        if (Field(data["url"]) != url.AbsoluteUri || Field(data["@type"]) != "Event" ||
            Field(data["name"]) is not { Length: > 0 and <= 240 } title || !SameEventName(e.Title, title) ||
            Field(data["eventStatus"]) != "https://schema.org/EventScheduled" ||
            Field(data["eventAttendanceMode"]) != "https://schema.org/OfflineEventAttendanceMode" ||
            data["organizer"] is not JsonArray { Count: 1 } hosts || hosts[0] is not JsonObject host ||
            Field(host["@type"]) != "Organization" || Field(host["name"]) is not { Length: > 1 and <= 240 } name ||
            !(e.Venue.Equals(name, StringComparison.OrdinalIgnoreCase) ||
                e.Venue.Equals(name + " Inc.", StringComparison.OrdinalIgnoreCase)) ||
            Field(row.Location["@type"]) is not ("place" or "Place") ||
            Field(row.Location["name"]) is not { Length: > 0 and <= 320 } street ||
            !street.StartsWith($"{e.Street}, {e.City},", StringComparison.OrdinalIgnoreCase) ||
            row.Location["address"] is not JsonObject address || Field(address["addressLocality"]) != e.City ||
            row.Location["geo"] is not JsonObject coordinates ||
            !Coordinate(coordinates["latitude"], out var lat) || !Coordinate(coordinates["longitude"], out var lon) ||
            Math.Abs(lat - e.Lat) > .002 || Math.Abs(lon - e.Lon) > .002) return null;
        return new(url, title, street, name);
    }

    private static Candidate? OtherEvent(CompanionCalendar other, Event e, string html)
    {
        using var page = CalendarIndex.Canonical(html, other.Url);
        var events = SchemaAdapter.Scheduled(page).ToLookup(x => Field(x.Data["url"]), StringComparer.Ordinal);
        var day = e.Start.ToString("yyyy-MM-dd", English);
        var matches = new List<Candidate>();
        foreach (var (url, _, link) in CalendarIndex.Links(page, other.Url, other.Url, other.DetailPath))
        {
            if (url.Query.Length != 0 || link.ParentElement is not { } row ||
                !row.ClassList.Contains("sh-eventcard-body") || UnavailableIn(row) ||
                link.Closest("[hidden], [aria-hidden=true], del") != null ||
                link.QuerySelectorAll("h3.sh-event-title") is not [var title] ||
                events[url.AbsoluteUri].ToArray() is not [var entry] ||
                Field(entry.Data["startDate"]) != day || Field(entry.Data["endDate"]) != day ||
                SameEvent(e, entry, url) is not { } match || WordsIn(title) != match.Title ||
                row.QuerySelectorAll("small.sh-event-date") is not [var when] ||
                !WordsIn(when).Equals(e.Start.ToString("ddd, dd MMM 'at' hh:mm tt", English), StringComparison.OrdinalIgnoreCase) ||
                row.QuerySelectorAll("small.sh-event-meta:not(.sh-event-date)") is not [var address] ||
                WordsIn(address) != match.Address) continue;
            matches.Add(match);
        }
        return matches is [var result] ? result : null;
    }

    [GeneratedRegex(@"\b(\d{1,3})[- ]minutes?\b", RegexOptions.CultureInvariant | RegexOptions.IgnoreCase)]
    private static partial Regex Duration();

    [GeneratedRegex(@"(\$\d{1,4}(?:\.\d{2})?) per (?:class|child)\b",
        RegexOptions.CultureInvariant | RegexOptions.IgnoreCase)]
    private static partial Regex Fee();

    private ClassTerms? ConfirmClasses(Candidate match, Event e, Classes classes, string zone, string html)
    {
        using var page = CalendarIndex.Canonical(html, match.Url);
        if (SchemaAdapter.Scheduled(page).ToArray() is not [var row] || SameEvent(e, row, match.Url) != match ||
            Time(row.Data["startDate"], zone) != e.Start || Time(row.Data["endDate"], zone) != e.End ||
            Field(row.Data["description"]) is not { Length: > 0 and <= 2048 } preview || Unavailable(preview) ||
            page.QuerySelectorAll(".sh-ev-card h1") is not [var title] || WordsIn(title) != match.Title ||
            page.QuerySelectorAll(".sh-ev-host .nm") is not [var host] || WordsIn(host) != match.Host ||
            page.QuerySelectorAll(".sh-ev-when") is not [var when] ||
            !WordsIn(when).Equals(e.Start.ToString("ddd MMM dd yyyy 'at' hh:mm tt", English) +
                e.End.ToString(" 'to' hh:mm tt 'UTC'zzz", English), StringComparison.OrdinalIgnoreCase) ||
            page.QuerySelectorAll("article.sh-ev-article") is not [var article] ||
            article.Closest("[hidden], [aria-hidden=true], del") != null || UnavailableIn(article) ||
            article.QuerySelectorAll(".sh-ev-venue") is not [var place] || WordsIn(place) != match.Address) return null;
        // Ignore the venue, unrelated links, ads and suggested events. The
        // programme itself appears as text nodes separated by line breaks.
        var text = string.Join(' ', article.ChildNodes.OfType<IText>().Select(t => t.Data.Trim())).Trim();
        if (text.Length is 0 or > 8192 || !InPerson(text, e.Venue) || !InPerson(preview, e.Venue) ||
            text.Count(c => c == '$') != 1 || Fee().Matches(text) is not [var fee] ||
            TicketPrices.Read(fee.Groups[1].Value)?.Minimum != classes.Fee ||
            Duration().Matches(text) is not [var duration] || Duration().Matches(preview) is not [var hint] ||
            hint.Value != duration.Value || !int.TryParse(duration.Groups[1].Value, out var minutes) ||
            minutes is < 10 or > 240 || Audience(e, text) is not { } ages || ages.Max >= 18 ||
            Audience(e, preview) != ages || row.MinAge > ages.Min || row.MaxAge < ages.Max ||
            !Times().Matches(text).Select(m => Hour(m.Value))
                .SequenceEqual(classes.Starts.Select(t => (TimeOnly?)TimeOnly.FromDateTime(t.DateTime)))) return null;
        return new(minutes, ages.Min, ages.Max, topics.InFields([text]));
    }
}
