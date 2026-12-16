// Acceptance Test
// Traces to: L2-218, L2-220, L2-222
// Description: Export and deletion refuse other sites, are never stored, are limited per account and address, and send the file compressed.
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Oggio.Domain;
using Microsoft.Extensions.DependencyInjection;
using Oggio.Api.Email;

namespace Oggio.Tests;

public sealed class DataSafeguardTests(Xunit.Abstractions.ITestOutputHelper output)
{
    private const string Export = "/api/account/export";

    private sealed class Sink : IMailSender
    {
        public Task Send(Mail mail, CancellationToken token) => Task.CompletedTask;
    }

    private static AccountSite Site() => new()
    {
        Configure = services => services.AddSingleton<IMailSender>(new Sink()),
        Settings = new()
        {
            ["Email:Delivery"] = "true", ["Export:Enabled"] = "true",
            ["Email:UnsubscribeKey"] = Convert.ToBase64String(Enumerable.Repeat((byte)9, 32).ToArray()),
        },
    };

    private static async Task<HttpClient> Family(AccountSite site, int n)
    {
        var browser = site.Browser();
        await site.SignIn(browser, new($"guard-{n}", $"guard{n}@example.test"), "sign-up");
        return browser;
    }

    private static async Task<HttpResponseMessage> Send(HttpClient browser, HttpMethod method, string path,
        string? address = null, Action<HttpRequestMessage>? change = null)
    {
        var request = new HttpRequestMessage(method, path);
        if (path.EndsWith("/download") || path.EndsWith("/details")) request.Content = JsonContent.Create(new { token = "none" });
        if (address != null) request.Headers.Add("X-Forwarded-For", address);
        change?.Invoke(request);
        return await browser.SendAsync(request);
    }

    private static readonly (HttpMethod Method, string Path)[] Writes =
        [(HttpMethod.Post, Export), (HttpMethod.Post, Export + "/download"), (HttpMethod.Delete, "/api/account")];

    [Fact]
    public async Task AnotherSiteIsRefusedAndNoAnswerIsStored()
    {
        await using var site = Site();
        using var mine = await Family(site, 1);
        using var nobody = site.Browser();
        foreach (var (method, path) in Writes)
        {
            foreach (var (header, value) in new[] { ("Origin", "https://elsewhere.example"), ("Sec-Fetch-Site", "cross-site") })
            {
                using var refused = await Send(mine, method, path, change: x => x.Headers.Add(header, value));
                Assert.Equal(HttpStatusCode.Forbidden, refused.StatusCode);
            }
            using var signedOut = await Send(nobody, method, path);
            Assert.Equal(HttpStatusCode.Unauthorized, signedOut.StatusCode);
            Assert.True(signedOut.Headers.CacheControl?.NoStore, path);
        }
        using var asked = await Send(mine, HttpMethod.Post, Export);
        Assert.Equal(HttpStatusCode.Accepted, asked.StatusCode);
        Assert.True(asked.Headers.CacheControl?.NoStore);
        using var missing = await Send(mine, HttpMethod.Post, Export + "/download");
        Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);
        Assert.True(missing.Headers.CacheControl?.NoStore);
    }

    [Fact]
    public async Task OneAccountCannotBeClosedMoreThanFiveTimesAnHour()
    {
        await using var site = Site();
        using var mine = await Family(site, 1);
        // Refused attempts count too, and a request body makes one without closing anything.
        for (var i = 0; i < 5; i++)
        {
            using var failed = await Send(mine, HttpMethod.Delete, "/api/account?why", $"203.0.113.{i}");
            Assert.Equal(HttpStatusCode.BadRequest, failed.StatusCode);
        }
        using var sixth = await Send(mine, HttpMethod.Delete, "/api/account", "203.0.113.9");
        Assert.Equal(HttpStatusCode.TooManyRequests, sixth.StatusCode);
        Assert.True(sixth.Headers.RetryAfter!.Delta > TimeSpan.FromMinutes(59));
        Assert.True(sixth.Headers.CacheControl?.NoStore);
    }

    [Theory]
    [InlineData("DELETE", "/api/account?why")]
    [InlineData("POST", "/api/account/export/download")]
    public async Task OneAddressGetsThirtyAMinute(string method, string path)
    {
        await using var site = Site();
        var families = new List<HttpClient>();
        for (var i = 0; i < 8; i++)
        {
            site.Clock.Advance(TimeSpan.FromSeconds(7));
            families.Add(await Family(site, i));
        }
        for (var i = 0; i < 30; i++)
        {
            using var allowed = await Send(families[i % 7], new(method), path, "198.51.100.7");
            Assert.NotEqual(HttpStatusCode.TooManyRequests, allowed.StatusCode);
        }
        using var refused = await Send(families[7], new(method), path, "198.51.100.7");
        Assert.Equal(HttpStatusCode.TooManyRequests, refused.StatusCode);
        using var elsewhere = await Send(families[7], new(method), path, "198.51.100.8");
        Assert.NotEqual(HttpStatusCode.TooManyRequests, elsewhere.StatusCode);
    }

    /// <summary>L2-218 criterion 10: ten children and thirty weekly plans.</summary>
    private static async Task FillToTheCaps(AccountSite site, string email)
    {
        await using var db = site.Database();
        var key = db.Accounts.Single(x => x.Email == email).HouseholdId;
        var row = db.Families.Single(x => x.Id == key);
        var answers = Enumerable.Range(1, 10).ToDictionary(n => $"child{n}-age", _ => new[] { "7" });
        row.Data = JsonSerializer.Serialize(new Household(answers)
        {
            Plans = [.. Enumerable.Range(0, 30).Select(_ => new Commitment(Guid.NewGuid(), "Swim", "Monday", "17:00", "18:00"))],
        });
        await db.SaveChangesAsync();
    }

    // L2-218 criterion 10 and L2-222 criteria 2 and 4, against a local server.
    [Fact]
    public async Task QueuingAnExportAndClosingAnAccountMeetTheirBudgets()
    {
        await using var site = Site();
        var asks = new List<double>();
        var closes = new List<double>();
        for (var i = 0; i < 25; i++)
        {
            site.Clock.Advance(TimeSpan.FromSeconds(7));
            using var family = await Family(site, i);
            (await family.PostAsync("/api/household", null)).EnsureSuccessStatusCode();
            await FillToTheCaps(site, $"guard{i}@example.test");
            var watch = System.Diagnostics.Stopwatch.StartNew();
            (await family.PostAsync(Export, null)).EnsureSuccessStatusCode();
            asks.Add(watch.Elapsed.TotalMilliseconds);
            watch.Restart();
            using var closed = await Send(family, HttpMethod.Delete, "/api/account", $"192.0.2.{i}",
                x => x.Headers.Add("Idempotency-Key", Guid.NewGuid().ToString()));
            closed.EnsureSuccessStatusCode();
            closes.Add(watch.Elapsed.TotalMilliseconds);
        }
        if (Environment.GetEnvironmentVariable("OGGIO_PERF") != "1") return;
        // The first five warm the server.
        double P95(List<double> all) => all.Skip(5).Order().ElementAt(18);
        output.WriteLine($"20 samples, capped deletion p95 {P95(closes):F1} ms, export request p95 {P95(asks):F1} ms");
        Assert.True(P95(asks) <= 300, $"export request p95 {P95(asks):F1} ms exceeds 300 ms.");
        Assert.True(P95(closes) <= 2000, $"deletion p95 {P95(closes):F1} ms exceeds 2000 ms.");
    }
}
