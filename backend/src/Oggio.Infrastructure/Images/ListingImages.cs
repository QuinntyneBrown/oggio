using System.Net;
using System.Text.Json;
using AngleSharp.Html.Parser;
using Oggio.Domain;
using Oggio.Infrastructure.Discovery;

namespace Oggio.Infrastructure.Images;

/// <summary>A picture taken from an organiser's listing, with the address it came from.</summary>
public sealed record FoundImage(byte[] Bytes, Uri Source, string? Alt);

/// <summary>
/// Finds the picture an organiser published for its own listing (L2-347): the page's <c>og:image</c>, then
/// <c>twitter:image</c>, then a JSON-LD <c>image</c>. It reads only the listing's own page and the picture
/// it names, over public HTTPS, and keeps to robots.txt on both hosts.
/// </summary>
public sealed class ListingImages(HttpClient client, Func<TimeSpan, CancellationToken, Task> pause)
{
    private const int PageBytes = 2 * 1024 * 1024;
    private readonly Dictionary<string, PublisherPolicy?> policies = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, DateTimeOffset> lastRequest = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>The picture, or the reason there is none. Reasons never repeat an address.</summary>
    public async Task<(FoundImage? Image, string? Skip)> Find(Listing listing, CancellationToken token)
    {
        if (!Facts.PublicLink(listing.Url)) return (null, "the listing has no public https address");
        var page = new Uri(listing.Url);
        var html = await Get(page, PageBytes, "text/html", token);
        if (html.Body == null) return (null, html.Skip);
        var found = Candidate(System.Text.Encoding.UTF8.GetString(html.Body), page);
        if (found == null) return (null, "the listing names no picture");
        var picture = await Get(found.Value.Url, PhotoEncoder.MaximumBytes, "image/", token);
        return picture.Body == null ? (null, picture.Skip) : (new(picture.Body, found.Value.Url, found.Value.Alt), null);
    }

    internal static (Uri Url, string? Alt)? Candidate(string html, Uri page)
    {
        var document = new HtmlParser().ParseDocument(html);
        string? Meta(string key) => document.QuerySelectorAll("meta")
            .FirstOrDefault(meta => string.Equals(meta.GetAttribute("property") ?? meta.GetAttribute("name"), key, StringComparison.OrdinalIgnoreCase))
            ?.GetAttribute("content")?.Trim();
        var alt = Meta("og:image:alt") ?? Meta("twitter:image:alt");
        foreach (var value in new[] { Meta("og:image:secure_url"), Meta("og:image"), Meta("og:image:url"), Meta("twitter:image"), Meta("twitter:image:src") }
            .Concat(document.QuerySelectorAll("script[type='application/ld+json']").SelectMany(script => LinkedData(script.TextContent))))
            if (value is { Length: > 0 } && Uri.TryCreate(page, value, out var url) && Facts.PublicLink(url.AbsoluteUri))
                return (url, string.IsNullOrWhiteSpace(alt) ? null : alt);
        return null;
    }

    // schema.org allows a URL, an ImageObject or a list of either, at the top or in a @graph.
    private static IEnumerable<string> LinkedData(string json)
    {
        JsonDocument document;
        try { document = JsonDocument.Parse(json); }
        catch (JsonException) { yield break; }
        using (document)
            foreach (var value in Images(document.RootElement).Take(5).ToArray()) yield return value;
    }

    private static IEnumerable<string> Images(JsonElement node)
    {
        switch (node.ValueKind)
        {
            case JsonValueKind.Array:
                foreach (var item in node.EnumerateArray())
                    foreach (var found in Images(item)) yield return found;
                break;
            case JsonValueKind.Object:
                if (node.TryGetProperty("image", out var image))
                    foreach (var found in Urls(image)) yield return found;
                if (node.TryGetProperty("@graph", out var graph))
                    foreach (var found in Images(graph)) yield return found;
                break;
        }
    }

    private static IEnumerable<string> Urls(JsonElement image)
    {
        if (image.ValueKind == JsonValueKind.String) yield return image.GetString()!;
        else if (image.ValueKind == JsonValueKind.Object && image.TryGetProperty("url", out var url) && url.ValueKind == JsonValueKind.String)
            yield return url.GetString()!;
        else if (image.ValueKind == JsonValueKind.Array)
            foreach (var item in image.EnumerateArray())
                foreach (var found in Urls(item)) yield return found;
    }

