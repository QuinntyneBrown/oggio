using System.Globalization;
using System.Text.RegularExpressions;
using AngleSharp.Dom;
using AngleSharp.Html.Parser;
using Oggio.Application.Discovery;
using Oggio.Domain;

namespace Oggio.Infrastructure.Discovery;

public sealed partial class LocalSchemaAdapter
{
    [GeneratedRegex(@"\bwill be cancell?ed if\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex ConditionalCancellation();

    [GeneratedRegex(@"\bages? (?<low>[0-9]{1,2})(?:\s*\+|\s*(?:to|[-–])\s*(?<high>[0-9]{1,2})\b)",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Ages();

    [GeneratedRegex(@"\b(?:whole family|families welcome|family[ -]friendly)\b",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Families();

    [GeneratedRegex(@"\$\s*\d+(?:\.\d\d)?\s*\+(?=\s*(?:HST|GST|tax(?:es)?|fees?)\b)",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex PriceBeforeTax();

    [GeneratedRegex(@"(?:[.?!] )(?<other>(?:looking for|interested in|prefer|want) [^?.!]{1,140}\? (?:check out|see|try|visit) )$",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Suggestion();

    [GeneratedRegex(@"\b(?:not (?:suitable )?(?:for )?(?:all ages|children|kids|families)|no children|adults? only|(?:must be|restricted to|under the age of) (?:over |at least )?\d)",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Restriction();

    private static string AgeText(Source source, IElement content)
    {
        // Keep all actual restrictions. A separate rate table can cover
        // parents and siblings outside the recommended age range.
        var copy = (IElement)content.Clone(true);
        foreach (var table in copy.QuerySelectorAll("table"))
        {
            var rows = table.QuerySelectorAll("tr");
            if (rows.Length > 1 && Attendance.WordsIn(rows[0]).StartsWith("Age Fee", StringComparison.OrdinalIgnoreCase) &&
                rows.Skip(1).All(row => row.QuerySelectorAll("td,th") is [_, var price] &&
                    !Restriction().IsMatch(Attendance.WordsIn(row)) && (Attendance.WordsIn(price).StartsWith('$') ||
                    Attendance.WordsIn(price).StartsWith("Free", StringComparison.OrdinalIgnoreCase)))) table.Remove();
        }
        // A final invitation to a different, linked programme isn't an
        // additional age restriction on this one.
        foreach (var paragraph in copy.QuerySelectorAll("p"))
        {
            if (paragraph.QuerySelectorAll("a[href]") is not [var link] ||
                !Uri.TryCreate(source.Url, link.GetAttribute("href"), out var url) ||
                !Facts.PublicLink(url.AbsoluteUri) || url.IdnHost != source.Url.IdnHost ||
                url.AbsolutePath == source.Url.AbsolutePath ||
                !url.AbsolutePath.StartsWith(source.DetailPath!, StringComparison.Ordinal)) continue;
            var words = Attendance.WordsIn(paragraph).TrimEnd('.', ' ');
            var title = Attendance.WordsIn(link);
            if (title.Length == 0 || !words.EndsWith(title, StringComparison.Ordinal)) continue;
            var prompt = Suggestion().Match(words[..^title.Length]);
            if (prompt.Success) paragraph.TextContent = words[..prompt.Groups["other"].Index];
        }
        return PriceBeforeTax().Replace(Attendance.WordsIn(copy), "");
    }

    private static (int Low, int High)? Audience(string text)
    {
        if (Attendance.AdultOnly(text) || Restriction().IsMatch(text)) return null;
        var matches = Ages().Matches(text);
        if (matches.Count == 0)
            return !Attendance.AgeLimited(text) && (Attendance.AllAges(text) || Families().IsMatch(text)) ?
                (0, 120) : null;
        if (matches.Count != 1 || Attendance.AgeLimited(Ages().Replace(text, ""))) return null;
        var low = int.Parse(matches[0].Groups["low"].Value, CultureInfo.InvariantCulture);
        var upper = matches[0].Groups["high"];
        var high = upper.Success ? int.Parse(upper.Value, CultureInfo.InvariantCulture) : 120;
        return low < 18 && high >= low ? (low, high) : null;
    }

    private static DateTimeOffset? LocalStamp(string? text, string zone) =>
        text is { Length: 19 } && text[10] == ' ' ? Facts.ParseDate(text[..10] + "T" + text[11..], zone) : null;

    private static string? Field(IElement sidebar, string heading)
    {
        var labels = sidebar.QuerySelectorAll("h3").Where(x => Attendance.WordsIn(x) == heading).ToArray();
        return labels is [var label] && label.NextElementSibling is { } value ? Attendance.WordsIn(value) : null;
    }

    private Listing? Programme(Source source, IDocument page)
    {
        if (CalendarIndex.Restricted(page) ||
            page.QuerySelectorAll("link[rel=canonical]") is not [var canonical] ||
            canonical.GetAttribute("href") != source.Url.AbsoluteUri ||
            page.QuerySelectorAll(".wpem-event-title h3") is not [var heading] ||
            page.QuerySelectorAll(".wpem-single-event-body-content") is not [var content] ||
            page.QuerySelectorAll(".wpem-single-event-sidebar-info") is not [var side] ||
            page.QuerySelectorAll(".wpem-venue-name") is not [var venue] ||
            side.QuerySelectorAll(".wpem-event-date-time-text") is not [var begins, var ends] ||
            CalendarIndex.DisplayedTime(Attendance.WordsIn(begins), source.Zone) is not { } start ||
            CalendarIndex.DisplayedTime(Attendance.WordsIn(ends), source.Zone) is not { } end ||
            Field(side, "Location") is not { } address || !source.Venues.TryGetValue(address, out var place) ||
            place.Name != Attendance.WordsIn(venue) || Field(side, "Entry Fee") is not { } fee ||
            !fee.StartsWith("Ticket Price: ", StringComparison.Ordinal) || Attendance.UnavailableIn(side)) return null;
        var scheduled = SchemaAdapter.Scheduled(page, allowCapitalLocation: true).Take(2).ToArray();
        if (scheduled is not [var entry] || entry.Name != Attendance.WordsIn(heading) ||
            entry.Location["@type"]?.ToString() != "Place" || entry.Location["name"]?.ToString() != address ||
            entry.Location["address"]?.ToString() != address ||
            entry.Data["eventStatus"]?.ToString() != "EventScheduled" ||
            entry.Data["eventAttendanceMode"]?.ToString() != "OfflineEventAttendanceMode" ||
            entry.Data["url"] is { } provided && provided.ToString() != source.Url.AbsoluteUri ||
            LocalStamp(entry.Data["startDate"]?.ToString(), source.Zone) != start ||
            LocalStamp(entry.Data["endDate"]?.ToString(), source.Zone) != end ||
            entry.Data["description"]?.ToString() is not { Length: > 0 and <= 32768 } html) return null;
        using var summary = new HtmlParser().ParseDocument(html);
        var text = Attendance.WordsIn(content);
        if (text.Length == 0 || summary.Body == null || Attendance.WordsIn(summary.Body) != text ||
            Attendance.Unavailable(ConditionalCancellation().Replace(text, "")) ||
            !Attendance.InPerson(text, address) ||
            Audience(entry.Name + " " + AgeText(source, content)) is not { } audience) return null;
        var free = fee == "Ticket Price: Free";
        if (!free && !fee.Contains('$') || free && text.Contains('$') ||
            entry.Price is { } price && (price == 0) != free) return null;
        var min = Math.Max(entry.MinAge, audience.Low);
        var max = Math.Min(entry.MaxAge, audience.High);
        if (min >= 18 || Facts.Make(source, entry.Name, address, null, start, end,
            price: free ? 0 : entry.Price, min: min, max: max) is not { } item) return null;
        var ages = max < 120 ? $"Ages {min}–{max}" : min > 0 ? $"Ages {min}+" : "Family programme";
        var topics = activities?.InFields(content.QuerySelectorAll("p,li").Select(Attendance.WordsIn).Prepend(text)) ?? [];
        return item with
        {
            Audience = ages + (free ? " · check registration" : " · check ticket prices"),
            TicketQuote = free || entry.Price != null ? null : TicketPrices.Read(fee["Ticket Price: ".Length..]),
            Provider = source.Url.IdnHost, ChildRequired = max < 18,
            Category = topics.Length == 0 ? null : string.Join(", ", topics)
        };
    }
}
