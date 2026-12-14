using System.Text.Json;
using AngleSharp.Dom;

namespace Oggio.Infrastructure.Discovery;

// The publisher embeds data inside a JSON-encoded string in a Next.js
// frame. Only inspect complete JSON values. Never run the page's scripts.
internal static class CalendarFrames
{
    private const string Prefix = "self.__next_f.push(";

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
