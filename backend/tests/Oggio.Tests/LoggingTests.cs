// Acceptance Test
// Traces to: L2-094
// Description: Verify captured log records name only the operation and never request content.
using System.Collections.Concurrent;
using System.Diagnostics;
using System.Net;
using System.Net.Http.Json;
using MediatR;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Oggio.Api;
using Oggio.Application;
using Oggio.Application.Commitments;
using Oggio.Application.Households;
using Oggio.Domain;
namespace Oggio.Tests;

// Acceptance Test
// Traces to: L2-094
// Description: Captured operation records name the operation and nothing private, across success, validation failure and an exception.
public class LoggingTests
{
    // Recognizable synthetic values only; none is a real person, address or plan. The assertions
    // check that the capture omits them, so the details never appear in test output.
    private const string Token = "logprobe0000000000000000000000000000000000000000000000000000aaaa";
    private const string Hash = "A5A196AC36933FDC38959E1EEA8CD57133CE5C89B85B08CFD5C4EC17F2908BAA";
    private static readonly string[] PrivateValues =
    [
        Token, Hash, "Namefromlogprobe", "Teenageprobe", "Ageprobe", "43.65", "-79.38", "Planprobe",
        "Enter an activity, weekday and an end time after the start.",
    ];

    [Fact]
    public async Task CapturedRecordsNameOnlyTheOperation()
    {
        using var capture = new Capture();
        await using var factory = new LoggingHost(capture);
        using var client = factory.Browser();
        client.DefaultRequestHeaders.Add("Cookie", $"{BrowserSession.Cookie}={Token}");
        var day = new DateOnly(2026, 7, 11).AddDays(2).ToString("dddd");

        // Success: open the session and answer the name, household and child-age questions with
        // synthetic private values, then send coordinates through the location preview.
        Assert.Equal(HttpStatusCode.OK, (await client.PostAsync("/api/household", null)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await client.PutAsJsonAsync("/api/steps/about",
            new { name = "Namefromlogprobe", home = "kids" })).StatusCode);
        var child = new { name = "Teenageprobe", age = 14, interests = Array.Empty<string>() };
        Assert.Equal(HttpStatusCode.OK, (await client.PutAsJsonAsync("/api/steps/children", new { children = new[] { child } })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await client.PostAsJsonAsync("/api/location", new[] { "43.65", "-79.38", "America/Toronto" })).StatusCode);
        using var anonymous = factory.Browser();
        anonymous.DefaultRequestHeaders.Add("Cookie", $"{BrowserSession.Cookie}={"unknown0unknown0unknown0unknown0unknown0unknown0unknown0aaaa"}");
        var missing = await anonymous.PutAsJsonAsync("/api/steps/about", new { name = "Ageprobe", home = "solo" });
        Assert.Equal(HttpStatusCode.Unauthorized, missing.StatusCode);

        // The group shape check rejects too many interests before the handler.
        Assert.Equal(HttpStatusCode.BadRequest, (await client.PutAsJsonAsync("/api/steps/children",
            new { children = new[] { child with { interests = Enumerable.Repeat("x", 51).ToArray() } } })).StatusCode);

        var plan = new PlanInput("Planprobe", day, "18:00", "19:00", "Everyone", null);
        Assert.Equal(HttpStatusCode.Created, (await client.PostAsJsonAsync("/api/commitments", plan)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound,
            (await client.PutAsJsonAsync($"/api/commitments/{Guid.NewGuid()}", plan)).StatusCode);

        Assert.NotEmpty(capture.Records);
        Assert.True(capture.Records.All(x => x.Exception is null),
            "records with exceptions: " + string.Join("; ", capture.Records.Where(x => x.Exception is not null).Select(x => x.Exception)));
        Assert.True(capture.Records.All(x => x.Fields.Keys.Order().SequenceEqual(["Operation"])),
            "records with other fields: " + string.Join("; ", capture.Records.Where(x => !x.Fields.Keys.Order().SequenceEqual(["Operation"])).Select(x => x.Operation + "[" + string.Join(",", x.Fields.Keys) + "]")));
        Assert.Contains(capture.Records, x => x.Operation == "EditGroup");
        foreach (var value in PrivateValues)
            Assert.DoesNotContain(capture.Records, x => x.Text.Contains(value, StringComparison.OrdinalIgnoreCase));

        // The spans capture the same operations on the server side. Their attributes hold route
        // templates and status codes; none may hold a private value, including the exception event.
        Assert.NotEmpty(capture.Spans);
        foreach (var span in capture.Spans)
        {
            var attributes = span.TagObjects.Select(x => $"{x.Key}={x.Value}");
            var events = span.Events.SelectMany(x => x.Tags.Select(t => $"{t.Key}={t.Value}"));
            var text = string.Join("\n", attributes.Concat(events));
            foreach (var value in PrivateValues)
                Assert.False(text.Contains(value, StringComparison.OrdinalIgnoreCase), $"span {span.DisplayName} carried {value}");
        }
    }

    // Inspect the rendered message as well as the structured fields and exception.
    public sealed record Record(string Text, string Operation, IReadOnlyDictionary<string, object?> Fields, string? Exception);

    public sealed class Capture : IDisposable
    {
        private readonly ActivityListener _listener;
        public Capture(Action<Activity>? onStopped = null)
        {
            _listener = new ActivityListener
            {
                ShouldListenTo = source => source.Name == "Microsoft.AspNetCore",
                Sample = (ref ActivityCreationOptions<ActivityContext> _) => ActivitySamplingResult.AllDataAndRecorded,
                ActivityStopped = span =>
                {
                    Spans.Enqueue(span);
                    onStopped?.Invoke(span);
                },
            };
            ActivitySource.AddActivityListener(_listener);
        }
        public ConcurrentQueue<Record> Records { get; } = new();
        public ConcurrentQueue<Activity> Spans { get; } = new();
        public void Dispose() => _listener.Dispose();
    }

    internal sealed class CaptureProvider(Capture capture) : ILoggerProvider, ILogger
    {
        // Only Oggio's own categories are operational records; framework hosting noise is out of scope.
        public ILogger CreateLogger(string categoryName) =>
            categoryName.StartsWith("Oggio.", StringComparison.Ordinal) ? this : NullLogger.Instance;
        public IDisposable BeginScope<TState>(TState state) where TState : notnull => NullScope.Instance;
        public bool IsEnabled(LogLevel level) => true;
        public void Log<TState>(LogLevel level, EventId id, TState state, Exception? exception, Func<TState, Exception?, string> format)
        {
            var fields = Fields(state);
            capture.Records.Enqueue(new(format(state, exception),
                fields.TryGetValue("Operation", out var operation) ? operation as string ?? "" : "", fields, exception?.Message));
        }
        public void Dispose() { }

        private static IReadOnlyDictionary<string, object?> Fields<TState>(TState state) =>
            state is IEnumerable<KeyValuePair<string, object?>> fields
                ? fields.Where(x => x.Key != "{OriginalFormat}").ToDictionary(x => x.Key, x => x.Value)
                : new Dictionary<string, object?>();

        private sealed class NullScope : IDisposable
        {
            public static readonly NullScope Instance = new();
            public void Dispose() { }
        }
    }

    private sealed class LoggingHost(Capture capture) : WebApplicationFactory<Program>
    {
        protected override void ConfigureWebHost(IWebHostBuilder builder) =>
            builder.UseWebRoot(Path.Combine(AppContext.BaseDirectory, "public")).UseEnvironment("Testing")
                .ConfigureServices(services =>
                {
                    services.TryAddEnumerable(ServiceDescriptor.Singleton<ILoggerProvider>(new CaptureProvider(capture)));
                    services.AddSingleton<TimeProvider>(new Clock(new DateTimeOffset(2026, 7, 11, 12, 0, 0, TimeSpan.Zero)));
                    services.AddSingleton<IListings>(new FakeListings());
                    var homes = new FakeHouseholds();
                    homes.Families[BrowserSession.Hash(Token)] = new Household([]);
                    services.AddSingleton<IHouseholds>(homes);
                });
        public HttpClient Browser() => CreateClient(new() { BaseAddress = new Uri("https://localhost") });
    }
}
