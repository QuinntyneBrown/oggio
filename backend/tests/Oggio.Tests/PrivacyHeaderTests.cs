// Acceptance Test
// Traces to: L2-090
// Description: Check nosniff, no-referrer, the permissions policy and year-long HSTS on every kind of response from both hosts, and that Development sends no HSTS.
using System.Net;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
namespace Oggio.Tests;

public class PrivacyHeaderTests
{
    private const string Family = "https://localhost", Admin = "https://admin.oggio.ca";

    // A page, a bundle, JSON, a refusal, a missing API route, the health check and a worker script.
    private static readonly string[] Paths =
        ["/", "/index.html", "/setup/name", "/health", "/api/household", "/api/today", "/api/unknown", "/api/admin/session", "/worker-a1_B2-z9.js", "/robots.txt", "/no-such-page.js"];

    private static string One(HttpResponseMessage response, string name) => Assert.Single(response.Headers.GetValues(name));

    [Theory]
    [InlineData(Family, "geolocation=(self), camera=(), microphone=()")]
    [InlineData(Admin, "geolocation=(), camera=(), microphone=()")]
    public async Task EveryResponseCarriesTheSamePrivacyHeaders(string host, string permissions)
    {
        await using var app = new FamilyHost();
        using var client = app.CreateClient(new() { BaseAddress = new Uri(host), AllowAutoRedirect = false });
        foreach (var path in Paths)
        {
            using var response = await client.GetAsync(path);
            var where = $"{host}{path} ({(int)response.StatusCode})";
            Assert.True("nosniff" == One(response, "X-Content-Type-Options"), where);
            Assert.True("no-referrer" == One(response, "Referrer-Policy"), where);
            Assert.True(permissions == One(response, "Permissions-Policy"), where);
            Assert.True("max-age=31536000; includeSubDomains" == One(response, "Strict-Transport-Security"), where);
        }
        // A refused write carries them too.
        using var refused = await client.PutAsync("/api/steps/about", new StringContent("[]"));
        Assert.Equal("nosniff", One(refused, "X-Content-Type-Options"));
    }

    [Fact]
    public async Task OnlyTheFamilyHostMayUseGeolocationAndNeitherMayUseTheCameraOrMicrophone()
    {
        await using var app = new FamilyHost();
        foreach (var host in new[] { Family, Admin })
        {
            using var client = app.CreateClient(new() { BaseAddress = new Uri(host) });
            var policy = One(await client.GetAsync("/"), "Permissions-Policy");
            Assert.Contains("camera=()", policy);
            Assert.Contains("microphone=()", policy);
            Assert.Equal(host == Family ? "geolocation=(self)" : "geolocation=()", policy.Split(", ")[0]);
            // Same-origin only: never a wildcard or another origin.
            Assert.DoesNotContain("*", policy);
            Assert.DoesNotContain("https://", policy);
        }
    }

    [Fact]
    public async Task DevelopmentSendsNoHstsSoLocalHttpStaysUsable()
    {
        var directory = Directory.CreateTempSubdirectory();
        try
        {
            await using var factory = new WebApplicationFactory<Program>();
            await using var host = factory.WithWebHostBuilder(builder => builder
                .UseWebRoot(Path.Combine(AppContext.BaseDirectory, "public")).UseEnvironment("Development").UseSetting("LocalDatabase", Path.Combine(directory.FullName, "dev.db")));
            using var client = host.CreateClient(new() { BaseAddress = new Uri(Family) });
            using var response = await client.GetAsync("/health");
            Assert.False(response.Headers.Contains("Strict-Transport-Security"));
            Assert.Equal("no-referrer", One(response, "Referrer-Policy"));
            Assert.Equal("nosniff", One(response, "X-Content-Type-Options"));
        }
        finally
        {
            Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
            try { directory.Delete(true); } catch (IOException) { }
        }
    }
}
