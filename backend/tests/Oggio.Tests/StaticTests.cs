using System.Net;
namespace Oggio.Tests;

public class StaticTests
{
    [Fact]
    public async Task ServesDeepLinksButLeavesUnknownApiPathsAsProblems()
    {
        await using var host = new FamilyHost();
        using var client = host.Browser();
        Assert.Contains("og-root", await client.GetStringAsync("/setup/partner"));
        using var missing = await client.GetAsync("/api/unknown");
        Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);
        Assert.Equal("application/problem+json", missing.Content.Headers.ContentType?.MediaType);
    }
}
