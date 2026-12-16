// Acceptance Test
// Traces to: L2-092
// Description: Allow sixty writes per household in 60 seconds, refuse the sixty-first with Retry-After and no change, and leave other households, reads and creation accounting alone.
using System.Net;
using System.Net.Http.Json;
using Microsoft.Extensions.DependencyInjection;
using Oggio.Domain;
namespace Oggio.Tests;

public class WriteLimitTests
{
    private static async Task<HttpResponseMessage> Save(HttpClient browser, string name) =>
        await browser.PutAsJsonAsync("/api/steps/about", new { name, home = "solo" });

    private static async Task<string> Name(HttpClient browser) =>
        (await browser.GetFromJsonAsync<Journey>("/api/household"))!.Steps.First(step => step.Key == "name").Values!.Single();

    [Fact]
    public async Task SixtyWritesPassAndTheSixtyFirstChangesNothingUntilItIsRetried()
    {
        await using var host = new FamilyHost();
        var clock = (Clock)host.Services.GetRequiredService<TimeProvider>();
        using var browser = host.Browser();
        (await browser.PostAsync("/api/household", null)).EnsureSuccessStatusCode();
        for (var i = 1; i <= 60; i++) Assert.Equal(HttpStatusCode.OK, (await Save(browser, "Ada")).StatusCode);

        var refused = await Save(browser, "Mia");
        Assert.Equal(HttpStatusCode.TooManyRequests, refused.StatusCode);
        Assert.Equal(60, int.Parse(refused.Headers.GetValues("Retry-After").Single()));
        Assert.Equal("application/problem+json", refused.Content.Headers.ContentType?.MediaType);
        // Reads are never limited, and the stored answer is the last one that was saved.
        for (var i = 0; i < 100; i++) Assert.Equal(HttpStatusCode.OK, (await browser.GetAsync("/api/household")).StatusCode);
        Assert.Equal("Ada", await Name(browser));
        // Refused writes spend nothing, so they do not push the wait out.
        for (var i = 0; i < 5; i++) Assert.Equal(HttpStatusCode.TooManyRequests, (await Save(browser, "Mia")).StatusCode);

        clock.Advance(TimeSpan.FromSeconds(60));
        Assert.Equal(HttpStatusCode.OK, (await Save(browser, "Mia")).StatusCode);
        Assert.Equal("Mia", await Name(browser));
    }

    [Fact]
    public async Task EachHouseholdHasItsOwnAllowanceAndCreationIsCountedApart()
    {
        await using var host = new FamilyHost();
        using var busy = host.Browser();
        using var other = host.Browser();
        (await busy.PostAsync("/api/household", null)).EnsureSuccessStatusCode();
        (await other.PostAsync("/api/household", null)).EnsureSuccessStatusCode();
        for (var i = 0; i < 60; i++) (await Save(busy, "Ada")).EnsureSuccessStatusCode();
        Assert.Equal(HttpStatusCode.TooManyRequests, (await Save(busy, "Ada")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await Save(other, "Leo")).StatusCode);
        Assert.Equal("Leo", await Name(other));
        // Reopening and creating are not writes of a household, and a busy household does not block them.
        Assert.Equal(HttpStatusCode.OK, (await busy.PostAsync("/api/household", null)).StatusCode);
        using var fresh = host.Browser();
        Assert.Equal(HttpStatusCode.OK, (await fresh.PostAsync("/api/household", null)).StatusCode);
    }

    [Fact]
    public async Task ErasingEverythingIsAWriteLikeAnyOther()
    {
        await using var host = new FamilyHost();
        using var browser = host.Browser();
        (await browser.PostAsync("/api/household", null)).EnsureSuccessStatusCode();
        for (var i = 0; i < 60; i++) (await Save(browser, "Ada")).EnsureSuccessStatusCode();
        Assert.Equal(HttpStatusCode.TooManyRequests, (await browser.DeleteAsync("/api/household")).StatusCode);
        Assert.Single(host.Store.Families);
    }
}
