// Acceptance Test
// Traces to: L2-150
// Description: Guard every carousel endpoint by host, session and origin, revalidate writes, keep slugs and history through conflicts, AI changes and removed admins, and limit requests.
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Oggio.Application;
using Oggio.Application.Carousels;
using Oggio.Domain;
using Oggio.Infrastructure.Carousels;

namespace Oggio.Tests;

public class CarouselSecurityTests
{
    private const string Admin = "https://admin.oggio.ca/api/admin/carousels";
    private static readonly DateTimeOffset Now = new(2026, 12, 18, 15, 0, 0, TimeSpan.Zero);
    private static readonly Listing[] Events = [.. Enumerable.Range(0, 6).Select(i => new Listing("Swim " + i,
        Now.AddDays(3).AddHours(i), Now.AddDays(3).AddHours(i + 1), "Pool " + i, 43.65, -79.38,
        "https://example.org/" + i, 0, 0, 120, ["Swimming"], Now))];
    private static readonly Listing Unchecked = Events[0] with { Title = "Unchecked", VerifiedAt = null };
    private static string Id(int i) => Verification.EventId(Events[i]);

    private static (AdminApiTests.Site, FakeCarouselModel) Site()
    {
        var model = new FakeCarouselModel();
        var site = new AdminApiTests.Site(extend: builder => builder.ConfigureServices(services =>
        {
            services.AddSingleton<IListings>(new FakeListings([.. Events, Unchecked]));
            services.AddSingleton<ICarouselModel>(model);
        }));
        site.Clock.Set(Now);
        return (site, model);
    }

    private static async Task<HttpClient> SignedIn(AdminApiTests.Site site, string email = "owner@example.org")
    {
        var browser = site.Browser();
        await site.SignIn(browser, email);
        return browser;
    }

    private static async Task<JsonElement> Read(Task<HttpResponseMessage> call)
    {
        var response = await call;
        var body = await response.Content.ReadAsStringAsync();
        Assert.True(response.IsSuccessStatusCode, $"{(int)response.StatusCode} {body}");
        return JsonSerializer.Deserialize<JsonElement>(body);
    }

    private static object Draft(string title, int version = 0, string? topUp = null) => new
    {
        kind = "editorial", size = "standard", title, note = "", topUp, version,
        eventIds = new[] { Id(0), Id(1), Id(2) }
    };

    // Every carousel endpoint of the admin application.
    private static IEnumerable<(HttpMethod Method, string Path)> Endpoints()
    {
        var one = "/" + Guid.NewGuid();
        var suggestion = "/suggestions/" + Guid.NewGuid();
        foreach (var path in new[] { "", one, "/events", "/suggestions", suggestion })
            yield return (HttpMethod.Get, path);
        foreach (var path in new[] { "", "/preview", "/event-suggestions", "/suggestions", suggestion + "/dismiss",
            suggestion + "/restore", suggestion + "/accept", one + "/publish", one + "/resume", one + "/pause",
            one + "/restore", one + "/top-ups/skip" })
            yield return (HttpMethod.Post, path);
        yield return (HttpMethod.Put, one);
        yield return (HttpMethod.Put, "/order");
        yield return (HttpMethod.Delete, one + "?version=1");
    }

    private static HttpRequestMessage Request(HttpMethod method, string url) =>
        new(method, url) { Content = method == HttpMethod.Get ? null : JsonContent.Create(new { }) };

