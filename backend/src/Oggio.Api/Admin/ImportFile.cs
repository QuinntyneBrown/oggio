using System.Text;
using System.Text.Json;

namespace Oggio.Api.Admin;

// L2-267: the server's own reading of an uploaded file. Unknown event fields are ignored.
public static class ImportFile
{
    public const int MaxBytes = 10 * 1024 * 1024;
    public const int MaxRows = 5000;

    public static (int? Rows, string? Error) Read(ReadOnlyMemory<byte> bytes)
    {
        // A byte order mark is valid UTF-8, but the parser does not expect one.
        if (bytes.Span.StartsWith(Encoding.UTF8.Preamble)) bytes = bytes[3..];
        if (!System.Text.Unicode.Utf8.IsValid(bytes.Span))
            return (null, "The file isn’t UTF-8 text. Save it as UTF-8 and choose it again.");
        try
        {
            using var document = JsonDocument.Parse(bytes);
            var events = document.RootElement;
            if (events.ValueKind == JsonValueKind.Object && events.TryGetProperty("events", out var inner))
                events = inner;
            if (events.ValueKind != JsonValueKind.Array)
                return (null, "Use an array of events, or an object with an “events” array.");
            var rows = events.GetArrayLength();
            if (rows == 0) return (null, "The file has no events. Add at least one and choose it again.");
            if (rows > MaxRows)
                return (null, $"The file has {rows:N0} events. Split it into files of up to 5,000.");
            return (rows, null);
        }
        catch (JsonException error)
        {
            return (null, $"The file isn’t valid JSON. Check line {error.LineNumber + 1}, " +
                $"column {error.BytePositionInLine + 1}.");
        }
    }
}
