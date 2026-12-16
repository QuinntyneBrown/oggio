using System.Collections.Concurrent;
using System.Net;
using System.Net.Http.Headers;
using System.Text.Json.Serialization;
using Oggio.Application.Discovery;
using Oggio.Domain;
using TurnerSoftware.RobotsExclusionTools;

namespace Oggio.Infrastructure.Discovery;

public sealed class PoliteFetcher(HttpClient client, Func<TimeSpan, CancellationToken, Task> pause) : IFetcher
{
    // Per-pass totals only. Content length here is for the buffered body,
    // excluding headers, transport framing and any network-level compression.
    public record Traffic(int Hosts, int Requests, int Policies, int Conditional, int NotModified,
        int Responses, long BodyBytes, int UnknownSize);

    public record Publisher(string Host, int Requests, int Policies, int Conditional, int NotModified,
        int Responses, long BodyBytes, int UnknownSize, double RequestedDelaySeconds)
    {
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public Dictionary<string, int>? Problems { get; init; }
    }

    // The host gate serialises writes. Only publish summaries after all
    // host queues have finished. No URL paths, query strings or content.
    public Publisher[] ByHost => hosts.OrderBy(pair => pair.Key, StringComparer.Ordinal)
        .Select(pair => pair.Value.Report(pair.Key)).ToArray();

    public Traffic Totals
    {
        get
        {
            var rows = ByHost;
            return new(rows.Length, rows.Sum(h => h.Requests), rows.Sum(h => h.Policies),
                rows.Sum(h => h.Conditional), rows.Sum(h => h.NotModified), rows.Sum(h => h.Responses),
                rows.Sum(h => h.BodyBytes), rows.Sum(h => h.UnknownSize));
        }
    }

    private async Task<HttpResponseMessage> Send(HostAccess host, HttpRequestMessage request, bool policy, CancellationToken token)
    {
        host.Requests++;
        if (policy) host.Policies++;
        if (request.Headers.IfNoneMatch.Count > 0 || request.Headers.IfModifiedSince != null)
            host.Conditional++;
        HttpResponseMessage response;
        try { response = await client.SendAsync(request, token); }
        catch (HttpRequestException error)
        {
            // Exception messages may contain paths or query data. Only
            // report framework error categories, never exception text.
            var kind = error.InnerException is HttpIOException io && error.HttpRequestError == HttpRequestError.Unknown
                ? io.HttpRequestError : error.HttpRequestError;
            host.Problem((policy ? "policy-" : "request-") + kind);
            throw;
        }
        catch (OperationCanceledException)
        {
            host.Problem(token.IsCancellationRequested ? "cancelled" : "timeout");
            throw;
        }
        host.Responses++;
        if (response.StatusCode == HttpStatusCode.NotModified) host.NotModified++;
        else if (response.Content.Headers.ContentLength is { } length) host.Bytes += length;
        else
        {
            // Default completion has already buffered the decoded body under
            // the client's size limit. Inspect it without consuming or copying it.
            var buffered = await response.Content.ReadAsStreamAsync(token);
            if (buffered.CanSeek) host.Bytes += buffered.Length;
            else host.UnknownSize++;
        }
        return response;
    }

    private sealed class HostAccess
    {
        public int Requests, Policies, Conditional, NotModified, Responses, UnknownSize;
        public long Bytes;
        public double DelaySeconds;
        private readonly Dictionary<string, int> problems = [];
        public void Problem(string category) => problems[category] = problems.GetValueOrDefault(category) + 1;
        public Publisher Report(string name) => new(name, Requests, Policies, Conditional, NotModified,
            Responses, Bytes, UnknownSize, DelaySeconds)
        {
            Problems = problems.Count > 0 ? new(problems) : null
        };

        public SemaphoreSlim Gate { get; } = new(1);
        public PublisherPolicy? Policy { get; set; }
        public bool Unavailable { get; set; }
        public bool Denied { get; set; }
        public DateTimeOffset Expires { get; set; }
    }

    private readonly ConcurrentDictionary<string, HostAccess> hosts = new(StringComparer.OrdinalIgnoreCase);

    public (int Requests, long Bytes) Count(string host) =>
        hosts.TryGetValue(host, out var access) ? (access.Requests, access.Bytes) : default;
    public bool Blocked(string host) => hosts.TryGetValue(host, out var access) && access.Denied;

