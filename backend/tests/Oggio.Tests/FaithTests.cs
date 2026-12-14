// Acceptance Test
// Traces to: L2-018, L2-044, L2-046, L2-072
// Description: Keep faith private, adjust scores in local time and give actual weekly plans priority.
using System.Collections.Concurrent;
using System.Diagnostics;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Oggio.Application.Discovery;
using Oggio.Application.Outings;
using Oggio.Domain;
using Oggio.Infrastructure;
using Oggio.Infrastructure.Discovery;

namespace Oggio.Tests;

public class FaithTests
{
    [Fact]
    public void ALocalWorshipWindowPenalizesTheRoundTripWhileAWeeklyPlanBlocksIt()
    {
        var catalog = LocalData.Load();
        var travel = new StraightLine(catalog);
        var now = DateTimeOffset.Parse("2026-07-12T12:00Z");
        var family = new Household(new() { ["faith"] = ["Catholic"], ["travel"] = ["30"] }, catalog.Places["Toronto"]);
        // Sunday at noon in Toronto. The four-minute drive overlaps the end of the worship window.
        var noon = new Listing("Easter fair", now.AddHours(4), now.AddHours(5), "Park", 43.65, -79.38,
            "https://example.org/fair", 0, 0, 99, [], now);
        var afternoon = noon with { Title = "Concert", Start = noon.Start.AddHours(2), End = noon.End.AddHours(2) };
        var preference = catalog.Faiths["Catholic"];
        var local = new DateTime(2026, 7, 12, 12, 0, 0);
        Assert.Equal(10, preference.Adjustment(noon.Title, local, local.AddHours(1)));
        Assert.Equal(-5, preference.Adjustment(noon.Title, local.AddMinutes(-4), local.AddHours(1)));
        Assert.Equal(["Concert", "Easter fair"], Order(family));
        Assert.Equal(["Concert"], Order(family with { Plans = [new(Guid.NewGuid(), "Service", "Sunday", "09:00", "12:00")] }));
        string[] Order(Household home) => Schedule.Build(home, [noon, afternoon], travel, now, 1, catalog)[0]
            .Picks.Select(p => p.Title).ToArray();
    }

    [Fact]
    public async Task SavedFaithStaysOutOfLogsTracesAndDiscoveryRequests()
    {
        const string faith = "Catholic";
        using var log = new Capture();
        var traceId = ActivityTraceId.CreateRandom();
        var trace = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);
        using var listener = new ActivityListener
        {
            ShouldListenTo = source => source.Name == "Microsoft.AspNetCore",
            Sample = (ref ActivityCreationOptions<ActivityContext> _) => ActivitySamplingResult.AllData,
            ActivityStopped = activity =>
            {
                if (activity.TraceId == traceId)
                    trace.TrySetResult($"{activity.DisplayName} {string.Join(' ', activity.TagObjects)}");
            }
        };
        ActivitySource.AddActivityListener(listener);
        using var web = new WebStub("User-agent: *\nAllow: /\n");
        using var outbound = new HttpClient(web);
        await using var host = new FamilyHost();
        await using var app = host.WithWebHostBuilder(builder => builder
            .ConfigureLogging(logging => logging.AddProvider(log))
            .ConfigureServices(services => services.AddSingleton(outbound)));
        using var browser = app.CreateClient(new() { BaseAddress = new Uri("https://localhost") });
        (await browser.PostAsync("/api/household", null)).EnsureSuccessStatusCode();
        (await browser.PutAsJsonAsync("/api/steps/name", new[] { "Maya" })).EnsureSuccessStatusCode();
        (await browser.PutAsJsonAsync("/api/steps/home", new[] { "Just me" })).EnsureSuccessStatusCode();
        browser.DefaultRequestHeaders.Add("traceparent", $"00-{traceId}-{ActivitySpanId.CreateRandom()}-01");
        (await browser.PutAsJsonAsync("/api/steps/faith", new[] { faith })).EnsureSuccessStatusCode();
        Assert.Equal(faith, host.Store.Families.Values.Single().Answer("faith"));
        Assert.Contains(log.Messages, line => line.Contains("Handling SaveStep"));
        Assert.DoesNotContain(faith, await trace.Task.WaitAsync(TimeSpan.FromSeconds(5)), StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain(log.Messages, line => line.Contains(faith, StringComparison.OrdinalIgnoreCase));
        Assert.Empty(web.Calls);
        var source = new Source("Ottawa", "rss", new Uri("https://example.org/public"), "America/Toronto", true, "allowed", []);
        await new PoliteFetcher(outbound, (_, _) => Task.CompletedTask).Read(source, null, default);
        Assert.Equal(2, web.Calls.Count);
        foreach (var request in web.Calls)
        {
            Assert.DoesNotContain(faith, request.RequestUri!.AbsoluteUri, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain(faith, request.Headers.ToString(), StringComparison.OrdinalIgnoreCase);
            Assert.Null(request.Content);
        }
    }

    private sealed class Capture : ILoggerProvider, ILogger
    {
        public ConcurrentQueue<string> Messages { get; } = new();
        public ILogger CreateLogger(string categoryName) => this;
        public void Dispose() { }
        public bool IsEnabled(LogLevel logLevel) => true;
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;
        public void Log<TState>(LogLevel level, EventId id, TState state, Exception? error, Func<TState, Exception?, string> format)
            => Messages.Enqueue(format(state, error));
    }
}
