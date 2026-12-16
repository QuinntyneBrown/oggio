// Acceptance Test
// Traces to: L2-119
// Description: Serve each Angular app's own entry point and assets and isolate private API routes by host.
using System.Net;

namespace Oggio.Tests;

public class AdminHostTests
{
    [Fact]
    public async Task RoutesTheSameDeepLinkToDifferentShellsAndIsolatesAssets()
    {
        await using var host = new FamilyHost();
        using var browser = host.Browser();
        foreach (var route in new[] { "/", "/index.html", "/sign-in", "/events", "/events/concert/images",
            "/carousels", "/carousels/new", "/carousels/unknown", "/home-page", "/admins" })
        {
            using var page = await browser.GetAsync("https://ADMIN.oggio.ca" + route);
            Assert.Contains("og-admin-root", await page.Content.ReadAsStringAsync());
            Assert.True(page.Headers.CacheControl?.NoCache);
            Assert.Contains("noindex", Assert.Single(page.Headers.GetValues("X-Robots-Tag")));
            var policy = Assert.Single(page.Headers.GetValues("Content-Security-Policy"));
            Assert.Contains("img-src 'self' data: blob:", policy);
            Assert.DoesNotContain("artsdata.ca", policy);
            Assert.Contains("og-root", await browser.GetStringAsync("https://oggio.ca" + route));
        }
        using var bundle = await browser.GetAsync("https://admin.oggio.ca/main-YxvwTz22.js");
        Assert.Contains("Admin bundle", await bundle.Content.ReadAsStringAsync());
        Assert.True(bundle.Headers.CacheControl?.Public);
        Assert.Contains("immutable", bundle.Headers.CacheControl!.ToString());
        Assert.Equal("Healthy", await browser.GetStringAsync("https://admin.oggio.ca/health"));
        using var session = await browser.GetAsync("https://admin.oggio.ca/api/admin/session");
        Assert.Equal(HttpStatusCode.OK, session.StatusCode);
        Assert.True(session.Headers.CacheControl?.NoStore);
        Assert.Equal("application/json", session.Content.Headers.ContentType?.MediaType);
    }

    [Theory]
    [InlineData("https://admin.oggio.ca/worker-a1_B2-z9.js")]
    [InlineData("https://admin.oggio.ca/api/household")]
    [InlineData("https://admin.oggio.ca/api/discovery")]
    [InlineData("https://admin.oggio.ca/api/admin/missing")]
    [InlineData("https://oggio.ca/main-YxvwTz22.js")]
    [InlineData("https://oggio.ca/admin/index.html")]
    [InlineData("https://www.oggio.ca/api/admin/google")]
    [InlineData("https://oggio.ca/api/admin/session")]
    [InlineData("https://oggio.ca/API/Admin/Google")]
    [InlineData("https://admin.oggio.ca.example.org/api/admin/google")]
    [InlineData("https://localhost/api/admin/google")]
    public async Task DoesNotServeForeignAssetsOrApis(string url)
    {
        await using var host = new FamilyHost();
        using var browser = host.Browser();
        using var response = await browser.GetAsync(url);
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        if (url.Contains("/api/", StringComparison.OrdinalIgnoreCase))
        {
            Assert.True(response.Headers.CacheControl?.NoStore);
            Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        }
    }
}
