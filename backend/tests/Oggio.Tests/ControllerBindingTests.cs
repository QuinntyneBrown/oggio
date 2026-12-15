// Acceptance Test
// Traces to: L2-093, L2-102
// Description: Verify malformed bodies return safe problem responses and missing plan fields reach validation.
using System.Net;
using System.Net.Http.Json;
using System.Text;
using Microsoft.AspNetCore.Mvc;
namespace Oggio.Tests;

// L2-102. Controller model binding failures use the same safe problem format as handler validation.
public class ControllerBindingTests
{
    [Theory]
    [InlineData("PUT", "/api/steps/interests", "{\"not\":\"an array\"}")]
    [InlineData("POST", "/api/location", "{\"lat\":43.65}")]
    [InlineData("POST", "/api/commitments", "[1,2,3]")]
    [InlineData("POST", "/api/commitments", "{\"name\":")]
    public async Task MalformedBodiesReturnSafeProblems(string method, string path, string body)
    {
        await using var host = new FamilyHost();
        using var browser = host.Browser();
        (await browser.PostAsync("/api/household", null)).EnsureSuccessStatusCode();
        using var request = new HttpRequestMessage(new HttpMethod(method), path) { Content = new StringContent(body, Encoding.UTF8, "application/json") };
        using var response = await browser.SendAsync(request);
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        Assert.Equal("no-store", response.Headers.CacheControl?.ToString());
        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.Equal("Check your answer.", problem!.Detail);
        Assert.DoesNotContain("errors", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task MissingPlanFieldsReachHandlerValidation()
    {
        await using var host = new FamilyHost();
        using var browser = host.Browser();
        (await browser.PostAsync("/api/household", null)).EnsureSuccessStatusCode();
        using var response = await browser.PostAsJsonAsync("/api/commitments", new { day = "Monday" });
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }
}
