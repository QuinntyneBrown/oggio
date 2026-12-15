// Acceptance Test
// Traces to: L2-054, L2-055
// Description: Verify unapproved sources are skipped and fetching is polite: robots rules, identification, delays, redirects and validators.
using Oggio.Application.Discovery;
using Oggio.Infrastructure.Discovery;
namespace Oggio.Tests;

public class FetchingTests
{
    private readonly Source source = new("Ottawa", "rss", new Uri("https://example.org/public"), "America/Toronto", true, "allowed", []);
    [Fact]
    public async Task SkipsUnapprovedAndForbidden()
    {
        using var stub = new WebStub("User-agent: *\nDisallow: /public\n");
        using var client = new HttpClient(stub);
        var fetch = new PoliteFetcher(client, (_, _) => Task.CompletedTask);
        await fetch.Read(source with { Approved = false }, null, default);
        Assert.Empty(stub.Calls);
        Assert.Equal(0, fetch.Totals.Requests);
        Assert.Null(await fetch.Read(source, null, default));
        Assert.Single(stub.Calls);
        Assert.Equal(1, fetch.Totals.Policies);
        Assert.Equal(1, fetch.Totals.Requests);
        Assert.Equal(1, Assert.Single(fetch.ByHost).Problems!["robots-disallow"]);
    }

