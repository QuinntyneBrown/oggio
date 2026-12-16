// Acceptance Test
// Traces to: L2-158, L2-164, L2-094
// Description: A throttled or failed Google return takes a browser back to sign-in and gives an API client a safe problem document.
using System.Diagnostics;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
namespace Oggio.Tests;

public sealed class AccountCallbackResponseTests
{
    private const string Callback = "/auth/google/callback?code=private-code&state=";

    [Fact]
    public async Task TheCallbackTraceNamesTheRouteWithoutItsQuery()
    {
        var trace = ActivityTraceId.CreateRandom();
        var stopped = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        using var log = new LoggingTests.Capture(span =>
        {
            if (span.TraceId == trace) stopped.TrySetResult();
        });
        await using var site = new AccountSite(log: log);
        using var browser = site.Browser();
        browser.DefaultRequestHeaders.Add("traceparent", $"00-{trace}-{ActivitySpanId.CreateRandom()}-01");
        using var response = await browser.GetAsync(Callback + "private-state");
        Assert.Equal("/sign-in?state=error", response.Headers.Location?.OriginalString);
        // TestServer can deliver the redirect before ASP.NET Core has stopped the request span.
        await stopped.Task.WaitAsync(TimeSpan.FromSeconds(10));
        var request = Assert.Single(log.Spans, span => span.TraceId == trace);
        Assert.Equal("/auth/google/callback", request.GetTagItem("url.path"));
        Assert.Null(request.GetTagItem("url.query"));
    }

    [Fact]
    public async Task AThrottledReturnKeepsThe429AndTakesTheBrowserBackToSignIn()
    {
        using var log = new LoggingTests.Capture();
        await using var site = new AccountSite(log: log);
        using var browser = site.Browser();
        browser.DefaultRequestHeaders.Accept.ParseAdd("text/html,application/xhtml+xml,*/*;q=0.8");
        var sent = await AccountSite.Start(browser, "sign-up");
        var address = Callback + sent["state"];
        for (var i = 0; i < 30; i++)
        {
            using var ignored = await browser.GetAsync(Callback + "unknown");
            Assert.Equal(HttpStatusCode.Redirect, ignored.StatusCode);
        }
        using var limited = await browser.GetAsync(address);
        Assert.Equal(TimeSpan.FromSeconds(60), limited.Headers.RetryAfter?.Delta);
        Assert.Equal("0; url=/sign-in?state=limited", Assert.Single(limited.Headers.GetValues("Refresh")));
        Assert.Equal("no-referrer", Assert.Single(limited.Headers.GetValues("Referrer-Policy")));
        Assert.True(limited.Headers.CacheControl?.NoStore);
        await AssertProblem(limited, HttpStatusCode.TooManyRequests, "Too many tries. Wait a minute, then try again.");
        Assert.Equal(0, site.Google.Calls);
        Assert.Contains(log.Records, r => r.Text == "Sign-in stopped at limit");

        using var api = site.Browser();
        api.DefaultRequestHeaders.Accept.ParseAdd("application/problem+json,text/html;q=0");
        using var problem = await api.GetAsync(address);
        Assert.Equal(TimeSpan.FromSeconds(60), problem.Headers.RetryAfter?.Delta);
        Assert.False(problem.Headers.Contains("Refresh"));
        await AssertProblem(problem, HttpStatusCode.TooManyRequests, "Too many tries. Wait a minute, then try again.");
        site.Clock.Advance(TimeSpan.FromMinutes(1));
        site.Google.Answer(new("maya", "maya@example.test"), sent["nonce"]);
        using var allowed = await browser.GetAsync(address);
        Assert.Equal("/setup/about", allowed.Headers.Location?.OriginalString);
    }

    [Fact]
    public async Task AnOggioFailureReturnsToTheSignInPageWithoutExposingTheCallbackOrTheException()
    {
        using var log = new LoggingTests.Capture();
        await using var site = new AccountSite(log: log);
        using var browser = site.Browser();
        var sent = await AccountSite.Start(browser);
        var address = Callback + sent["state"];
        await using var db = site.Database();
        await db.Database.ExecuteSqlRawAsync("DROP TABLE AuthAttempts");

        browser.DefaultRequestHeaders.Accept.ParseAdd("text/html");
        using var failed = await browser.GetAsync(address);
        Assert.Equal(HttpStatusCode.Redirect, failed.StatusCode);
        Assert.Equal("/sign-in?state=failing", failed.Headers.Location?.OriginalString);
        Assert.Equal("no-referrer", Assert.Single(failed.Headers.GetValues("Referrer-Policy")));
        Assert.True(failed.Headers.CacheControl?.NoStore);
        Assert.False(failed.Headers.Contains("Set-Cookie"));
        Assert.Equal(0, site.Google.Calls);
        Assert.Contains(log.Records, r => r.Text == "Sign-in stopped at server" && r.Exception == null);
        Assert.DoesNotContain(log.Records, r => r.Text.Contains("private-code") || r.Text.Contains(sent["state"]));

        browser.DefaultRequestHeaders.Accept.Clear();
        using var problem = await browser.GetAsync(address);
        await AssertProblem(problem, HttpStatusCode.InternalServerError, "Couldn’t sign you in right now. Please try again in a moment.");
    }

    private static async Task AssertProblem(HttpResponseMessage response, HttpStatusCode status, string message)
    {
        Assert.Equal(status, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal((int)status, body.GetProperty("status").GetInt32());
        Assert.Equal(message, body.GetProperty("detail").GetString());
        Assert.DoesNotContain("private-code", body.ToString());
        Assert.DoesNotContain("AuthAttempts", body.ToString());
        Assert.False(body.TryGetProperty("exception", out _));
    }
}
