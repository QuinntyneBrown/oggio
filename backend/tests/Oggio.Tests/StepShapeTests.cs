// Acceptance Test
// Traces to: L2-093
// Description: Check the step answer shape limits (50 values, 100 characters) at and beyond the boundary, and that wrong types and malformed JSON return a safe 400 and change nothing.
using System.Net;
using System.Net.Http.Json;
using System.Text;
using Microsoft.AspNetCore.Mvc;
using Oggio.Domain;
namespace Oggio.Tests;

public class StepShapeTests
{
    private static async Task<(FamilyHost host, HttpClient browser)> Family()
    {
        var host = new FamilyHost();
        var browser = host.Browser();
        (await browser.PostAsync("/api/household", null)).EnsureSuccessStatusCode();
        (await browser.PutAsJsonAsync("/api/steps/about", new { name = "Ada", home = "kids" })).EnsureSuccessStatusCode();
        // A child partially answered in an earlier release must survive a failed group write.
        var saved = host.Store.Families.Values.Single();
        saved.Answers["child1-name"] = ["Mia"];
        saved.Answers["child1-age"] = ["6"];
        return (host, browser);
    }

    private static Task<HttpResponseMessage> Save(HttpClient browser, IEnumerable<string> interests) =>
        browser.PutAsJsonAsync("/api/steps/children", new { children = new[] { new { name = "Mia", age = 6, interests } } });

    private static async Task<string> FirstUnanswered(HttpClient browser)
    {
        var journey = (await browser.GetFromJsonAsync<Journey>("/api/household"))!;
        Assert.Equal("children", journey.Next);
        Assert.Equal(["Mia"], journey.Steps.Single(s => s.Key == "child1-name").Values!);
        Assert.Equal(["6"], journey.Steps.Single(s => s.Key == "child1-age").Values!);
        return journey.Steps.First(s => s.Values is null).Key;
    }

    private static async Task AssertSafeProblem(HttpResponseMessage response)
    {
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        var text = await response.Content.ReadAsStringAsync();
        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.Equal("Check your answer.", problem!.Detail);
        foreach (var leak in new[] { "Exception", "   at ", "Oggio.", "stackTrace", "errors" }) Assert.DoesNotContain(leak, text);
    }

    [Fact]
    public async Task FiftyValuesPassTheShapeCheckAndFiftyOneDoNot()
    {
        var (host, browser) = await Family();
        await using var _ = host;
        using var __ = browser;
        Assert.Equal("child1-interests", await FirstUnanswered(browser));
        // Question-specific validation is separate: the answers must also be known interests.
        await AssertSafeProblem(await Save(browser, Enumerable.Repeat("Swimming", 51)));
        await AssertSafeProblem(await Save(browser, Enumerable.Repeat("Swimming", 50).Append("Not an interest")));
        Assert.Equal("child1-interests", await FirstUnanswered(browser));
        Assert.Equal(HttpStatusCode.OK, (await Save(browser, Enumerable.Repeat("Swimming", 50))).StatusCode);
        var saved = await browser.GetFromJsonAsync<Journey>("/api/household");
        Assert.Equal("faith", saved!.Next);
        Assert.Contains("Swimming", saved.Steps.Single(step => step.Key == "child1-interests").Values!);
    }

    [Fact]
    public async Task ValuesOverOneHundredCharactersAreRefusedWhateverTheQuestion()
    {
        var (host, browser) = await Family();
        await using var _ = host;
        using var __ = browser;
        foreach (var length in new[] { 101, 200, 5000 })
            await AssertSafeProblem(await Save(browser, new[] { new string('a', length) }));
        // A value at the limit passes the shape check and is then judged by the question, which says so differently.
        var atLimit = await Save(browser, new[] { new string('a', 100) });
        Assert.Equal(HttpStatusCode.BadRequest, atLimit.StatusCode);
        Assert.Equal("Some answers need another look.", (await atLimit.Content.ReadFromJsonAsync<ProblemDetails>())!.Detail);
        Assert.Contains("Choose an option.", await atLimit.Content.ReadAsStringAsync());
        await AssertSafeProblem(await Save(browser, new[] { "Swimming", new string('a', 101) }));
        Assert.Equal("child1-interests", await FirstUnanswered(browser));
    }

    [Theory]
    [InlineData("{\"values\":[\"Swimming\"]}")]
    [InlineData("\"Swimming\"")]
    [InlineData("[1,2,3]")]
    [InlineData("[null]")]
    [InlineData("[[\"Swimming\"]]")]
    [InlineData("[true]")]
    [InlineData("[\"Swimming\"")]
    [InlineData("{")]
    [InlineData("not json")]
    [InlineData("{\"children\":[],\"children\":[]}")]
    [InlineData("{\"children\":[{\"name\":\"\\uDEAD\"}]}")]
    [InlineData("")]
    [InlineData("null")]
    public async Task WrongTypesAndMalformedJsonReturnASafeProblemAndChangeNothing(string body)
    {
        var (host, browser) = await Family();
        await using var _ = host;
        using var __ = browser;
        using var request = new HttpRequestMessage(HttpMethod.Put, "/api/steps/children") { Content = new StringContent(body, Encoding.UTF8, "application/json") };
        await AssertSafeProblem(await browser.SendAsync(request));
        Assert.Equal("child1-interests", await FirstUnanswered(browser));
    }
}
