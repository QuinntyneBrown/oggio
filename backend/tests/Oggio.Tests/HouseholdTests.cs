using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
namespace Oggio.Tests;

public class HouseholdTests
{
    [Fact]
    public async Task ResumesAndErasesAnAnonymousFamily()
    {
        await using var host = new FamilyHost();
        using var browser = host.Browser();
        var open = await browser.PostAsync("/api/household", null);
        open.EnsureSuccessStatusCode();
        var cookie = open.Headers.GetValues("Set-Cookie").Single().ToLowerInvariant();
        foreach (var attribute in new[] { "secure", "httponly", "samesite=lax", "max-age" }) Assert.Contains(attribute, cookie);
        Assert.Equal("name", await Next(open));
        Assert.Equal("partner", await Next(await browser.PutAsJsonAsync("/api/steps/name", new[] { "Ada" })));
        Assert.Equal("partner", await Next(await browser.GetAsync("/api/household")));
        Assert.Equal("partner", await Next(await browser.PostAsync("/api/household", null)));
        using var other = host.Browser();
        Assert.Equal(HttpStatusCode.Unauthorized, (await other.GetAsync("/api/household")).StatusCode);
        Assert.Single(host.Store.Families);
        Assert.Equal(HttpStatusCode.NoContent, (await browser.DeleteAsync("/api/household")).StatusCode);
        Assert.Empty(host.Store.Families);
    }

    [Fact]
    public async Task RejectsEmptyAndOutOfOrderAnswers()
    {
        await using var host = new FamilyHost();
        using var browser = host.Browser();
        await browser.PostAsync("/api/household", null);
        foreach (var key in new[] { "name", "kids" })
        {
            var result = await browser.PutAsJsonAsync("/api/steps/" + key, new[] { " " });
            Assert.Equal(HttpStatusCode.BadRequest, result.StatusCode);
            Assert.Equal("application/problem+json", result.Content.Headers.ContentType?.MediaType);
        }
        Assert.Equal("name", await Next(await browser.GetAsync("/api/household")));
    }
    private static async Task<string?> Next(HttpResponseMessage response) =>
        (await response.EnsureSuccessStatusCode().Content.ReadFromJsonAsync<JsonElement>()).GetProperty("next").GetString();
}
