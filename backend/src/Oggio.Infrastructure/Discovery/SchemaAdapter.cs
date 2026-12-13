using Oggio.Application.Discovery;
using Oggio.Domain;
using System.Text.Json.Nodes;
using System.Text.Json;
using System.Globalization;
using AngleSharp.Html.Parser;
namespace Oggio.Infrastructure.Discovery;

public class SchemaAdapter : IEventAdapter
{
    public string Format => "jsonld";
    public IEnumerable<Listing> Parse(Source source, string content)
    {
        var html = new HtmlParser().ParseDocument(content);
        if (html.QuerySelectorAll("meta[name=robots]").Any(m => m.GetAttribute("content")?.Contains("noindex", StringComparison.OrdinalIgnoreCase) == true)) yield break;
        foreach (var script in html.QuerySelectorAll("script[type='application/ld+json']"))
        {
            JsonNode? root;
            try { root = JsonNode.Parse(script.TextContent); } catch (JsonException) { continue; }
            foreach (var item in Objects(root))
            {
                string? Read(string key) => item[key]?.ToString();
                if (!Types(item["@type"]).Any(x => x.EndsWith("Event", StringComparison.Ordinal)) ||
                Read("eventStatus") is { } status && !status.EndsWith("EventScheduled", StringComparison.Ordinal)) continue;
                var location = First(item["location"]);
                var geo = location?["geo"] as JsonObject;
                var cost = First(item["offers"])?["price"]?.ToString();
                var ages = Read("typicalAgeRange")?.Split('-');
                if (Facts.Make(source, Read("name"), location?["name"]?.ToString(), Read("url"),
                Facts.ParseDate(Read("startDate"), source.Zone), Facts.ParseDate(Read("endDate"), source.Zone),
                Number(geo?["latitude"]), Number(geo?["longitude"]), decimal.TryParse(cost, NumberStyles.Number, CultureInfo.InvariantCulture, out var price) ? price : null,
                int.TryParse(ages?.FirstOrDefault()?.TrimEnd('+'), out var low) ? low : 0,
                ages?.Length == 2 && int.TryParse(ages[1], out var high) ? high : 120) is { } result) yield return result;
            }
        }
    }
    private static double? Number(JsonNode? node) => double.TryParse(node?.ToString(), NumberStyles.Float, CultureInfo.InvariantCulture, out var n) ? n : null;
    private static JsonObject? First(JsonNode? node) => node is JsonArray a ? a.FirstOrDefault() as JsonObject : node as JsonObject;
    private static IEnumerable<string> Types(JsonNode? node) => node is JsonArray a ? a.Select(x => x?.ToString() ?? "") : [node?.ToString() ?? ""];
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