    [Fact]
    public async Task CountsFailuresWithoutReportingExceptionContentOrRetryingARestrictedHost()
    {
        using var stub = new Interrupted();
        using var client = new HttpClient(stub);
        var fetch = new PoliteFetcher(client, (_, _) => Task.CompletedTask);
        Source Page(string path) => source with { Url = new Uri(source.Url, path) };
        await Assert.ThrowsAsync<HttpRequestException>(() => fetch.Read(Page("/sensitive?query=secret"), null, default));
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => fetch.Read(Page("/timeout"), null, default));
        Assert.Null(await fetch.Read(Page("/denied"), null, default));
        Assert.Null(await fetch.Read(Page("/missing"), null, default));
        var first = Assert.Single(fetch.ByHost);
        Assert.Null(await fetch.Read(Page("/limit"), null, default));
        Assert.Null(await fetch.Read(Page("/later"), null, default));
        var publisher = Assert.Single(fetch.ByHost);
        Assert.Equal(6, publisher.Requests);
        Assert.Equal(4, publisher.Responses);
        Assert.Equal(1, publisher.Problems!["request-ResponseEnded"]);
        Assert.Equal(1, publisher.Problems["timeout"]);
        Assert.Equal(1, publisher.Problems["robots-header"]);
        Assert.Equal(1, publisher.Problems["http-404"]);
        Assert.Equal(1, publisher.Problems["http-429"]);
        Assert.Equal(4, first.Problems!.Count);
        var json = System.Text.Json.JsonSerializer.Serialize(fetch.ByHost);
        Assert.DoesNotContain("secret", json);
        Assert.DoesNotContain("/sensitive", json);
        Assert.DoesNotContain("private", json);
    }

    private sealed class Interrupted : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken token)
        {
            var result = request.RequestUri!.AbsolutePath switch
            {
                "/robots.txt" => new HttpResponseMessage { Content = new StringContent("User-agent: *\nAllow: /") },
                "/sensitive" => throw new HttpRequestException(HttpRequestError.ResponseEnded, "private " + request.RequestUri),
                "/timeout" => throw new TaskCanceledException("private message"),
                "/denied" => new HttpResponseMessage { Headers = { { "X-Robots-Tag", "noindex" } } },
                "/missing" => new HttpResponseMessage(System.Net.HttpStatusCode.NotFound),
                "/limit" => new HttpResponseMessage(System.Net.HttpStatusCode.TooManyRequests),
                _ => throw new InvalidOperationException("Unexpected request.")
            };
            return Task.FromResult(result);
        }
    }
    [Fact]
    public async Task KeepsUnrelatedNumberedCrawlersInTheirOwnGroups()
    {
        const string rules = """
            User-agent: *
            Disallow: /staff
            Crawl-delay: 21
            User-agent: Index42Bot
            Disallow: /
            User-agent: Other
            Allow: /
            User-agent: *
            Disallow: /private
            Crawl-delay: 33
            """;
        using var stub = new Responses(rules);
        using var client = new HttpClient(stub);
        var pauses = new List<TimeSpan>();
        var fetch = new PoliteFetcher(client, (d, _) => { pauses.Add(d); return Task.CompletedTask; });
        Assert.NotNull(await fetch.Read(source, null, default));
        Assert.Null(await fetch.Read(source with { Url = new(source.Url, "/staff/shifts") }, null, default));
        Assert.Null(await fetch.Read(source with { Url = new(source.Url, "/private") }, null, default));
        Assert.Equal(TimeSpan.FromSeconds(33), Assert.Single(pauses));
        Assert.Equal(2, fetch.Totals.Requests);
    }

    [Theory]
    [InlineData("User-agent: *\nDisallow: /\nUser-agent: Tool7\nAllow: /")]
    [InlineData("User-agent: Tool7\nUser-agent: *\nDisallow: /public\n")]
    [InlineData("User-agent: *\nUser-agent: Tool7\nDisallow: /public\n")]
    [InlineData("User-agent: *\nDisallow: /public\nUser-agent: *\nDisallow: /other\n")]
    [InlineData("User-agent: *\nDisallow: /other\nUser-agent: *\nDisallow: /public\n")]
    [InlineData("User-agent: oggio\nDisallow: /public\nUser-agent: OGGIO\nDisallow: /other\n")]
    [InlineData("User-agent: oggio\nDisallow: /other\nUser-agent: OGGIO\nDisallow: /public\n")]
    [InlineData("User-agent: *\nAllow: /\nUser-agent: Oggio\nDisallow: /public\n")]
    [InlineData("User-agent: Oggio\nDisallow: /public\nUser-agent: *\nAllow: /\n")]
    [InlineData("User-agent: *\nAllow: /\nDisallow: /public\n")]
    [InlineData("User-agent: *\nAllow: /\nUser-agent: *\nDisallow: /public\n")]
    [InlineData("User-agent: *\nAllow: /\nUser-agent: Case10\nUser-agent: OgGiO\nDisallow: /public # private")]
    [InlineData("User-agent: *\nAllow: /\nUser-agent: Oggio\nCrawl-delay: 10\nDisallow: /public")]
    public async Task CombinesRestrictionsForTheSameAgent(string policy)
    {
        using var stub = new Responses(policy);
        using var client = new HttpClient(stub);
        var fetch = new PoliteFetcher(client, (_, _) => Task.CompletedTask);
        Assert.Null(await fetch.Read(source, null, default));
        Assert.Equal(1, fetch.Totals.Requests);
    }

    [Fact]
    public async Task CombinesPathRulesFromMultipleGroupsAndChecksEachQuery()
    {
        const string lines = """
            User-Agent: *
            Disallow: /private/
            Disallow: /*?export=
            Disallow: /*&export=
            User-agent: Feed9
            Allow: /
            User-agent: * # all other agents
            Allow: /private/open/
            Disallow: /events/photo/
            """;
        using var stub = new Responses("\uFEFF" + lines.Replace("\n", "\r\n"));
        using var client = new HttpClient(stub);
        var fetch = new PoliteFetcher(client, (_, _) => Task.CompletedTask);
        foreach (var path in new[] { "/private/open/show", "/events/month/", "/events/name/", "/private" })
            Assert.NotNull(await fetch.Read(source with { Url = new(source.Url, path) }, null, default));
        foreach (var path in new[] { "/private/show", "/events/photo/", "/events/month/?export=yes", "/?k=v&export=1" })
            Assert.Null(await fetch.Read(source with { Url = new(source.Url, path) }, null, default));
        Assert.Equal(5, fetch.Totals.Requests);
        Assert.Equal(1, fetch.Totals.Policies);
    }

    [Fact]
    public async Task IdentifiesWaitsAndRevalidates()
    {
        using var stub = new WebStub("User-agent: *\nCrawl-delay: 15\nAllow: /\n");
        using var client = new HttpClient(stub);
        var delay = TimeSpan.Zero;
        var fetch = new PoliteFetcher(client, (d, _) => { delay += d; return Task.CompletedTask; });
        var download = await fetch.Read(source, new(source.Url.AbsoluteUri, default, "\"abc\"", default, []), default);
        Assert.NotNull(download);
        Assert.Null(download.Body);
        Assert.True(delay >= TimeSpan.FromSeconds(15));
        Assert.Contains("Oggio", stub.Calls.Last().Headers.UserAgent.ToString());
        Assert.Equal("\"abc\"", stub.Calls.Last().Headers.IfNoneMatch.Single().Tag);
        Assert.Equal(1, fetch.Totals.Conditional);
        Assert.Equal(1, fetch.Totals.NotModified);
    }

    [Fact]
    public async Task UnsolicitedNotModifiedCannotRefreshAnotherUrlOrAFeedWithoutValidators()
    {
        using var stub = new WebStub("User-agent: *\nAllow: /\n");
        using var client = new HttpClient(stub);
        var fetch = new PoliteFetcher(client, (_, _) => Task.CompletedTask);
        Assert.Null(await fetch.Read(source,
            new(source.Url.AbsoluteUri + "?tomorrow", default, "\"abc\"", DateTimeOffset.UnixEpoch, []), default));
        foreach (var tag in new string?[] { "*", "bogus", null })
            Assert.Null(await fetch.Read(source, new(source.Url.AbsoluteUri, default, tag, null, []), default));
        Assert.Equal(0, fetch.Totals.Conditional);
    }

    [Fact]
    public async Task CountsOnePolicyPerHostAndOnlyDownloadedResponseBodies()
    {
        using var stub = new Responses();
        using var client = new HttpClient(stub);
        var fetch = new PoliteFetcher(client, (_, _) => Task.CompletedTask);
        var first = await fetch.Read(source, null, default);
        await fetch.Read(source with { Url = new(source.Url, "next") },
            new(new Uri(source.Url, "next").AbsoluteUri, default, null, DateTimeOffset.UnixEpoch, []), default);
        await fetch.Read(source with { Url = new("https://other.example/data") }, null, default);
        Assert.Equal("café", first!.Body);
        Assert.Equal(new PoliteFetcher.Traffic(2, 5, 2, 1, 1, 5, 10, 0), fetch.Totals);
        Assert.Equal([
            new PoliteFetcher.Publisher("example.org", 3, 1, 1, 1, 3, 5, 0, 20),
            new PoliteFetcher.Publisher("other.example", 2, 1, 0, 0, 2, 5, 0, 10)
        ], fetch.ByHost);
    }

    [Theory]
    [InlineData("User-agent: * \nCrawl-Delay: 20\n", 20)]
    [InlineData("User-agent: *\n\n# Leave some room\nCrawl-delay: 120\n", 120)]
    [InlineData("User-agent: *\nCrawl-delay: 2\n", 10)]
    [InlineData("User-agent: *\nCrawl-delay: 61\nUser-agent: *\nCrawl-delay: 11\n", 61)]
    [InlineData("User-agent: OGGIO\nCrawl-delay: 17 # seconds\nUser-agent: oGgIo\nCrawl-delay: 9\n", 17)]
    [InlineData("User-agent: *\nUser-agent: ABC7\nCrawl-delay: 19\n", 19)]
    [InlineData("User-agent: *\nCrawl-delay: 15\nUser-agent: Other8\nCrawl-delay: 60\n", 15)]
    public async Task RespectsLongDelaysOnEveryPage(string policy, int seconds)
    {
        using var stub = new WebStub(policy);
        using var client = new HttpClient(stub);
        var pauses = new List<TimeSpan>();
        var fetch = new PoliteFetcher(client, (d, _) => { pauses.Add(d); return Task.CompletedTask; });
        for (var i = 0; i < 3; i++)
            await fetch.Read(source with { Url = new(source.Url, "/upcoming/" + i) }, null, default);
        Assert.Equal(1, fetch.Totals.Policies);
        Assert.Equal(Enumerable.Repeat(TimeSpan.FromSeconds(seconds), 3), pauses);
        Assert.Equal(seconds * 3, Assert.Single(fetch.ByHost).RequestedDelaySeconds);
    }

    private sealed class Responses(string robots = "") : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken token)
        {
            if (request.Headers.IfModifiedSince != null)
            {
                var response = new HttpResponseMessage(System.Net.HttpStatusCode.NotModified);
                response.Content.Headers.ContentLength = 500;
                return Task.FromResult(response);
            }
            var content = new StringContent(request.RequestUri!.AbsolutePath == "/robots.txt" ? robots : "café");
            // Decoding and chunked transfers can remove the length header.
            if (request.RequestUri.Host == "example.org") content.Headers.ContentLength = null;
            return Task.FromResult(new HttpResponseMessage { Content = content });
        }
    }
}