    private async Task<(byte[]? Body, string? Skip)> Get(Uri uri, int limit, string type, CancellationToken token)
    {
        // og follows a redirect itself, at most three times, and only to another public https address that
        // robots.txt allows. The client it is given must not follow redirects on its own.
        for (var hop = 0; ; hop++)
        {
            var policy = await Policy(uri, token);
            if (policy == null) return (null, $"robots.txt on {uri.IdnHost} could not be read");
            if (!policy.Paths.IsAllowedAccess(uri, Product.Name)) return (null, $"robots.txt on {uri.IdnHost} does not allow it");
            await Wait(uri, policy.Delay, token);
            using var request = Request(uri);
            HttpResponseMessage response;
            try { response = await client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, token); }
            catch (HttpRequestException) { return (null, $"{uri.IdnHost} could not be reached"); }
            using (response)
            {
                if ((int)response.StatusCode is 301 or 302 or 303 or 307 or 308)
                {
                    if (hop == 3 || response.Headers.Location is not { } location || !Uri.TryCreate(uri, location, out var next) ||
                        !Facts.PublicLink(next.AbsoluteUri))
                        return (null, $"{uri.IdnHost} redirected somewhere og does not follow");
                    uri = next;
                    continue;
                }
                return await Read(response, uri, limit, type, token);
            }
        }
    }

    private static async Task<(byte[]? Body, string? Skip)> Read(HttpResponseMessage response, Uri uri, int limit, string type,
        CancellationToken token)
    {
        if (!response.IsSuccessStatusCode) return (null, $"{uri.IdnHost} answered {(int)response.StatusCode}");
        var media = response.Content.Headers.ContentType?.MediaType ?? "";
        if (!media.StartsWith(type, StringComparison.OrdinalIgnoreCase)) return (null, $"{uri.IdnHost} did not send {type.TrimEnd('/')}");
        if (response.Content.Headers.ContentLength > limit) return (null, "the file is too large");
        await using var stream = await response.Content.ReadAsStreamAsync(token);
        using var body = new MemoryStream();
        var buffer = new byte[81920];
        int read;
        while ((read = await stream.ReadAsync(buffer, token)) > 0)
        {
            if (body.Length + read > limit) return (null, "the file is too large");
            body.Write(buffer, 0, read);
        }
        return (body.ToArray(), null);
    }

    private async Task<PublisherPolicy?> Policy(Uri uri, CancellationToken token)
    {
        if (policies.TryGetValue(uri.IdnHost, out var known)) return known;
        PublisherPolicy? policy = null;
        try
        {
            using var request = Request(new Uri(uri, "/robots.txt"));
            using var response = await client.SendAsync(request, token);
            if (response.IsSuccessStatusCode) policy = PublisherPolicy.Read(await response.Content.ReadAsStringAsync(token), uri);
            else if (response.StatusCode is HttpStatusCode.NotFound or HttpStatusCode.Gone) policy = PublisherPolicy.Read("", uri);
        }
        catch (HttpRequestException) { }
        return policies[uri.IdnHost] = policy;
    }

    // One request at a time per host, spaced by its crawl delay, at most 10 seconds.
    private async Task Wait(Uri uri, TimeSpan delay, CancellationToken token)
    {
        if (lastRequest.TryGetValue(uri.IdnHost, out var last))
        {
            var due = last + (delay > TimeSpan.FromSeconds(10) ? TimeSpan.FromSeconds(10) : delay);
            if (due > DateTimeOffset.UtcNow) await pause(due - DateTimeOffset.UtcNow, token);
        }
        lastRequest[uri.IdnHost] = DateTimeOffset.UtcNow;
    }

    private static HttpRequestMessage Request(Uri uri)
    {
        var message = new HttpRequestMessage(HttpMethod.Get, uri);
        message.Headers.UserAgent.ParseAdd(Product.Name + "/1.0 (family activities; public events)");
        return message;
    }
}
