using System.Collections.Concurrent;
using System.Net;
using Oggio.Application.Discovery;
using Oggio.Domain;
using TurnerSoftware.RobotsExclusionTools;

namespace Oggio.Infrastructure.Discovery;

public sealed class PoliteFetcher(HttpClient client, Func<TimeSpan, CancellationToken, Task> pause) : IFetcher
{
    private int requests, policies, conditional, notModified, responses, unknownSize;
    private long bodyBytes;

    // Per-pass totals only. Content length here is for the buffered body,
    // excluding headers, transport framing and any network-level compression.
    public record Traffic(int Hosts, int Requests, int Policies, int Conditional, int NotModified,
        int Responses, long BodyBytes, int UnknownSize);

    public Traffic Totals => new(hosts.Count, requests, policies, conditional, notModified,
        responses, Interlocked.Read(ref bodyBytes), unknownSize);

    private async Task<HttpResponseMessage> Send(HttpRequestMessage request, bool policy, CancellationToken token)
    {
        Interlocked.Increment(ref requests);
        if (policy) Interlocked.Increment(ref policies);
        if (request.Headers.IfNoneMatch.Count > 0 || request.Headers.IfModifiedSince != null)
            Interlocked.Increment(ref conditional);
        var response = await client.SendAsync(request, token);
        Interlocked.Increment(ref responses);
        if (response.StatusCode == HttpStatusCode.NotModified) Interlocked.Increment(ref notModified);
        else if (response.Content.Headers.ContentLength is { } length) Interlocked.Add(ref bodyBytes, length);
        else
        {
            // Default completion has already buffered the decoded body under
            // the client's size limit. Inspect it without consuming or copying it.
            var buffered = await response.Content.ReadAsStreamAsync(token);
            if (buffered.CanSeek) Interlocked.Add(ref bodyBytes, buffered.Length);
            else Interlocked.Increment(ref unknownSize);
        }
        return response;
    }

    private sealed class HostAccess
    {
        public SemaphoreSlim Gate { get; } = new(1);
        public TimeSpan Delay { get; set; } = TimeSpan.FromSeconds(10);
        public string? Policy { get; set; }
        public bool Unavailable { get; set; }
    }

    private readonly ConcurrentDictionary<string, HostAccess> hosts = new(StringComparer.OrdinalIgnoreCase);

    private static HttpRequestMessage Request(Uri uri)
    {
        var message = new HttpRequestMessage(HttpMethod.Get, uri);
        message.Headers.UserAgent.ParseAdd(Product.Name + "/1.0 (family activities; public calendars)");
        return message;
    }

    public async Task<Download?> Read(Source source, FeedSnapshot? previous, CancellationToken token)
    {
        var uri = source.Url;
        if (!source.Approved || string.IsNullOrWhiteSpace(source.Terms) || uri.Scheme != "https" ||
            uri.UserInfo.Length != 0 || uri.IsLoopback) return null;

        // The fetcher lives for one run. Reuse robots.txt, checking every individual URL against it.
        var host = hosts.GetOrAdd(uri.Host, _ => new());
        await host.Gate.WaitAsync(token);
        try
        {
            if (host.Unavailable) return null;
            if (host.Policy == null)
            {
                host.Unavailable = true;
                using var robots = Request(new Uri(uri, "/robots.txt"));
                using var policy = await Send(robots, true, token);
                if (!policy.IsSuccessStatusCode && policy.StatusCode != HttpStatusCode.NotFound) return null;
                host.Policy = policy.IsSuccessStatusCode ? await policy.Content.ReadAsStringAsync(token) : "";
                host.Unavailable = false;
            }
            if (host.Policy.Length > 0)
            {
                var rules = new RobotsFileParser().FromString(host.Policy, uri);
                if (!rules.IsAllowedAccess(uri, Product.Name)) return null;
                if (rules.TryGetEntryForUserAgent(Product.Name, out var entry) && entry.CrawlDelay is { } seconds)
                    host.Delay = TimeSpan.FromSeconds(Math.Max(10, (double)seconds));
            }
            await pause(host.Delay, token);
            using var request = Request(uri);
            if (source.Format == "artsdata") request.Headers.Accept.ParseAdd("application/sparql-results+json");
            if (previous?.Tag is { } tag) request.Headers.IfNoneMatch.ParseAdd(tag);
            request.Headers.IfModifiedSince = previous?.Modified;
            using var response = await Send(request, false, token);
            if (response.StatusCode is HttpStatusCode.TooManyRequests or HttpStatusCode.ServiceUnavailable)
                host.Unavailable = true;
            if (response.Headers.TryGetValues("X-Robots-Tag", out var directives) &&
                directives.Any(x => x.Contains("noindex", StringComparison.OrdinalIgnoreCase) ||
                    x.Trim().Equals("none", StringComparison.OrdinalIgnoreCase) ||
                    (source.DetailPath != null || source.Format == "local-schema") &&
                    x.Contains("nofollow", StringComparison.OrdinalIgnoreCase))) return null;
            if (response.StatusCode == HttpStatusCode.NotModified && previous != null) return new(null);
            if (response.StatusCode != HttpStatusCode.OK) return null;
            return new(await response.Content.ReadAsStringAsync(token), response.Headers.ETag?.ToString(), response.Content.Headers.LastModified);
        }
        finally
        {
            host.Gate.Release();
        }
    }
}
