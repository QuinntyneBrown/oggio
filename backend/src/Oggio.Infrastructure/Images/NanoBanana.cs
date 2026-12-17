using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace Oggio.Infrastructure.Images;

/// <summary>A picture Nano Banana made, with the alt text it wrote and the prompt that asked for it.</summary>
public sealed record GeneratedImage(byte[] Bytes, string? Alt, string Prompt);

/// <summary>The key was missing or refused, so no other picture can be generated in this run.</summary>
public sealed class GenerationRefusedException(string message) : Exception(message);

/// <summary>
/// Generates a picture for an event with Google's Gemini image model, known as Nano Banana (L2-348). The key
/// travels only in the request header and never appears in a message.
/// </summary>
public sealed class NanoBanana(HttpClient client, string key)
{
    public const string Model = "gemini-2.5-flash-image";
    public const string KeyName = "GEMINI_API_KEY";
    /// <summary>The list price of one 1024 px picture in US dollars, for the preview's estimate.</summary>
    public const decimal PricePerImage = 0.039m;
    private static readonly Uri Endpoint = new($"https://generativelanguage.googleapis.com/v1beta/models/{Model}:generateContent");

    /// <summary>What the prompt always says, whatever the template, so that no picture passes for the real thing.</summary>
    public const string Rules =
        "Do not show identifiable real people, faces in close-up, logos, brand marks, signage, readable text, " +
        "letters, numbers or watermarks. Do not imitate any organisation's official artwork or poster. " +
        "Landscape, 16:9. After the image, reply with one sentence of alt text under 140 characters that " +
        "describes the picture for someone who cannot see it.";

    public const string DefaultTemplate =
        "A warm, natural, photographic picture for a family outing listed as \"{title}\" at {venue}{category}. " +
        "Show the kind of place and activity a family would find there, in daylight colours.";

    /// <summary>The prompt for one event. Only public listing facts go into it.</summary>
    public static string Prompt(string title, string venue, string? category, string? template = null)
    {
        static string Clean(string? value) => string.Join(' ', (value ?? "").Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries))
            .Replace("\"", "'", StringComparison.Ordinal) is var text && text.Length > 160 ? text[..160] : text;
        var kind = string.IsNullOrWhiteSpace(category) ? "" : $" ({Clean(category)})";
        return (template ?? DefaultTemplate)
            .Replace("{title}", Clean(title), StringComparison.Ordinal)
            .Replace("{venue}", Clean(venue), StringComparison.Ordinal)
            .Replace("{category}", kind, StringComparison.Ordinal) + " " + Rules;
    }

    public async Task<GeneratedImage> Generate(string prompt, CancellationToken token)
    {
        var body = new JsonObject
        {
            ["contents"] = new JsonArray(new JsonObject { ["parts"] = new JsonArray(new JsonObject { ["text"] = prompt }) }),
            ["generationConfig"] = new JsonObject
            {
                ["responseModalities"] = new JsonArray("TEXT", "IMAGE"),
                ["imageConfig"] = new JsonObject { ["aspectRatio"] = "16:9" }
            }
        };
        using var request = new HttpRequestMessage(HttpMethod.Post, Endpoint) { Content = JsonContent.Create(body) };
        request.Headers.Add("x-goog-api-key", key);
        HttpResponseMessage response;
        try { response = await client.SendAsync(request, token); }
        catch (HttpRequestException) { throw new IOException("Gemini could not be reached."); }
        using (response)
        {
            if (response.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden ||
                response.StatusCode == HttpStatusCode.BadRequest && (await response.Content.ReadAsStringAsync(token)).Contains("API_KEY", StringComparison.Ordinal))
                throw new GenerationRefusedException($"Gemini refused the key in {KeyName}. Check it at aistudio.google.com.");
            if (response.StatusCode == HttpStatusCode.TooManyRequests)
                throw new IOException("Gemini is limiting requests. Wait a minute or lower --limit.");
            if (!response.IsSuccessStatusCode) throw new IOException($"Gemini answered {(int)response.StatusCode}.");
            JsonNode? answer;
            try { answer = await response.Content.ReadFromJsonAsync<JsonNode>(token); }
            catch (JsonException) { throw new IOException("Gemini sent an answer og could not read."); }
            byte[]? bytes = null;
            string? alt = null;
            foreach (var part in answer?["candidates"]?[0]?["content"]?["parts"]?.AsArray() ?? [])
            {
                if (part?["inlineData"]?["data"]?.GetValue<string>() is { } data && bytes == null) bytes = Convert.FromBase64String(data);
                else if (part?["text"]?.GetValue<string>() is { } text && !string.IsNullOrWhiteSpace(text)) alt ??= text.Trim();
            }
            if (bytes == null) throw new IOException("Gemini sent no picture. It may have declined the prompt.");
            return new(bytes, Alt(alt), prompt);
        }
    }

    // The model's sentence becomes alt text only when it fits Event Images' 1–140 characters.
    private static string? Alt(string? text)
    {
        var line = text?.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).LastOrDefault()?.Trim('"', ' ');
        return line is { Length: > 0 and <= 140 } ? line : null;
    }
}
