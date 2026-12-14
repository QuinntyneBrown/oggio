using System.Globalization;
using System.Text.RegularExpressions;
using AngleSharp.Dom;
using AngleSharp.Html.Parser;
using Oggio.Application.Discovery;
using Oggio.Domain;

namespace Oggio.Infrastructure.Discovery;

// Read visible, dated session groups. No scripts, calendar downloads or
// requests to booking systems. Venue consent and coordinates come from Source.
public sealed partial class DropInCalendar : IEventAdapter
{
    public string Format => "local-drop-in";
    public IEnumerable<Listing> Parse(Source source, string content) => Read(source, content).Listings;

    public (IEnumerable<Listing> Listings, DateTimeOffset? GeneratedAt) Read(Source source, string content)
    {
        if (!content.Contains("</html>", StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException("Incomplete drop-in schedule.");
        using var page = new HtmlParser().ParseDocument(content);
        var stamp = Text(page.QuerySelector(".trust b"));
        const string label = "Last checked: ";
        if (CalendarIndex.Restricted(page) || !stamp.StartsWith(label, StringComparison.Ordinal) ||
            !DateOnly.TryParseExact(stamp[label.Length..], "yyyy-MM-dd", CultureInfo.InvariantCulture,
                DateTimeStyles.None, out var checkedDay) ||
            Facts.ParseDate(stamp[label.Length..] + "T00:00", source.Zone) is not { } generated)
            throw new InvalidDataException("Restricted or undated drop-in schedule.");

        var heading = Text(page.QuerySelector("h1"));
        var sections = page.QuerySelectorAll("section.day[id^='d-']");
        if (sections.Length == 0) throw new InvalidDataException("Missing drop-in dates.");
        var items = new List<Listing>();
        foreach (var section in sections)
        {
            var date = section.Id![2..];
            if (!DateOnly.TryParseExact(date, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var day) ||
                day.DayNumber - checkedDay.DayNumber is < 0 or > 30) continue;
            foreach (var row in section.QuerySelectorAll("li.session"))
                if (Session(source, row, heading, date) is { } session) items.Add(session);
        }
        return (items, generated);
    }

    private static Listing? Session(Source source, IElement row, string heading, string date)
    {
        if (row.QuerySelector(".s-title") is not { } titleNode ||
            row.QuerySelector(".s-meta") is not { } meta ||
            row.QuerySelector("a.s-go[href]") is not { } go || !Facts.PublicLink(go.GetAttribute("href")) ||
            Attendance.Unavailable(Text(row))) return null;
        var title = string.Concat(titleNode.ChildNodes.OfType<IText>().Select(n => n.Data)).Trim();
        var tag = Text(titleNode.QuerySelector(".tag"));
        var venue = meta.QuerySelector(".venue") is { } place ? Text(place) : heading;
        if (!source.Venues.ContainsKey(venue) || Attendance.Unavailable(title) || Attendance.AdultOnly(title)) return null;
        var fields = Text(meta).Split('·', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)
            .Where(value => value != venue).ToArray();
        if (Band(tag, fields) is not { } audience) return null;
        var times = row.QuerySelectorAll(".s-time bdi");
        if (times.Length != 2) return null;
        DateTimeOffset? At(IElement element) =>
            TimeOnly.TryParseExact(Text(element), "h:mm tt", CultureInfo.InvariantCulture, DateTimeStyles.None, out var t)
                ? Facts.ParseDate(date + "T" + t.ToString("HH:mm", CultureInfo.InvariantCulture), source.Zone) : null;

        var link = source.Url.AbsoluteUri + "#d-" + date;
        var listing = Facts.Make(source, title, venue, link, At(times[0]), At(times[1]),
            price: fields.Contains("Free") ? 0 : null, min: audience.Low, max: audience.High);
        return listing == null ? null : listing with
        {
            Provider = source.Url.Host, Audience = audience.Label, ChildRequired = audience.High < 18,
            Category = row.ClassList.Contains("cat-library") ? "Library" : "Drop-in"
        };
    }

    private static string Text(IElement? node) =>
        string.Join(' ', (node?.TextContent ?? "").Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));

    [GeneratedRegex(@"\A(?:Ages (?<low>\d{1,2}) to (?<high>\d{1,2})|" +
        @"(?:Birth|(?<months>\d{1,2}) months) to (?<high>\d{1,2}) (?<unit>months|years)|" +
        @"(?<months>\d{1,2}) to (?<high>\d{1,2}) (?<unit>months))\z")]
    private static partial Regex Ages();

    private static (int Low, int High, string Label)? Band(string tag, string[] fields)
    {
        var detail = fields.Where(v => v != "Free").ToArray();
        if (detail.Length == 0 && tag == "All ages") return (0, 120, tag);
        if (tag is not ("Family" or "Kids") || detail.Length != 1) return null;
        var match = Ages().Match(detail[0]);
        if (!match.Success) return null;
        int Number(string field) => match.Groups[field].Success
            ? int.Parse(match.Groups[field].Value, CultureInfo.InvariantCulture) : 0;
        // Include only full age years when the family supplies ages in years.
        var low = Math.Max(Number("low"), (Number("months") + 11) / 12);
        var high = match.Groups["unit"].Value == "months" ? Number("high") / 12 - 1 : Number("high");
        return low <= high && high <= 17 ? (low, high, detail[0]) : null;
    }
}
