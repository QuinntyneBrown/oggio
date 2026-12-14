using System.Globalization;
using System.Text.Json;
using AngleSharp.Dom;

namespace Oggio.Infrastructure.Discovery;

// Do not turn a festival or exhibition's full run into a daily recurrence.
// Use the explicitly published rows, including closures and irregular times.
public static class PublishedSessions
{
    public static (DateTimeOffset Start, DateTimeOffset End)[] Read(IDocument page, string zone,
        DateTimeOffset from, DateTimeOffset through)
    {
        static string Text(IElement? element) => string.Join(' ',
            (element?.TextContent ?? "").Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
        var heading = page.QuerySelectorAll("h2, h3").Where(h =>
            Text(h).TrimEnd(':').Equals("Additional Dates & Times", StringComparison.OrdinalIgnoreCase)).Take(2).ToArray();
        if (heading.Length != 1 || heading[0].NextElementSibling is not { LocalName: "ul" } list) return [];
        var visible = list.Children.Where(c => c.LocalName == "li").ToArray();
        if (visible.Length == 0 || visible.Any(Attendance.UnavailableIn)) return [];
        var labels = visible.Select(item => Text(item.Children.LastOrDefault(c => c.LocalName == "span"))).ToArray();
        var clock = TimeZoneInfo.FindSystemTimeZoneById(zone);
        var matches = new List<(DateTimeOffset Start, DateTimeOffset End)>();
        foreach (var record in CalendarFrames.Read(page, "rows"))
        foreach (var rows in Groups(record))
        {
            if (rows.GetArrayLength() < labels.Length || rows.GetArrayLength() > 512 ||
                !labels.Select((value, i) => value == rows[i].Field("label")).All(matched => matched)) continue;
            if (matches.Count > 0) return []; // conflicting schedules
            foreach (var row in rows.EnumerateArray())
            {
                if (row.Field("key") is not { Length: 41 } key || key[19..21] != "Z-" || key[^1] != 'Z' ||
                    Facts.ParseDate(key[..20], zone) is not { } start || Facts.ParseDate(key[21..], zone) is not { } end ||
                    start < from || end > through || end <= start || end - start > TimeSpan.FromHours(24)) return [];
                var local = TimeZoneInfo.ConvertTime(start, clock);
                var finish = TimeZoneInfo.ConvertTime(end, clock);
                var label = FormattableString.Invariant($"{local:ddd MMM d, h:mmtt} – {finish:ddd MMM d, h:mmtt}");
                if (!label.Equals(row.Field("label"), StringComparison.OrdinalIgnoreCase) ||
                    local.ToString("MMM", CultureInfo.InvariantCulture) != row.Field("month") ||
                    local.ToString("dd", CultureInfo.InvariantCulture) != row.Field("day")) return [];
                matches.Add((start, end));
            }
        }
        return matches.DistinctBy(m => m.Start).Count() == matches.Count ? [.. matches.OrderBy(m => m.Start)] : [];
    }

    private static IEnumerable<JsonElement> Groups(JsonElement node)
    {
        if (node.ValueKind == JsonValueKind.Object)
        {
            foreach (var property in node.EnumerateObject())
                if (property.NameEquals("rows") && property.Value.ValueKind == JsonValueKind.Array)
                    yield return property.Value;
                else
                    foreach (var child in Groups(property.Value)) yield return child;
        }
        else if (node.ValueKind == JsonValueKind.Array)
            foreach (var item in node.EnumerateArray())
                foreach (var child in Groups(item)) yield return child;
    }
}
