// Acceptance Test
// Traces to: L2-092
// Description: Allow ten household creations per client address in 60 seconds, refuse the eleventh with Retry-After and no row or cookie, and spend nothing on reopening.
using System.Net;
using Microsoft.Extensions.DependencyInjection;
namespace Oggio.Tests;

public class CreationLimitTests
{
    private static HttpClient Window(FamilyHost host) => host.Browser();
    private static Task<HttpResponseMessage> Create(HttpClient browser, string? address = null)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, "/api/household");
        if (address is not null) request.Headers.Add("X-Forwarded-For", address);
        return browser.SendAsync(request);
    }

    [Fact]
    public async Task TenCreationsPassAndTheEleventhGets429WithRetryAfterAndNothingSaved()
    {
        await using var host = new FamilyHost();
        var clock = (Clock)host.Services.GetRequiredService<TimeProvider>();
        for (var i = 0; i < 10; i++)
        {
            using var window = Window(host);
            var created = await Create(window);
            Assert.Equal(HttpStatusCode.OK, created.StatusCode);
            Assert.True(created.Headers.Contains("Set-Cookie"));
            clock.Advance(TimeSpan.FromSeconds(1));
        }
        Assert.Equal(10, host.Store.Families.Count);

        using var eleventh = Window(host);
        var refused = await Create(eleventh);
        Assert.Equal(HttpStatusCode.TooManyRequests, refused.StatusCode);
        Assert.False(refused.Headers.Contains("Set-Cookie"));
        var wait = int.Parse(refused.Headers.GetValues("Retry-After").Single());
        // The first creation was ten seconds ago, so the window frees in fifty.
        Assert.Equal(50, wait);
        Assert.Equal("application/problem+json", refused.Content.Headers.ContentType?.MediaType);
        Assert.Equal(10, host.Store.Families.Count);
        Assert.Equal(HttpStatusCode.Unauthorized, (await eleventh.GetAsync("/api/household")).StatusCode);

        // A new window permits creation again, one allowance at a time.
        clock.Advance(TimeSpan.FromSeconds(wait));
        Assert.Equal(HttpStatusCode.OK, (await Create(eleventh)).StatusCode);
        Assert.Equal(HttpStatusCode.TooManyRequests, (await Create(Window(host))).StatusCode);
        Assert.Equal(11, host.Store.Families.Count);
    }

    [Fact]
    public async Task ReopeningAnExistingHouseholdSpendsNothing()
    {
        await using var host = new FamilyHost();
        using var first = Window(host);
        (await Create(first)).EnsureSuccessStatusCode();
        // The cookie from the first creation is kept by the client, so these are reopenings.
        var cookie = (await first.PostAsync("/api/household", null)).StatusCode;
        Assert.Equal(HttpStatusCode.OK, cookie);
        for (var i = 0; i < 25; i++) Assert.Equal(HttpStatusCode.OK, (await first.PostAsync("/api/household", null)).StatusCode);
        for (var i = 0; i < 9; i++) Assert.Equal(HttpStatusCode.OK, (await Create(Window(host))).StatusCode);
        Assert.Equal(HttpStatusCode.TooManyRequests, (await Create(Window(host))).StatusCode);
        Assert.Equal(10, host.Store.Families.Count);
        Assert.Equal(HttpStatusCode.OK, (await first.PostAsync("/api/household", null)).StatusCode);
    }

    [Fact]
    public async Task EachClientAddressHasItsOwnAllowance()
    {
        await using var host = new FamilyHost();
        for (var i = 0; i < 10; i++) Assert.Equal(HttpStatusCode.OK, (await Create(Window(host), "203.0.113.7")).StatusCode);
        Assert.Equal(HttpStatusCode.TooManyRequests, (await Create(Window(host), "203.0.113.7")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await Create(Window(host), "203.0.113.8")).StatusCode);
        // A caller cannot choose the address the ingress adds, which is the last entry.
        Assert.Equal(HttpStatusCode.TooManyRequests, (await Create(Window(host), "198.51.100.1, 203.0.113.7")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await Create(Window(host), "203.0.113.7, 203.0.113.9")).StatusCode);
    }
}
