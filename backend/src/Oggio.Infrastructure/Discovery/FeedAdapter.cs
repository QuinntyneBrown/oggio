using System.Net;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using AngleSharp.Html.Parser;
using Oggio.Application.Discovery;
using Oggio.Domain;

namespace Oggio.Infrastructure.Discovery;

public sealed partial class FeedAdapter : IEventAdapter
{
    public string Format => "rss";
    public IEnumerable<Listing> Parse(Source source, string content)
    {
        if (source.Managed && content.Contains("<!DOCTYPE", StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException("Unsupported XML declarations.");
        var xml = XDocument.Parse(content.Trim());
        if (source.Managed && xml.Root?.Name.LocalName is not ("rss" or "feed"))
            throw new InvalidDataException("Unsupported feed.");
        var parser = new HtmlParser();
        foreach (var item in xml.Descendants().Where(e => e.Name.LocalName is "item" or "entry"))
        {
            XElement? Field(string name) => item.Elements().FirstOrDefault(e => e.Name.LocalName.Equals(name, StringComparison.OrdinalIgnoreCase));
            var link = Field("link");
            var url = link?.Attribute("href")?.Value ?? link?.Value;
            var name = WebUtility.HtmlDecode(Field("title")?.Value);
            if (Attendance.Unavailable(name)) continue;
            var start = Facts.ParseDate(Field("startdate")?.Value ?? Field("when")?.Attribute("startTime")?.Value, source.Zone);
            var end = Facts.ParseDate(Field("enddate")?.Value ?? Field("when")?.Attribute("endTime")?.Value, source.Zone);
            var venue = Field("location")?.Value ?? Field("where")?.Attribute("valueString")?.Value;
            if (start == null && source.Region == "Ottawa" && Field("description") is { } description)
            {
                using var html = parser.ParseDocument(description.Value);
                var date = html.QuerySelector(".date-display-single")?.TextContent;
                var text = html.Body?.TextContent;
                if (date == null || text == null || Audience(text) is not { } audience ||
                    Facts.ParseDate(date, source.Zone) is not { } at) continue;
                venue = text.Split(date).Last().Trim();
                if (Facts.Make(source, name, venue, url, at, Facts.NextMidnight(at, source.Zone),
                    min: audience.Min, max: audience.Max, unknownEnd: true) is { } listing)
                    yield return listing with
                    {
                        Provider = "Ottawa Public Library",
                        Category = "Library",
                        Audience = audience.Label,
                        ChildRequired = audience.Max < 18 || name!.Contains("storytime", StringComparison.OrdinalIgnoreCase)
                    };
                continue;
            }
            if (Facts.Make(source, name, venue, url, start, end) is { } result) yield return result;
        }
    }

    // Read explicit audience facts only. Never keep the publisher's free-form description.
    [GeneratedRegex(@"\bages?\s+(\d{1,2})\s*(?:[-–]\s*(\d{1,2})\b|\+)", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Ages();

    [GeneratedRegex(@"\b(for adults|adult program|adults only)\b|\b18\+", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Adults();

    private static (int Min, int Max, string Label)? Audience(string text)
    {
        if (text.Contains("months", StringComparison.OrdinalIgnoreCase) || text.Contains("registration is full", StringComparison.OrdinalIgnoreCase))
            return null;
        if (Adults().IsMatch(text)) return (18, 120, "Adults");
        var ages = Ages().Matches(text);
        if (ages.Count == 0) return Attendance.AllAges(text) ? (0, 120, "All ages") : null;
        if (ages.Count > 1 || !int.TryParse(ages[0].Groups[1].Value, out var min) || min > 18) return null;
        if (!ages[0].Groups[2].Success) return (min, 120, $"Ages {min}+");
        if (!int.TryParse(ages[0].Groups[2].Value, out var max)) return null;
        return max >= min ? (min, max, $"Ages {min}–{max}") : null;
    }
}
