// Acceptance Test
// Traces to: L2-090, L2-181, L2-168, L2-214
// Description: Verify static asset caching, page connection limits and deep link serving.
using System.Net;
namespace Oggio.Tests;

public class StaticTests
{
    [Fact]
    public async Task TheExportPageNeverStoresTheShellAndSendsNoReferrer()
    {
        await using var host = new FamilyHost();
        using var client = host.Browser();
        using var response = await client.GetAsync("/account/export#t=scanner");
        response.EnsureSuccessStatusCode();
        Assert.True(response.Headers.CacheControl?.NoStore, response.Headers.CacheControl?.ToString());
        Assert.Equal("no-referrer", Assert.Single(response.Headers.GetValues("Referrer-Policy")));
        Assert.Equal("noindex", Assert.Single(response.Headers.GetValues("X-Robots-Tag")));
        Assert.DoesNotContain("scanner", await response.Content.ReadAsStringAsync());
    }

    [Theory]
    [InlineData("/sign-in?return=%2F", true)]
    [InlineData("/sign-up", true)]
    [InlineData("/", false)]
    [InlineData("/today", false)]
    public async Task OnlyAccountEntryPreloadsTheLazySignInPage(string path, bool preload)
    {
        await using var host = new FamilyHost();
        using var client = host.Browser();
        using var entry = await client.GetAsync(path);
        entry.EnsureSuccessStatusCode();
        Assert.True(entry.Headers.CacheControl?.NoCache);
        var html = await entry.Content.ReadAsStringAsync();
        Assert.Contains("og-root", html);
        Assert.Equal(preload, html.Contains("modulepreload"));
    }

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
    public async Task ConnectsPagesOnlyToOggioAndKeepsTheSearchWorkerOffline()
    {
        await using var app = new FamilyHost();
        using var client = app.Browser();
        foreach (var name in new[] { "/explore", "/ahead", "/account", "/index.html" })
        {
            using var shell = await client.GetAsync(name);
            var policy = Assert.Single(shell.Headers.GetValues("Content-Security-Policy"));
            Assert.Contains("script-src 'self';", policy);
            Assert.Contains("frame-ancestors 'none'", policy);
            Assert.Contains("worker-src 'self';", policy);
            Assert.Contains("connect-src 'self';", policy);
            // The only outside address and wildcard is the host of a signed-in member's Google photo (L2-181).
            Assert.EndsWith("img-src 'self' data: https://*.googleusercontent.com", policy);
            Assert.DoesNotContain("https:", policy.Replace("https://*.googleusercontent.com", ""));
            Assert.DoesNotContain("*", policy.Replace("https://*.googleusercontent.com", ""));
            Assert.Equal("no-referrer", Assert.Single(shell.Headers.GetValues("Referrer-Policy")));
            Assert.Equal("nosniff", Assert.Single(shell.Headers.GetValues("X-Content-Type-Options")));
            Assert.Contains("camera=()", Assert.Single(shell.Headers.GetValues("Permissions-Policy")));
            Assert.Contains("max-age=31536000", Assert.Single(shell.Headers.GetValues("Strict-Transport-Security")));
        }
        using var worker = await client.GetAsync("/worker-a1_B2-z9.js");
        Assert.Contains("connect-src 'none'", Assert.Single(worker.Headers.GetValues("Content-Security-Policy")));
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