    [Fact]
    public async Task EveryEndpointNeedsAnAdminSessionAndASameOriginWriteAndIsNeverCached()
    {
        var (site, _) = Site();
        await using var disposal = site;
        using var stranger = site.Browser();
        foreach (var (method, path) in Endpoints())
        {
            using var response = await stranger.SendAsync(Request(method, Admin + path));
            Assert.True(response.StatusCode == HttpStatusCode.Unauthorized, $"{method} {path} {response.StatusCode}");
            Assert.True(response.Headers.CacheControl?.NoStore, $"{method} {path} may be cached");
        }

        using var browser = await SignedIn(site);
        foreach (var (method, path) in Endpoints().Where(x => x.Method != HttpMethod.Get))
        {
            var request = Request(method, Admin + path);
            request.Headers.Add("Origin", "https://elsewhere.example");
            using var response = await browser.SendAsync(request);
            Assert.True(response.StatusCode == HttpStatusCode.Forbidden, $"{method} {path} {response.StatusCode}");
        }

        foreach (var (method, path) in Endpoints())
        {
            using var response = await browser.SendAsync(Request(method, "https://oggio.ca/api/admin/carousels" + path));
            Assert.True(response.StatusCode == HttpStatusCode.NotFound, $"{method} {path} {response.StatusCode}");
        }

        foreach (var method in new[] { HttpMethod.Post, HttpMethod.Put, HttpMethod.Delete, HttpMethod.Patch })
            foreach (var path in new[] { "", "/free-today" })
            {
                using var response = await browser.SendAsync(
                    Request(method, "https://oggio.ca/api/today/carousels" + path));
                Assert.True(response.StatusCode is HttpStatusCode.NotFound or HttpStatusCode.MethodNotAllowed,
                    $"{method} {path} {response.StatusCode}");
            }
    }

    [Fact]
    public async Task WritesAreCheckedAgainAndARefusedOneChangesNothing()
    {
        var (site, _) = Site();
        await using var disposal = site;
        using var browser = await SignedIn(site);
        var good = new Dictionary<string, object?>
        {
            ["kind"] = "editorial", ["size"] = "standard", ["title"] = "Splash", ["note"] = "",
            ["eventIds"] = new[] { Id(0) }, ["version"] = 0
        };
        foreach (var (name, value) in new (string, object?)[]
        {
            ("kind", "sponsored"), ("rule", "anything"), ("signal", "anything"), ("title", new string('a', 41)),
            ("note", new string('a', 81)), ("topUp", "always"), ("eventIds", new[] { "made-up" }),
            ("eventIds", new[] { Verification.EventId(Unchecked with { Url = "https://example.org/none" }) }),
            ("slug", "chosen-by-hand"), ("partner", true)
        })
        {
            using var response = await browser.PostAsJsonAsync(Admin, new Dictionary<string, object?>(good)
                { [name] = value });
            Assert.True(response.StatusCode == HttpStatusCode.BadRequest, $"{name} {response.StatusCode}");
            Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        }
        Assert.Empty((await browser.GetFromJsonAsync<JsonElement>(Admin)).GetProperty("rows").EnumerateArray());
    }

