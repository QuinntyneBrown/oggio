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

    private sealed class Responses : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken token)
        {
            if (request.Headers.IfModifiedSince != null)
            {
                var response = new HttpResponseMessage(System.Net.HttpStatusCode.NotModified);
                response.Content.Headers.ContentLength = 500;
                return Task.FromResult(response);
            }
            var content = new StringContent(request.RequestUri!.AbsolutePath == "/robots.txt" ? "" : "café");
            // Decoding and chunked transfers can remove the length header.
            if (request.RequestUri.Host == "example.org") content.Headers.ContentLength = null;
            return Task.FromResult(new HttpResponseMessage { Content = content });
        }
    }
}
