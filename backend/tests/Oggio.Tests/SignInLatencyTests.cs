// Acceptance Test
// Traces to: L2-168
// Description: Two hundred warm sign-in starts and returns are timed on the server, with Oggio's own work separated from the provider's answer.
using System.Diagnostics;
using System.Net;
using Xunit.Abstractions;
using static Oggio.Tests.AccountSite;

namespace Oggio.Tests;

public class SignInLatencyTests(ITestOutputHelper output)
{
    private const int WarmUp = 30, Measured = 200;
    private static readonly GooglePerson Owner = new("latency-subject", "maya.rossi@example.test");

    [Trait("Category", "Scale")]
    [Fact]
    public async Task TwoHundredWarmStartsMeetTheServerBudget()
    {
        using var reads = new Spans(Measured);
        await using var site = new AccountSite(log: reads.Log);
        using var browser = site.Browser();
        for (var i = 0; i < WarmUp; i++)
        {
            if (i % 10 == 0) site.Clock.Advance(TimeSpan.FromMinutes(1));
            await Start(browser);
        }
        reads.Mark(browser);
        for (var i = 0; i < Measured; i++)
        {
            // The real limit is 10 starts a minute. The fixture clock does not affect Activity.Duration.
            if (i % 10 == 0) site.Clock.Advance(TimeSpan.FromMinutes(1));
            await Start(browser);
        }
        Judge("POST /api/auth/google/start", await reads.Completed("api/auth/google/start"), 100);
    }

    [Trait("Category", "Scale")]
    [Fact]
    public async Task TwoHundredWarmReturnsMeetTheServerBudget()
    {
        using var reads = new Spans(Measured);
        await using var site = new AccountSite(log: reads.Log);
        using var browser = site.Browser();
        Assert.Equal("/setup/about", await site.SignIn(browser, Owner, "sign-up"));
        async Task Return(bool measured)
        {
            site.Clock.Advance(TimeSpan.FromMinutes(1));
            var sent = await Start(browser);
            site.Google.Answer(Owner, sent["nonce"]);
            if (measured) reads.Mark(browser);
            using var response = await browser.GetAsync($"/auth/google/callback?code=timed-{site.Google.Calls}&state={sent["state"]}");
            Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
            Assert.Equal("/setup/about", response.Headers.Location?.OriginalString);
            browser.DefaultRequestHeaders.Remove("traceparent");
        }
        for (var i = 0; i < WarmUp; i++) await Return(false);
        for (var i = 0; i < Measured; i++) await Return(true);
        // This upper bound also includes the in-memory provider signing a fixture token.
        Judge("GET /auth/google/callback without provider time", await reads.Completed("auth/google/callback"), 150);
    }

    private void Judge(string name, double[] samples, int budget)
    {
        var p95 = samples[(int)Math.Ceiling(samples.Length * 0.95) - 1];
        output.WriteLine($"{name}: {samples.Length} server spans after {WarmUp} warm-ups, p95 {p95:F2} ms, max {samples[^1]:F2} ms");
        if (Environment.GetEnvironmentVariable("OGGIO_PERF") == "1")
            Assert.True(p95 <= budget, $"{name} p95 {p95:F2} ms exceeds {budget} ms.");
    }

    // The listener is global, so the measured requests carry a trace of their own.
    private sealed class Spans : IDisposable
    {
        private readonly ActivityTraceId trace = ActivityTraceId.CreateRandom();
        private readonly TaskCompletionSource finished = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public LoggingTests.Capture Log { get; }

        public Spans(int expected)
        {
            var count = 0;
            Log = new LoggingTests.Capture(span =>
            {
                if (span.TraceId == trace && Interlocked.Increment(ref count) == expected) finished.TrySetResult();
            });
        }

        public void Mark(HttpClient browser) =>
            browser.DefaultRequestHeaders.Add("traceparent", $"00-{trace}-{ActivitySpanId.CreateRandom()}-01");

        public async Task<double[]> Completed(string route)
        {
            await finished.Task.WaitAsync(TimeSpan.FromSeconds(30));
            var requests = Log.Spans.Where(span => span.TraceId == trace).ToArray();
            Assert.All(requests, span => Assert.Equal(route, span.GetTagItem("http.route")));
            return requests.Select(span => span.Duration.TotalMilliseconds).Order().ToArray();
        }

        public void Dispose() => Log.Dispose();
    }
}
