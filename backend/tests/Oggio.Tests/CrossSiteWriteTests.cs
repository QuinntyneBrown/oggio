// Acceptance Test
// Traces to: L2-091
// Description: Refuse API writes from another origin or a cross-site request before they change data, and keep same-origin writes, reads and header-less clients working.
using System.Net;
using System.Net.Http.Json;
namespace Oggio.Tests;

public class CrossSiteWriteTests
{
    private static HttpRequestMessage Write(HttpMethod method, string path, string? origin = null, string? site = null)
    {
        var request = new HttpRequestMessage(method, path) { Content = JsonContent.Create(new { name = "Ada", home = "solo" }) };
        if (origin is not null) request.Headers.Add("Origin", origin);
        if (site is not null) request.Headers.Add("Sec-Fetch-Site", site);
        return request;
    }

    [Theory]
    [InlineData("https://evil.example", null)]
    [InlineData("https://localhost.evil.example", null)]
    [InlineData("https://localhost:8443", null)]
    [InlineData("null", null)]
    [InlineData("not a url", null)]
    [InlineData(null, "cross-site")]
    // Each header refuses on its own: a matching Origin does not excuse a cross-site request.
    [InlineData("https://localhost", "cross-site")]
    public async Task RefusesForeignWritesBeforeTheyChangeData(string? origin, string? site)
    {
        await using var host = new FamilyHost();
        using var browser = host.Browser();
        // One real household so a refused delete or replace would be visible.
        (await browser.PostAsync("/api/household", null)).EnsureSuccessStatusCode();
        Assert.Single(host.Store.Families);

        foreach (var method in new[] { HttpMethod.Post, HttpMethod.Put, HttpMethod.Delete })
        {
            var path = method == HttpMethod.Put ? "/api/steps/about" : "/api/household";
            var refused = await browser.SendAsync(Write(method, path, origin, site));
            Assert.Equal(HttpStatusCode.Forbidden, refused.StatusCode);
        }
        Assert.Single(host.Store.Families);
        var state = await browser.GetFromJsonAsync<Oggio.Domain.Journey>("/api/household");
        Assert.Equal("about", state!.Next);
    }

    [Theory]
    [InlineData("https://localhost", "same-origin")]
    [InlineData("https://LOCALHOST", null)]
    [InlineData(null, "same-origin")]
    [InlineData(null, "none")]
    [InlineData(null, "same-site")]
    // Absent headers are a script, a test or an older browser. The cookie is SameSite=Lax.
    [InlineData(null, null)]
    public async Task AllowsSameOriginAndHeaderlessWrites(string? origin, string? site)
    {
        await using var host = new FamilyHost();
        using var browser = host.Browser();
        (await browser.SendAsync(Write(HttpMethod.Post, "/api/household", origin, site))).EnsureSuccessStatusCode();
        Assert.Equal(HttpStatusCode.OK, (await browser.SendAsync(Write(HttpMethod.Put, "/api/steps/about", origin, site))).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await browser.SendAsync(Write(HttpMethod.Delete, "/api/household", origin, site))).StatusCode);
        Assert.Empty(host.Store.Families);
    }

    [Fact]
    public async Task ReadsStayUsableFromAnotherSite()
    {
        await using var host = new FamilyHost();
        using var browser = host.Browser();
        (await browser.PostAsync("/api/household", null)).EnsureSuccessStatusCode();
        foreach (var path in new[] { "/api/household", "/api/discovery?days=7" })
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, path);
            request.Headers.Add("Origin", "https://evil.example");
            request.Headers.Add("Sec-Fetch-Site", "cross-site");
            Assert.NotEqual(HttpStatusCode.Forbidden, (await browser.SendAsync(request)).StatusCode);
        }
    }

    [Fact]
    public async Task TheAdminHostRefusesForeignWritesBeforeSignInIsChecked()
    {
        await using var host = new AdminApiTests.Site();
        using var admin = host.CreateClient(new() { BaseAddress = new Uri("https://admin.oggio.ca"), AllowAutoRedirect = false });
        HttpRequestMessage Admin(string? origin, string? site)
        {
            var request = Write(HttpMethod.Post, "/api/admin/admins", origin, site);
            request.Headers.Add("X-Oggio-Admin", "1");
            return request;
        }
        Assert.Equal(HttpStatusCode.Forbidden, (await admin.SendAsync(Admin("https://evil.example", null))).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await admin.SendAsync(Admin(null, "cross-site"))).StatusCode);
        // The same site's own page passes this check and is stopped later by sign-in.
        Assert.Equal(HttpStatusCode.Unauthorized, (await admin.SendAsync(Admin("https://admin.oggio.ca", "same-origin"))).StatusCode);
        // Sign-in and the X-Oggio-Admin header checks of AdminApiTests still apply after this one.
    }
}
