using System.Text.Json;
namespace Oggio.Infrastructure.Transfer;

/// <summary>Reads one token or one whole value at a time, keeping only the current piece of the file.</summary>
internal sealed class JsonStream
{
    // No listing comes near this. It stops a single value from filling memory.
    private const int Largest = 16 * 1024 * 1024;
    private readonly Stream input;
    private byte[] buffer = new byte[64 * 1024];
    private int start, end;
    private bool ended;
    private JsonReaderState state;

    public JsonStream(Stream input)
    {
        this.input = input;
        while (end < 3 && !ended) Fill();
        if (end >= 3 && buffer.AsSpan(0, 3).SequenceEqual((ReadOnlySpan<byte>)[0xEF, 0xBB, 0xBF])) start = 3;
    }

    public JsonTokenType Next(out string? name) => Token(true, out name);
    public JsonTokenType Peek() => Token(false, out _);

    private JsonTokenType Token(bool consume, out string? name)
    {
        while (true)
        {
            var reader = new Utf8JsonReader(buffer.AsSpan(start, end - start), ended, state);
            if (reader.Read())
            {
                name = reader.TokenType == JsonTokenType.PropertyName ? reader.GetString() : null;
                var type = reader.TokenType;
                if (consume)
                {
                    start += (int)reader.BytesConsumed;
                    state = reader.CurrentState;
                }
                return type;
            }
            if (ended)
            {
                name = null;
                return JsonTokenType.None;
            }
            Fill();
        }
    }

    public JsonElement Value()
    {
        while (true)
        {
            var reader = new Utf8JsonReader(buffer.AsSpan(start, end - start), ended, state);
            // A reader resumed from saved state still reports the previous token, so step onto the value first.
            if (reader.Read() && JsonDocument.TryParseValue(ref reader, out var document))
                using (document)
                {
                    start += (int)reader.BytesConsumed;
                    state = reader.CurrentState;
                    return document.RootElement.Clone();
                }
            if (ended) throw new JsonException("The document ended early.");
            Fill();
        }
    }

    private void Fill()
    {
        if (start > 0)
        {
            buffer.AsSpan(start, end - start).CopyTo(buffer);
            end -= start;
            start = 0;
        }
        if (end == buffer.Length)
        {
            if (buffer.Length >= Largest) throw new JsonException("A value is too large.");
            Array.Resize(ref buffer, buffer.Length * 2);
        }
        var count = input.Read(buffer, end, buffer.Length - end);
        end += count;
        ended = count == 0;
    }
}