    [Fact]
    public async Task SlugsStayAndHistoryKeepsManualAndAiChangesOfARemovedAdmin()
    {
        var (site, model) = Site();
        await using var disposal = site;
        using var owner = await SignedIn(site);
        var invited = await Read(owner.PostAsJsonAsync("https://admin.oggio.ca/api/admin/admins",
            new { email = "editor@example.org", role = "Editor" }));
        using var editor = await SignedIn(site, "editor@example.org");

        var created = await Read(editor.PostAsJsonAsync(Admin, Draft("Splash <b>& Swim!", topUp: "automatic")));
        var id = created.GetProperty("id").GetString();
        var slug = created.GetProperty("slug").GetString()!;
        Assert.Matches("^[a-z0-9-]+$", slug);
        // Titles are stored as typed and rendered as text by the screens.
        Assert.Equal("Splash <b>& Swim!", created.GetProperty("draft").GetProperty("title").GetString());
        var twin = await Read(owner.PostAsJsonAsync(Admin, Draft("Splash <b>& Swim!", topUp: "off")));
        Assert.NotEqual(slug, twin.GetProperty("slug").GetString());

        var renamed = await Read(editor.PutAsJsonAsync(Admin + "/" + id, Draft("Water", 1, "automatic")));
        Assert.Equal(slug, renamed.GetProperty("slug").GetString());
        using var stale = await owner.PutAsJsonAsync(Admin + "/" + id, Draft("Too late", 1, "automatic"));
        Assert.Equal(HttpStatusCode.Conflict, stale.StatusCode);

        model.Fit(Events[3]);
        await using (var scope = site.Services.CreateAsyncScope())
            Assert.Equal(1, (await scope.ServiceProvider.GetRequiredService<TopUpCarousels>().Run(default)).Added);

        var editorId = invited.EnumerateArray().First(a => a.GetProperty("email").GetString() == "editor@example.org")
            .GetProperty("id").GetString();
        (await owner.DeleteAsync("https://admin.oggio.ca/api/admin/admins/" + editorId)).EnsureSuccessStatusCode();

        var detail = await owner.GetFromJsonAsync<JsonElement>(Admin + "/" + id);
        Assert.Equal("Water", detail.GetProperty("draft").GetProperty("title").GetString());
        var history = detail.GetProperty("history").EnumerateArray().ToArray();
        Assert.Equal(["1 event added by AI", "Title", "Draft created"],
            history.Select(change => change.GetProperty("summary").GetString()));
        var name = history[2].GetProperty("actor").GetString();
        Assert.Equal(["AI top-up", name, name], history.Select(change => change.GetProperty("actor").GetString()));
        Assert.Equal(history.Select(change => change.GetProperty("at").GetDateTimeOffset()).OrderDescending(),
            history.Select(change => change.GetProperty("at").GetDateTimeOffset()));
        Assert.Equal(2, (await owner.GetFromJsonAsync<JsonElement>(Admin)).GetProperty("rows").GetArrayLength());
    }

    [Fact]
    public async Task ModelRequestsPastFiveAMinuteAreRefusedForThatAdminAlone()
    {
        var (site, model) = Site();
        await using var disposal = site;
        using var owner = await SignedIn(site);
        await Read(owner.PostAsJsonAsync("https://admin.oggio.ca/api/admin/admins",
            new { email = "editor@example.org", role = "Editor" }));
        using var editor = await SignedIn(site, "editor@example.org");
        model.Fit(Events[3]);
        var wording = new { title = "Splash", note = "" };
        for (var i = 0; i < 5; i++) await Read(owner.PostAsJsonAsync(Admin + "/event-suggestions", wording));
        using var sixth = await owner.PostAsJsonAsync(Admin + "/event-suggestions", wording);
        Assert.Equal(HttpStatusCode.TooManyRequests, sixth.StatusCode);
        Assert.True(sixth.Headers.RetryAfter?.Delta > TimeSpan.Zero);
        await Read(editor.PostAsJsonAsync(Admin + "/event-suggestions", wording));
        Assert.Equal(6, model.Matches.Count);

        // Suggest carousels is held to the stricter once a minute.
        await Read(owner.PostAsJsonAsync(Admin + "/suggestions", new { }));
        using var again = await owner.PostAsJsonAsync(Admin + "/suggestions", new { });
        Assert.Equal(HttpStatusCode.TooManyRequests, again.StatusCode);
        Assert.NotNull(again.Headers.RetryAfter);
    }

    [Fact]
    public async Task TheFamilyRowsShareTheHouseholdReadLimit()
    {
        var (site, _) = Site();
        await using var disposal = site;
        using var home = site.CreateClient(new() { BaseAddress = new Uri("https://oggio.ca") });
        (await home.PostAsync("/api/household", null)).EnsureSuccessStatusCode();
        HttpResponseMessage? last = null;
        for (var i = 0; i < 121; i++)
        {
            last?.Dispose();
            last = await home.GetAsync(i % 2 == 0 ? "/api/today/carousels" : "/api/today/carousels/free-today");
            if (i < 120) Assert.NotEqual(HttpStatusCode.TooManyRequests, last.StatusCode);
        }
        Assert.Equal(HttpStatusCode.TooManyRequests, last!.StatusCode);
        Assert.NotNull(last.Headers.RetryAfter);
        last.Dispose();
    }
}
