using System.Globalization;
using System.Text.RegularExpressions;
using AngleSharp.Dom;
using Oggio.Application.Discovery;
using Oggio.Domain;
using static Oggio.Infrastructure.Discovery.Attendance;

namespace Oggio.Infrastructure.Discovery;

public sealed partial class MonthCalendar
{
    // A free open house can host several paid classes. Its registration
    // requirements, audience and duration cannot be inherited from the parent.
    private sealed record Classes(string Title, DateTimeOffset[] Starts, decimal Fee, string[] Topics);

    private const string LocalTime = @"(?:1[0-2]|0?[1-9]):[0-5][0-9] ?[ap]m";

    [GeneratedRegex(@"\b" + LocalTime + @"\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Times();

    [GeneratedRegex(@"\A[-–—•]?\s*(?<name>[\p{L}\p{N}][^:$]{1,119}):\s*" +
        @"(?<starts>" + LocalTime + @"(?:(?:,\s*|\s+(?:and|&|or)\s+)" + LocalTime + @"){0,5})" +
        @"\s*\((?<fee>\$\d{1,4}(?:\.\d{2})?) per child, advance (?:enrolment|enrollment|registration) required\)\z",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex ClassLine();

    private static TimeOnly? Hour(string stamp) =>
        TimeOnly.TryParseExact(stamp.Replace(" ", ""), ["h:mmtt", "hh:mmtt"], English, DateTimeStyles.None,
            out var time) ? time : null;

    private static string[] Lines(IElement p) => string.Concat(p.ChildNodes.Select(node =>
        node is IElement { LocalName: "br" } ? "\n" : node.TextContent.Replace('\n', ' ')))
        .Split('\n', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);

    private Classes? PaidClasses(Event e, IElement body)
    {
        var text = WordsIn(body);
        if (text.Count(c => c == '$') != 1 || Restrictions().IsMatch(text) || AgeLimited(text) ||
            e.Start.Offset != e.End.Offset ||
            body.QuerySelectorAll("p,li").Where(p => WordsIn(p).Contains('$')).ToArray() is not [var paragraph] ||
            paragraph.Closest("[hidden], [aria-hidden=true], del") != null ||
            paragraph.QuerySelector("[hidden], [aria-hidden=true], del, script, style") != null) return null;
        var lines = Lines(paragraph);
        if (lines.Length < 2 || lines[0] != e.Start.ToString("dddd, MMMM d", English) &&
            lines[0] != e.Start.ToString("dddd, MMMM d, yyyy", English) ||
            lines.Skip(1).Where(s => s.Length < 320 && s.Contains('$')).ToArray() is not [var line] ||
            ClassLine().Match(line) is not { Success: true } row ||
            TicketPrices.Read(row.Groups["fee"].Value) is not { } fee) return null;
        var name = row.Groups["name"].Value.Trim();
        var starts = new List<DateTimeOffset>();
        foreach (Match match in Times().Matches(row.Groups["starts"].Value))
        {
            if (Hour(match.Value) is not { } time) return null;
            var at = new DateTimeOffset(e.Start.Date + time.ToTimeSpan(), e.Start.Offset);
            if (at < e.Start || at >= e.End || starts.Count != 0 && at <= starts[^1]) return null;
            starts.Add(at);
        }
        if (starts.Count == 0 || !InPerson(name, e.Venue) || AgeLimited(name)) return null;
        // Other activities in the parent fair need not be part of this class.
        return new(name, [.. starts], fee.Minimum, topics.InFields([line]));
    }

    public bool MayNeedCompanion(CalendarLink link) => link is Card { CheckClasses: true };

    public async Task<Listing[]> Sessions(Source detail, CalendarLink link, string content, Func<Uri, Task<string>> read)
    {
        if (link is not Card { CheckClasses: true } card || detail.Url != card.Url ||
            detail.Series?.Companion is not { Approved: true } other) return [];
        using var page = CalendarIndex.Canonical(content, detail.Url);
        if (Details(detail, card, page) is not { } body) return [];
        if (!WordsIn(body).Contains('$')) return Single(detail, card, body);
        var e = card.Summary;
        if (PaidClasses(e, body) is not { } classes ||
            OtherEvent(other, e, await read(other.Url)) is not { } match ||
            ConfirmClasses(match, e, classes, detail.Zone, await read(match.Url)) is not { } terms) return [];

        var category = string.Join(", ", classes.Topics.Union(terms.Topics).Prepend("Class"));
        var result = new List<Listing>();
        foreach (var start in classes.Starts)
        {
            var end = start.AddMinutes(terms.Minutes);
            if (end > e.End || result.Count > 0 && start < result[^1].End ||
                Facts.Make(detail, classes.Title, e.Venue, null, start, end, e.Lat, e.Lon,
                    min: terms.Low, max: terms.High) is not { } item) return [];
            result.Add(item with
            {
                Audience = $"Ages {terms.Low}–{terms.High}, advance registration required",
                Provider = detail.Url.IdnHost, ChildRequired = true, Category = category,
                TicketQuote = new(classes.Fee, classes.Fee, "per child"),
                Corroboration = new(match.Url.AbsoluteUri, e.Title)
            });
        }
        return [.. result];
    }
}
