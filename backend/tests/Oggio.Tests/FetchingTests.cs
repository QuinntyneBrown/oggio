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
        Assert.Null(await fetch.Read(source, null, default));
        Assert.Single(stub.Calls);
    }
    [Fact]
    public async Task IdentifiesWaitsAndRevalidates()
    {
        using var stub = new WebStub("User-agent: *\nCrawl-delay: 15\nAllow: /\n");
        using var client = new HttpClient(stub);
        var delay = TimeSpan.Zero;
        var fetch = new PoliteFetcher(client, (d, _) => { delay += d; return Task.CompletedTask; });
        var download = await fetch.Read(source, new("url", default, "\"abc\"", default, []), default);
        Assert.NotNull(download);
        Assert.Null(download.Body);
        Assert.True(delay >= TimeSpan.FromSeconds(15));
        Assert.Contains("Oggio", stub.Calls.Last().Headers.UserAgent.ToString());
        Assert.Equal("\"abc\"", stub.Calls.Last().Headers.IfNoneMatch.Single().Tag);
    }
}