    // These hosts answer /robots.txt with a redirect to the vendor's marketing
    // site, so there is no policy for the host itself. Never follow the redirect.
    private static readonly HashSet<string> RedirectedPolicy = new(StringComparer.OrdinalIgnoreCase)
    {
        "anc.ca.apm.activecommunities.com"
    };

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
        var host = hosts.GetOrAdd(uri.IdnHost, _ => new());
        await host.Gate.WaitAsync(token);
        try
        {
            // Admin previews share the host gate across requests. Refresh policy
            // and allow recovery after an outage without restarting the API.
            if (host.Expires <= DateTimeOffset.UtcNow)
            {
                host.Policy = null;
                host.Unavailable = false;
                host.Expires = DateTimeOffset.UtcNow.AddMinutes(15);
            }
            if (host.Unavailable) return null;
            host.Denied = false;
            if (host.Policy == null)
            {
                host.Unavailable = true;
                using var robots = Request(new Uri(uri, "/robots.txt"));
                using var policy = await Send(host, robots, true, token);
                var absent = policy.StatusCode == HttpStatusCode.NotFound ||
                    (int)policy.StatusCode is 301 or 302 or 303 or 307 or 308 && RedirectedPolicy.Contains(uri.Host);
                if (!policy.IsSuccessStatusCode && !absent)
                {
                    host.Problem($"policy-http-{(int)policy.StatusCode}");
                    return null;
                }
                host.Policy = PublisherPolicy.Read(policy.IsSuccessStatusCode ?
                    await policy.Content.ReadAsStringAsync(token) : "", uri);
                host.Unavailable = false;
            }
            if (!host.Policy.Paths.IsAllowedAccess(uri, Product.Name))
            {
                host.Problem("robots-disallow");
                host.Denied = true;
                return null;
            }
            host.DelaySeconds += host.Policy.Delay.TotalSeconds;
            await pause(host.Policy.Delay, token);
            using var request = Request(uri);
            if (source.Format == "artsdata") request.Headers.Accept.ParseAdd("application/sparql-results+json");
            if (source.Format == "local-activenet") request.Headers.Accept.ParseAdd("application/json");
            if (source.Post is { } form)
            {
                // Only the reviewed catalogue search is posted. No cookies, tokens or accounts.
                if (source.Format != "local-activenet" ||
                    !uri.AbsolutePath.EndsWith("/rest/activities/list", StringComparison.Ordinal)) return null;
                request.Method = HttpMethod.Post;
                request.Content = new StringContent(form.Body, System.Text.Encoding.UTF8, "application/json");
                request.Headers.TryAddWithoutValidation("page_info", form.PageInfo);
            }
            if (previous?.Source == uri.AbsoluteUri)
            {
                if (EntityTagHeaderValue.TryParse(previous.Tag, out var tag) && tag.Tag != "*")
                    request.Headers.IfNoneMatch.Add(tag);
                request.Headers.IfModifiedSince = previous.Modified;
            }
            using var response = await Send(host, request, false, token);
            if (response.StatusCode is HttpStatusCode.TooManyRequests or HttpStatusCode.ServiceUnavailable)
                host.Unavailable = true;
            if (response.Headers.TryGetValues("X-Robots-Tag", out var directives) &&
                directives.Any(x => x.Contains("noindex", StringComparison.OrdinalIgnoreCase) ||
                    x.Trim().Equals("none", StringComparison.OrdinalIgnoreCase) ||
                    (source.DetailPath != null || source.Format == "local-schema") &&
                    x.Contains("nofollow", StringComparison.OrdinalIgnoreCase)))
            {
                host.Problem("robots-header");
                host.Denied = true;
                return null;
            }
            if (response.StatusCode == HttpStatusCode.NotModified &&
                (request.Headers.IfNoneMatch.Count > 0 || request.Headers.IfModifiedSince != null)) return new(null);
            if (response.StatusCode != HttpStatusCode.OK)
            {
                host.Problem($"http-{(int)response.StatusCode}");
                return null;
            }
            return new(await response.Content.ReadAsStringAsync(token), response.Headers.ETag?.ToString(), response.Content.Headers.LastModified);
        }
        finally
        {
            host.Gate.Release();
        }
    }
}
