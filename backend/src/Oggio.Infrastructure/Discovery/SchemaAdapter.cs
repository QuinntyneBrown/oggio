using Oggio.Application.Discovery;
using Oggio.Domain;
using System.Text.Json.Nodes;
using System.Text.Json;
using System.Globalization;
using AngleSharp.Dom;
using AngleSharp.Html.Parser;
namespace Oggio.Infrastructure.Discovery;

public class SchemaAdapter : IEventAdapter
{
    public string Format => "jsonld";

    public IEnumerable<Listing> Parse(Source source, string content)
    {
        using var html = new HtmlParser().ParseDocument(content);
        if (source.Managed && (NoIndex(html) || html.QuerySelector("script[type='application/ld+json']") == null))
            throw new InvalidDataException("Missing structured data.");
        if (NoIndex(html)) yield break;
        foreach (var item in Events(source, html)) yield return item;
    }

    internal static bool NoIndex(IDocument html) =>
        html.QuerySelectorAll("meta").Any(m =>
            m.GetAttribute("name")?.Equals("robots", StringComparison.OrdinalIgnoreCase) == true &&
            m.GetAttribute("content")?.Contains("noindex", StringComparison.OrdinalIgnoreCase) == true);

    internal sealed record ScheduledEvent(JsonObject Data, string Name, JsonObject Location,
        decimal? Price, int MinAge, int MaxAge);

    // The same availability and location checks apply to a single event,
    // a complete listing on an index and a run with individual dates.
    internal static IEnumerable<ScheduledEvent> Scheduled(IDocument html, bool allowCapitalLocation = false)
    {
        foreach (var script in html.QuerySelectorAll("script[type='application/ld+json']"))
        {
            JsonNode? root;
            try { root = JsonNode.Parse(script.TextContent); } catch (JsonException) { continue; }
            foreach (var item in Objects(root))
            {
                var name = Text(item["name"]);
                if (Attendance.Unavailable(name) || !Many(item["@type"]).Any(IsEvent) ||
                    item["eventStatus"] != null && Term(item["eventStatus"]) != "EventScheduled" ||
                    item["eventAttendanceMode"] != null && Term(item["eventAttendanceMode"]) != "OfflineEventAttendanceMode")
                    continue;
                if (allowCapitalLocation && item.ContainsKey("Location") && item.ContainsKey("location")) continue;
                var places = Many(item["location"] ?? (allowCapitalLocation ? item["Location"] : null));
                if (places is not [JsonObject location] || Many(location["@type"]).Any(t => Term(t) == "VirtualLocation"))
                    continue;
                var offers = Many(item["offers"]);
                if (offers.Length > 0 && offers.All(offer => offer is JsonObject row &&
                    Term(row["availability"]) is "SoldOut" or "OutOfStock" or "Discontinued")) continue;
                var ageText = Text(item["typicalAgeRange"]);
                if (item["typicalAgeRange"] != null && ageText == null) continue;
                var ages = Ages(ageText);
                if (ages is not { } range) continue;
                var min = Attendance.AdultOnly(name!) ? Math.Max(Attendance.AdultMinimum(name!), range.Min) : range.Min;
                yield return new(item, name!, location, Price(offers, item["isAccessibleForFree"]), min, range.Max);
            }
        }
    }

    internal static IEnumerable<Listing> Events(Source source, IDocument html, bool requireAudience = false) =>
        Events(source, Scheduled(html), requireAudience);

