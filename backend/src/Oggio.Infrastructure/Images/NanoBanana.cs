using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace Oggio.Infrastructure.Images;

/// <summary>A picture Nano Banana made, with the alt text it wrote and the prompt that asked for it.</summary>
public sealed record GeneratedImage(byte[] Bytes, string? Alt, string Prompt);

/// <summary>The key was missing or refused, so no other picture can be generated in this run.</summary>
public sealed class GenerationRefusedException(string message) : Exception(message);

/// <summary>The model answered without a picture, as it does when it declines a prompt.</summary>
public sealed class GenerationDeclinedException(string message) : IOException(message);

/// <summary>
/// Generates a picture for an event (L2-349) or a collection's hero (L2-357) with Google's Gemini image models,
/// known as Nano Banana. The key travels only in the request header and never appears in a message.
/// </summary>
/// <param name="model">The model to call: <see cref="Model"/> for events, <see cref="HeroModel"/> for heroes.</param>
/// <param name="aspectRatio">The shape to ask for.</param>
/// <param name="imageSize">The size to ask for, such as 2K, or null for the model's own.</param>
public sealed class NanoBanana(HttpClient client, string key, string model = NanoBanana.Model, string aspectRatio = "16:9",
    string? imageSize = null)
{
    public const string Model = "gemini-2.5-flash-image";
    /// <summary>Nano Banana Pro, whose 2K pictures are wide enough for a hero without upscaling (L2-357).</summary>
    public const string HeroModel = "gemini-3-pro-image-preview";
    public const string KeyName = "GEMINI_API_KEY";
    /// <summary>The list price of one 1024 px picture in US dollars, for the preview's estimate.</summary>
    public const decimal PricePerImage = 0.039m;
    /// <summary>The list price of one 2K picture from <see cref="HeroModel"/> in US dollars.</summary>
    public const decimal HeroPricePerImage = 0.134m;

    /// <summary>A client for a collection's hero: one 21:9 picture at 2K.</summary>
    public static NanoBanana ForHero(HttpClient client, string key) => new(client, key, HeroModel, "21:9", "2K");

    private const string Restrictions =
        "Do not show identifiable real people, faces in close-up, logos, brand marks, signage, readable text, " +
        "letters, numbers or watermarks. Do not imitate any organisation's official artwork or poster. ";
    private const string AltText = "After the image, reply with one sentence of alt text under 140 characters that " +
        "describes the picture for someone who cannot see it.";

    /// <summary>What the prompt always says, whatever the template, so that no picture passes for the real thing.</summary>
    public const string Rules = Restrictions + "Landscape, 16:9. " + AltText;

    /// <summary>The same for a picture an admin asks for in Event Images, which is 4:3 (L2-366).</summary>
    public const string AdminRules = Restrictions + "Landscape, 4:3. " + AltText;

    /// <summary>What a change to a picture always says (L2-366 criterion 5).</summary>
    public const string ChangeRules = "Change only that and keep the rest of the picture and its shape. " + Restrictions + AltText;

    /// <summary>The same for a hero, whose crops keep the top, the middle or the bottom (L2-327 criterion 7).</summary>
    public const string HeroRules = Restrictions + "A very wide landscape, 21:9. Keep the subject away from the top " +
        "and bottom edges, because the picture is cropped to different heights. " + AltText;

    public const string HeroTemplate =
        "A wide, warm, photographic hero picture for a collection of family outings called \"{name}\"{tagline}{description}. " +
        "Show the kind of places and activities a family would find in it, in daylight colours.";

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

    /// <summary>The prompt for a collection's hero. Only the collection's public words go into it (L2-357).</summary>
    public static string HeroPrompt(string name, string tagline, string description, string? template = null)
    {
        static string Clean(string? value, int longest) => string.Join(' ', (value ?? "").Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries))
            .Replace("\"", "'", StringComparison.Ordinal) is var text && text.Length > longest ? text[..longest] : text;
        var (named, tag, about) = (Clean(name, 60), Clean(tagline, 100), Clean(description, 600));
        if (template != null)
            return template.Replace("{name}", named, StringComparison.Ordinal).Replace("{tagline}", tag, StringComparison.Ordinal)
                .Replace("{description}", about, StringComparison.Ordinal) + " " + HeroRules;
        return HeroTemplate.Replace("{name}", named, StringComparison.Ordinal)
            .Replace("{tagline}", tag.Length == 0 ? "" : $", \"{tag}\"", StringComparison.Ordinal)
            .Replace("{description}", about.Length == 0 ? "" : $": {about.TrimEnd('.')}", StringComparison.Ordinal) + " " + HeroRules;
    }

    public const string RestaurantTemplate =
        "A warm, natural, photographic picture of the inside or the patio of a family restaurant called \"{name}\"{cuisine}{area}. " +
        "Show a welcoming table for a family in daylight colours, with no people in close-up.";

    /// <summary>The prompt for a restaurant photo. Only the restaurant's public name, cuisine and area go into it (L2-382).</summary>
    public static string RestaurantPrompt(string name, string cuisine, string area)
    {
        static string Clean(string? value, int longest) => string.Join(' ', (value ?? "").Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries))
            .Replace("\"", "'", StringComparison.Ordinal) is var text && text.Length > longest ? text[..longest] : text;
        var (kind, place) = (Clean(cuisine, 60), Clean(area, 60));
        return RestaurantTemplate.Replace("{name}", Clean(name, 80), StringComparison.Ordinal)
            .Replace("{cuisine}", kind.Length == 0 ? "" : $" serving {kind} food", StringComparison.Ordinal)
            .Replace("{area}", place.Length == 0 ? "" : $" in {place}", StringComparison.Ordinal) + " " + Rules;
    }

    public Task<GeneratedImage> Generate(string prompt, CancellationToken token) => Generate(prompt, null, null, token);

    /// <summary>Makes a picture again from itself and an instruction.</summary>
    public Task<GeneratedImage> Change(byte[] picture, string contentType, string instruction, CancellationToken token) =>
        Generate(instruction, picture, contentType, token);

    private async Task<GeneratedImage> Generate(string prompt, byte[]? picture, string? contentType, CancellationToken token)
    {
        var parts = new JsonArray();
        if (picture != null)
            parts.Add(new JsonObject { ["inlineData"] = new JsonObject { ["mimeType"] = contentType, ["data"] = Convert.ToBase64String(picture) } });
        parts.Add(new JsonObject { ["text"] = prompt });
        var body = new JsonObject
        {
            ["contents"] = new JsonArray(new JsonObject { ["parts"] = parts }),
            ["generationConfig"] = new JsonObject
            {
                ["responseModalities"] = new JsonArray("TEXT", "IMAGE"),
                ["imageConfig"] = imageSize == null ? new JsonObject { ["aspectRatio"] = aspectRatio }
                    : new JsonObject { ["aspectRatio"] = aspectRatio, ["imageSize"] = imageSize }
            }
        };
        using var request = new HttpRequestMessage(HttpMethod.Post,
            new Uri($"https://generativelanguage.googleapis.com/v1beta/models/{model}:generateContent")) { Content = JsonContent.Create(body) };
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
                // A thinking model sends its drafts first, marked as thoughts. Only the answer counts.
                if (part?["thought"]?.GetValueKind() == JsonValueKind.True) continue;
                if (part?["inlineData"]?["data"]?.GetValue<string>() is { } data && bytes == null) bytes = Convert.FromBase64String(data);
                else if (part?["text"]?.GetValue<string>() is { } text && !string.IsNullOrWhiteSpace(text)) alt ??= text.Trim();
            }
            if (bytes == null) throw new GenerationDeclinedException("Gemini sent no picture. It may have declined the prompt.");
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
