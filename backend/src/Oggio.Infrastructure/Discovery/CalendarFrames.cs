using System.Text.Json;
using AngleSharp.Dom;

namespace Oggio.Infrastructure.Discovery;

// The publisher embeds data inside a JSON-encoded string in a Next.js
// frame. Only inspect complete JSON values. Never run the page's scripts.
internal static class CalendarFrames
{
    private const string Prefix = "self.__next_f.push(";

    // A streamed page stages some markup in a hidden div until the matching
    // placeholder is filled. Require the entire chain up to the page body.
    // Compare literal frame markers only, without evaluating JavaScript.
    public static bool Placed(IDocument page, IElement element)
    {
        for (var depth = 0; depth < 8; depth++)
        {
            var holder = element.Closest("[hidden],[aria-hidden=true],template");
            if (holder == null) return true;
            if (holder.LocalName != "div" || !holder.HasAttribute("hidden") ||
                holder.GetAttribute("aria-hidden") == "true" || holder.ParentElement != page.Body ||
                holder.Id is not { Length: > 2 and <= 14 } id || !id.StartsWith("S:", StringComparison.Ordinal) ||
                !id[2..].All(char.IsAsciiHexDigit) || !Unique(page, holder, id)) return false;
            var slot = "P:" + id[2..];
            var command = $"$RS(\"{id}\",\"{slot}\")";
            if (page.GetElementById(slot) == null)
            {
                slot = "B:" + id[2..];
                command = $"$RC(\"{slot}\",\"{id}\")";
            }
            if (page.GetElementById(slot) is not { LocalName: "template", ParentElement: { } parent } target ||
                !Unique(page, target, slot) || target.HasAttribute("hidden") ||
                !page.QuerySelectorAll("body > script:not([src]):not([type])").Any(script =>
                {
                    var text = script.TextContent.Trim().TrimEnd(';');
                    return text == command || text.EndsWith(';' + command, StringComparison.Ordinal);
                })) return false;
            element = parent;
        }
        return false;
    }

    private static bool Unique(IDocument page, IElement element, string id) =>
        page.QuerySelectorAll($"[id='{id}']") is [var single] && single == element;

    // Consume the elements during enumeration, before the owning document
    // is disposed. An entire calendar can be several megabytes.
    public static IEnumerable<JsonElement> Read(IDocument page, string field)
    {
        var key = "\"" + field + "\":";
        foreach (var script in page.QuerySelectorAll("script"))
        {
            var raw = script.TextContent.Trim().TrimEnd(';');
            if (!raw.StartsWith(Prefix, StringComparison.Ordinal) || !raw.EndsWith(')') ||
                !raw.Contains(field, StringComparison.Ordinal)) continue;
            using var frame = TryRead(raw.AsMemory(Prefix.Length, raw.Length - Prefix.Length - 1));
            if (frame == null || frame.RootElement.ValueKind != JsonValueKind.Array ||
                frame.RootElement.GetArrayLength() != 2 || frame.RootElement[0].ValueKind != JsonValueKind.Number ||
                !frame.RootElement[0].TryGetInt32(out var type) || type != 1 ||
                frame.RootElement[1].ValueKind != JsonValueKind.String) continue;
            var payload = frame.RootElement[1].GetString()!;
            if (!payload.Contains(key, StringComparison.Ordinal)) continue;
            // Both a single formatted record and several newline-delimited
            // records appear. A record number is a hex label, not a date.
            using var single = Record(payload);
            if (single != null) { yield return single.RootElement; continue; }
            foreach (var line in payload.Split('\n', StringSplitOptions.RemoveEmptyEntries))
            {
                if (!line.Contains(key, StringComparison.Ordinal)) continue;
                using var record = Record(line);
                if (record != null) yield return record.RootElement;
            }
        }
    }

    private static JsonDocument? Record(string line)
    {
        var colon = line.IndexOf(':');
        return colon is > 0 and <= 12 && line[..colon].All(char.IsAsciiHexDigit)
            ? TryRead(line.AsMemory(colon + 1)) : null;
    }

    private static JsonDocument? TryRead(ReadOnlyMemory<char> data)
    {
        try { return JsonDocument.Parse(data); }
        catch (JsonException) { return null; }
    }
}