    internal static IEnumerable<Listing> Events(Source source, IEnumerable<ScheduledEvent> events, bool requireAudience)
    {
        foreach (var (item, name, location, price, lower, upper) in events)
        {
            var geo = location["geo"] as JsonObject;
            var min = lower;
            if (requireAudience)
            {
                var description = Text(item["description"]) ?? "";
                if (description.Length > 0 && (Attendance.Unavailable(description) ||
                    !Attendance.InPerson(description, Text(location["name"]) ?? ""))) continue;
                var evidence = name + " " + description;
                if (Attendance.AdultOnly(evidence) || item["typicalAgeRange"] == null && !Attendance.Unrestricted(evidence))
                    min = Math.Max(Attendance.AdultMinimum(evidence), min);
            }
            if (Facts.Make(source, name, Text(location["name"]), Text(item["url"]),
                Facts.ParseDate(Text(item["startDate"]), source.Zone), Facts.ParseDate(Text(item["endDate"]), source.Zone),
                Number(geo?["latitude"]), Number(geo?["longitude"]), price,
                min, upper) is { } result)
                yield return result with
                {
                    ChildRequired = upper < 18, Category = Category(item),
                    Audience = !requireAudience ? null : min >= 18 ? "Check age limits" :
                        min == 0 && upper == 120 ? "All ages" : $"Ages {min}–{upper}",
                    Tags = Many(item["keywords"]).Select(Text).OfType<string>().Where(s => s.Length <= 1024)
                        .SelectMany(s => s.Split(',', StringSplitOptions.TrimEntries)).Take(24).ToArray()
                };
        }
    }

    private static string? Category(JsonObject item)
    {
        foreach (var type in Many(item["@type"]).Select(Term))
        {
            var category = type switch
            {
                "MusicEvent" => "Live music",
                "SportsEvent" => "Live sports",
                "TheaterEvent" => "Theatre",
                "DanceEvent" => "Dancing",
                "LiteraryEvent" => "Books",
                "FoodEvent" => "Food",
                "VisualArtsEvent" => "Visual arts",
                _ => null
            };
            if (category != null) return category;
        }
        return null;
    }

    private static decimal? Price(JsonNode?[] offers, JsonNode? free)
    {
        var saysFree = free is JsonValue flag && flag.TryGetValue<bool>(out var value) && value;
        if (offers.Length == 0) return saysFree ? 0 : null;
        if (offers is not [JsonObject offer] || !decimal.TryParse(offer["price"]?.ToString(), NumberStyles.AllowDecimalPoint,
            CultureInfo.InvariantCulture, out var price)) return null;
        if (price == 0) return free == null || saysFree ? 0 : null;
        return !saysFree && Text(offer["priceCurrency"]) == "CAD" ? price : null;
    }

    private static (int Min, int Max)? Ages(string? age)
    {
        if (age == null) return (0, 120);
        var bounds = age.Split('-');
        if (bounds.Length > 2 || !int.TryParse(bounds[0].TrimEnd('+'), out var low)) return null;
        var high = 120;
        if (bounds.Length == 2 && bounds[1].Length != 0 && !int.TryParse(bounds[1], out high)) return null;
        return (low, high);
    }

    private static bool IsEvent(JsonNode? node) =>
        Term(node) is { } type && type.EndsWith("Event", StringComparison.Ordinal) && type.All(char.IsAsciiLetter);
    private static string? Term(JsonNode? node)
    {
        var text = Text(node);
        foreach (var prefix in new[] { "https://schema.org/", "http://schema.org/" })
            if (text?.StartsWith(prefix, StringComparison.Ordinal) == true) return text[prefix.Length..];
        return text;
    }
    private static string? Text(JsonNode? node) =>
        node is JsonValue value && value.TryGetValue<string>(out var text) ? text.Trim() : null;
    private static double? Number(JsonNode? node) =>
        double.TryParse(node?.ToString(), NumberStyles.Float, CultureInfo.InvariantCulture, out var n) ? n : null;
    private static JsonNode?[] Many(JsonNode? node) => node switch
    {
        null => [], JsonArray values => values.ToArray(), _ => [node]
    };
    private static IEnumerable<JsonObject> Objects(JsonNode? node)
    {
        if (node is JsonObject obj)
        {
            yield return obj;
            foreach (var child in obj) foreach (var nested in Objects(child.Value)) yield return nested;
        }
        if (node is JsonArray array) foreach (var child in array) foreach (var nested in Objects(child)) yield return nested;
    }
}
