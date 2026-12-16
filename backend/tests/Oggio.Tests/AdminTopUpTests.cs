// Acceptance Test
// Traces to: L2-143, L2-148, L2-149
// Description: Match events to a carousel's title and top up hand-picked rows by review or automatically.
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Oggio.Application;
using Oggio.Application.Carousels;
using Oggio.Domain;
using Oggio.Infrastructure.Carousels;

namespace Oggio.Tests;

public class AdminTopUpTests
{
    private const string Admin = "https://admin.oggio.ca/api/admin/carousels";
    private const string Matches = Admin + "/event-suggestions";
    private static readonly DateTimeOffset Now = new(2026, 12, 18, 15, 0, 0, TimeSpan.Zero);
    private static readonly Listing[] Events = [.. Enumerable.Range(0, 12).Select(i => new Listing("Swim " + i,
        Now.AddDays(3).AddHours(i), Now.AddDays(3).AddHours(i + 1), "Pool " + i, 43.65, -79.38, "https://example.org/" + i, 0, 0, 120,
        ["Swimming"], Now))];
    private static string Id(int i) => Verification.EventId(Events[i]);

    private static (AdminApiTests.Site, FakeCarouselModel) Site()
    {
        var model = new FakeCarouselModel();
        var site = new AdminApiTests.Site(extend: builder => builder.ConfigureServices(services =>
        {
            services.AddSingleton<IListings>(new FakeListings(Events));
            services.AddSingleton<ICarouselModel>(model);
        }));
        site.Clock.Set(Now);
        return (site, model);
    }

    private static async Task<HttpClient> SignedIn(AdminApiTests.Site site)
    {
        var browser = site.Browser();
        await site.SignIn(browser, "owner@example.org");
        return browser;
    }

    private static async Task<JsonElement> Read(Task<HttpResponseMessage> call)
    {
        var response = await call;
        var body = await response.Content.ReadAsStringAsync();
        Assert.True(response.IsSuccessStatusCode, $"{(int)response.StatusCode} {body}");
        return JsonSerializer.Deserialize<JsonElement>(body);
    }

    private static object Draft(string? topUp, IEnumerable<int> events, int version = 0) => new
    {
        kind = "editorial", size = "standard", title = "Splash", note = "Water", topUp,
        eventIds = events.Select(Id), version
    };

    private static async Task<string> Create(HttpClient browser, string? topUp, params int[] events) =>
        (await Read(browser.PostAsJsonAsync(Admin, Draft(topUp, events)))).GetProperty("id").GetString()!;

    private static Task<JsonElement> Detail(HttpClient browser, string id) =>
        browser.GetFromJsonAsync<JsonElement>(Admin + "/" + id);
    private static string[] Ids(JsonElement items) =>
        [.. items.EnumerateArray().Select(x => x.GetProperty("event").GetProperty("id").GetString()!)];
    private static string[] Chosen(JsonElement detail) =>
        [.. detail.GetProperty("draft").GetProperty("eventIds").EnumerateArray().Select(x => x.GetString()!)];

    private static async Task<TopUpRun> Nightly(AdminApiTests.Site site)
    {
        await using var scope = site.Services.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<TopUpCarousels>().Run(default);
    }

    [Fact]
    public async Task MatchesEventsToTheTitleWithoutPersonalData()
    {
        var (site, model) = Site();
        await using var _ = site;
        using var browser = await SignedIn(site);
        model.Matched = _ => Task.FromResult<string?>(JsonSerializer.Serialize(new
        {
            events = Enumerable.Range(0, 11).Select(i => new { id = Id(i), reason = "In the water." })
                .Append(new { id = "made-up", reason = "x" })
        }));
        var found = (await Read(browser.PostAsJsonAsync(Matches,
            new { title = "Splash", note = "Water", exclude = new[] { Id(0) } })));

        Assert.Equal(Enumerable.Range(1, 8).Select(Id), Ids(found));
        Assert.Equal("In the water.", found[0].GetProperty("reason").GetString());
        var call = Assert.Single(model.Matches);
        Assert.Equal(("Splash", "Water"), (call.Title, call.Note));
        Assert.DoesNotContain("owner@example.org", JsonSerializer.Serialize(call.Facts));
    }

    [Fact]
    public async Task AFailedOrUselessMatchSaysSoAndIsLimitedToFiveAMinute()
    {
        var (site, model) = Site();
        await using var _ = site;
        using var browser = await SignedIn(site);
        model.Matched = _ => Task.FromResult<string?>("not json");
        using var untitled = await browser.PostAsJsonAsync(Matches, new { title = " ", note = "" });
        Assert.Equal(HttpStatusCode.BadRequest, untitled.StatusCode);
        // The untitled request above counts too, so four more are allowed this minute.
        for (var i = 0; i < 4; i++)
        {
            using var failed = await browser.PostAsJsonAsync(Matches, new { title = "Splash", note = "" });
            Assert.Equal(HttpStatusCode.ServiceUnavailable, failed.StatusCode);
        }
        using var limited = await browser.PostAsJsonAsync(Matches, new { title = "Splash", note = "" });
        Assert.Equal(HttpStatusCode.TooManyRequests, limited.StatusCode);
    }

