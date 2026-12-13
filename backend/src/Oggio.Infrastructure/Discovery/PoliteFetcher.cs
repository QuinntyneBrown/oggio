using System.Net;
using Oggio.Application.Discovery;
using Oggio.Domain;
using TurnerSoftware.RobotsExclusionTools;
namespace Oggio.Infrastructure.Discovery;

public sealed class PoliteFetcher(HttpClient client, Func<TimeSpan, CancellationToken, Task> pause) : IFetcher
{
    private static HttpRequestMessage Request(Uri uri)
    {
        var message = new HttpRequestMessage(HttpMethod.Get, uri);
        message.Headers.UserAgent.ParseAdd(Product.Name + "/1.0 (family activities; public calendars)");
        return message;
    }
    private readonly Dictionary<string, TimeSpan> delays = [];
    public async Task<Download?> Read(Source source, FeedSnapshot? previous, CancellationToken token)
    {
        var uri = source.Url;
        if (!source.Approved || string.IsNullOrWhiteSpace(source.Terms) || uri.Scheme != "https" || uri.UserInfo.Length != 0 || uri.IsLoopback) return null;
        if (delays.TryGetValue(uri.Host, out var delay)) await pause(delay, token);
        delays[uri.Host] = TimeSpan.FromSeconds(10);
        using var robots = Request(new Uri(uri, "/robots.txt"));
        using var policy = await client.SendAsync(robots, token);
        if (!policy.IsSuccessStatusCode && policy.StatusCode != HttpStatusCode.NotFound) return null;
        if (policy.IsSuccessStatusCode)
        {
            var text = await policy.Content.ReadAsStringAsync(token);
            var rules = new RobotsFileParser().FromString(text, uri);
            if (!rules.IsAllowedAccess(uri, Product.Name)) return null;
            if (rules.TryGetEntryForUserAgent(Product.Name, out var entry) && entry.CrawlDelay is { } seconds)
                delays[uri.Host] = TimeSpan.FromSeconds(Math.Max(10, (double)seconds));
        }
        await pause(delays[uri.Host], token);
        using var request = Request(uri);
        if (previous?.Tag is { } tag) request.Headers.IfNoneMatch.ParseAdd(tag);
        request.Headers.IfModifiedSince = previous?.Modified;
        using var response = await client.SendAsync(request, token);
        if (response.StatusCode == HttpStatusCode.NotModified && previous != null) return new(null);
        if (response.StatusCode != HttpStatusCode.OK) return null;
        if (response.Headers.TryGetValues("X-Robots-Tag", out var directives) && directives.Any(x => x.Contains("noindex", StringComparison.OrdinalIgnoreCase))) return null;
        return new(await response.Content.ReadAsStringAsync(token), response.Headers.ETag?.ToString(), response.Content.Headers.LastModified);
    }
}
