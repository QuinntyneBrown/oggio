using System.Net;
namespace Oggio.Tests;

public class StaticTests
{
    [Fact]
    public async Task CachesOnlySuccessfulFingerprintedAssetsAndRevalidatesTheAppShell()
    {
        await using var host = new FamilyHost();
        using var client = host.Browser();
        client.DefaultRequestHeaders.AcceptEncoding.ParseAdd("br");
        using var asset = await client.GetAsync("/worker-a1_B2-z9.js");
        Assert.True(asset.IsSuccessStatusCode);
        Assert.True(asset.Headers.CacheControl?.Public);
        Assert.Equal(TimeSpan.FromDays(365), asset.Headers.CacheControl?.MaxAge);
        Assert.Contains("immutable", asset.Headers.CacheControl!.ToString());

        using var missing = await client.GetAsync("/chunk-AbcD1234.js");
        Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);
        Assert.False(missing.Headers.CacheControl?.Public ?? false);
        using var shell = await client.GetAsync("/ahead");
        Assert.True(shell.Headers.CacheControl?.NoCache);
        Assert.Contains("br", shell.Content.Headers.ContentEncoding);
        using var household = await client.PostAsync("/api/household", null);
        Assert.True(household.Headers.CacheControl?.NoStore);
        Assert.Empty(household.Content.Headers.ContentEncoding);
        using var discovery = await client.GetAsync("/api/discovery?days=7");
        Assert.True(discovery.Headers.CacheControl?.NoStore);
        Assert.Empty(discovery.Headers.CacheControl!.Extensions);
    }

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