    [Fact]
    public async Task ReviewedTopUpsWaitUntilAddedAndSkippedOnesStayAway()
    {
        var (site, model) = Site();
        await using var _ = site;
        using var browser = await SignedIn(site);
        var id = await Create(browser, null, 0, 1, 2);
        Assert.Equal("approve", (await Detail(browser, id)).GetProperty("draft").GetProperty("topUp").GetString());
        model.Fit(Events[3], Events[4]);

        Assert.Equal(2, (await Nightly(site)).Proposed);
        var detail = await Detail(browser, id);
        Assert.Equal([Id(3), Id(4)], Ids(detail.GetProperty("waiting")));
        Assert.Equal([Id(0), Id(1), Id(2)], Chosen(detail));
        var row = (await browser.GetFromJsonAsync<JsonElement>(Admin)).GetProperty("rows")[0];
        Assert.Equal(2, row.GetProperty("toReview").GetInt32());

        await Read(browser.PostAsJsonAsync($"{Admin}/{id}/top-ups/skip", new { eventIds = new[] { Id(4) } }));
        // Saving with a waiting event takes it off the list, and removing one keeps it away.
        await Read(browser.PutAsJsonAsync(Admin + "/" + id, Draft("approve", [0, 1, 3], 1)));
        model.Fit(Events[2], Events[3], Events[4], Events[5]);
        await Nightly(site);
        Assert.Equal([Id(5)], Ids((await Detail(browser, id)).GetProperty("waiting")));
    }

    [Fact]
    public async Task AutomaticTopUpsAddFiveANightAndRecordThem()
    {
        var (site, model) = Site();
        await using var _ = site;
        using var browser = await SignedIn(site);
        var id = await Create(browser, "automatic", 0, 1, 2);
        var off = await Create(browser, "off", 0, 1, 2);
        model.Fit([.. Events[3..10]]);

        Assert.Equal(5, (await Nightly(site)).Added);
        Assert.Equal(0, (await Nightly(site)).Added);
        var detail = await Detail(browser, id);
        Assert.Equal(Enumerable.Range(0, 8).Select(Id), Chosen(detail));
        Assert.Equal("Swim 3 fits.", detail.GetProperty("addedByAi").GetProperty(Id(3)).GetString());
        Assert.Equal("AI top-up", detail.GetProperty("history")[0].GetProperty("actor").GetString());
        Assert.Equal(3, Chosen(await Detail(browser, off)).Length);

        var version = detail.GetProperty("draft").GetProperty("version").GetInt32();
        await Read(browser.PutAsJsonAsync(Admin + "/" + id, Draft("automatic", [0, 1, 2, 4], version)));
        site.Clock.Set(Now.AddDays(1).AddHours(-10));
        model.Fit(Events[3], Events[10]);
        Assert.Equal(1, (await Nightly(site)).Added);
        // The sign-in lasts eight hours.
        using var later = await SignedIn(site);
        var chosen = Chosen(await Detail(later, id));
        Assert.DoesNotContain(Id(3), chosen);
        Assert.Contains(Id(10), chosen);
    }

    [Fact]
    public async Task UnsafeTextASwitchedOffModelAndAnEmptyListAddNothing()
    {
        var (site, model) = Site();
        await using var _ = site;
        using var browser = await SignedIn(site);
        var id = await Create(browser, "automatic", 0, 1, 2);
        model.Matched = _ => Task.FromResult<string?>(JsonSerializer.Serialize(new
        {
            events = new[]
            {
                new { id = Id(3), reason = "Call 416 555 0100 to book." },
                new { id = Id(4), reason = "See example.com" }
            }
        }));
        Assert.Equal(0, (await Nightly(site)).Added);
        Assert.Equal(3, Chosen(await Detail(browser, id)).Length);

        model.Available = false;
        var calls = model.Matches.Count;
        Assert.Equal(new TopUpRun(0, 0, 0), await Nightly(site));
        using var off = await browser.PostAsJsonAsync(Matches, new { title = "Splash", note = "" });
        Assert.Equal(HttpStatusCode.ServiceUnavailable, off.StatusCode);
        Assert.Equal(calls, model.Matches.Count);
    }

    [Fact]
    public async Task LoadingPagesCallsNoModel()
    {
        var (site, model) = Site();
        await using var _ = site;
        using var browser = await SignedIn(site);
        var id = await Create(browser, null, 0, 1, 2);
        await browser.GetFromJsonAsync<JsonElement>(Admin);
        await Detail(browser, id);
        Assert.Empty(model.Matches);
        Assert.Empty(model.Calls);
    }

    [Fact]
    public async Task ANightlyStepThatFailsOrRunsOutOfTimeReturnsWithoutThrowing()
    {
        var (site, model) = Site();
        await using var _ = site;
        using var browser = await SignedIn(site);
        var id = await Create(browser, "automatic", 0, 1, 2);
        await using var scope = site.Services.CreateAsyncScope();
        var topUps = scope.ServiceProvider.GetRequiredService<TopUpCarousels>();
        var suggestions = scope.ServiceProvider.GetRequiredService<SuggestCarousels>();

        model.Matched = _ => throw new InvalidOperationException("broken");
        Assert.Null(await topUps.Nightly(default));
        model.Reply = _ => throw new InvalidOperationException("broken");
        Assert.Null(await suggestions.Nightly(default));

        // The discovery window closes while the model is still thinking.
        using var window = new CancellationTokenSource(TimeSpan.FromMilliseconds(200));
        model.Matched = async token =>
        {
            await Task.Delay(Timeout.Infinite, token);
            return null;
        };
        var run = topUps.Nightly(window.Token);
        Assert.Same(run, await Task.WhenAny(run, Task.Delay(TimeSpan.FromSeconds(20))));
        await run;
        Assert.Equal(3, Chosen(await Detail(browser, id)).Length);
    }
}
