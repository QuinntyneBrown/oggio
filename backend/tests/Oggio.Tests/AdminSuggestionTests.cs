// Acceptance Test
// Traces to: L2-147
// Description: Run nightly and on-request carousel suggestions with a deterministic model, review, dismiss and clear them, and reach families only by an admin's Publish.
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

public class AdminSuggestionTests
{
    private const string Carousels = "https://admin.oggio.ca/api/admin/carousels";
    private const string Suggestions = Carousels + "/suggestions";
    private const string Family = "https://oggio.ca/api/today/carousels";
    private const string Unavailable = "Suggestions aren’t available right now. Everything else works.";
    private static readonly DateTimeOffset Now = new(2026, 12, 18, 15, 0, 0, TimeSpan.Zero);
    // Three events today, six more in the coming fortnight and three after it.
    private static DateTimeOffset Start(int i) => i < 3 ? Now.AddHours(2 + i) : Now.AddDays(i < 9 ? 5 + i : 20 + i);
    private static readonly Listing[] Events = [.. Enumerable.Range(0, 12).Select(i => new Listing("Swim " + i,
        Start(i), Start(i).AddHours(1), "Pool " + i, 43.65, -79.38, "https://example.org/" + i, 0, 0, 120,
        ["Swimming"], Now))];

    private static object Theme(string title, int from, int count = 3, string note = "", string size = "standard") =>
        FakeCarouselModel.Theme(title, Events.Skip(from).Take(count), note, size,
            "Three swims fall on the next two weekends.");

    private static AdminApiTests.Site Site(FakeCarouselModel model, int? monthlyCalls = null,
        Listing[]? listings = null)
    {
        var site = new AdminApiTests.Site(extend: builder =>
        {
            if (monthlyCalls != null) builder.UseSetting("Scoring:MonthlyCalls", monthlyCalls.ToString());
            builder.ConfigureServices(services =>
            {
                services.AddSingleton<IListings>(new FakeListings(listings ?? Events));
                services.AddSingleton<ICarouselModel>(model);
            });
        });
        site.Clock.Set(Now);
        return site;
    }

    private static async Task<HttpClient> Admin(AdminApiTests.Site site, string email = "owner@example.org")
    {
        var browser = site.Browser();
        await site.SignIn(browser, email);
        return browser;
    }

    private static async Task<SuggestionRun> Nightly(AdminApiTests.Site site)
    {
        await using var scope = site.Services.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<SuggestCarousels>().Run(nightly: true, default);
    }

    private static async Task<JsonElement> Read(Task<HttpResponseMessage> call)
    {
        var response = await call;
        var body = await response.Content.ReadAsStringAsync();
        Assert.True(response.IsSuccessStatusCode, $"{(int)response.StatusCode} {body}");
        return JsonSerializer.Deserialize<JsonElement>(body);
    }

    private static async Task<JsonElement[]> Waiting(HttpClient browser) =>
        [.. (await browser.GetFromJsonAsync<JsonElement>(Suggestions)).GetProperty("suggestions").EnumerateArray()];
    private static string[] Titles(IEnumerable<JsonElement> items) =>
        [.. items.Select(item => item.GetProperty("title").GetString()!)];
    private static string Id(JsonElement item) => item.GetProperty("id").GetString()!;

    private static object Draft(string title, IEnumerable<string> eventIds, string note = "", string size = "standard") =>
        new { kind = "editorial", size, title, note, eventIds, version = 0 };

    private static async Task<JsonElement[]> FamilyRows(AdminApiTests.Site site)
    {
        using var home = site.CreateClient(new() { BaseAddress = new Uri("https://oggio.ca") });
        (await home.PostAsync("/api/household", null)).EnsureSuccessStatusCode();
        await Read(home.PutAsJsonAsync("/api/steps/about", new { name = "Maya", home = "solo" }));
        await Read(home.PutAsJsonAsync("/api/steps/faith", new { faith = (string?)null }));
        await Read(home.PutAsJsonAsync("/api/steps/location", new { place = "Toronto" }));
        await Read(home.PutAsJsonAsync("/api/steps/driving", new { cars = 1, minutes = 30 }));
        await Read(home.PutAsJsonAsync("/api/steps/commitments", new { }));
        return [.. (await home.GetFromJsonAsync<JsonElement>(Family)).GetProperty("carousels").EnumerateArray()];
    }

    [Fact]
    public async Task TheNightlyRunLeavesAtMostFiveDraftSuggestionsThatFamiliesNeverSee()
    {
        var model = new FakeCarouselModel();
        // Seven themes that share at most one event with each other.
        int[][] triples = [[3, 4, 5], [6, 7, 8], [0, 3, 6], [1, 4, 7], [2, 5, 8], [0, 4, 8]];
        model.Answer([Theme("By the water", 0, note: "Sand and salt air", size: "wide"),
            .. triples.Select((picked, i) => FakeCarouselModel.Theme("Theme " + i, picked.Select(e => Events[e])))]);
        await using var site = Site(model);
        var run = await Nightly(site);
        Assert.Equal((true, 5, 2, 1), (run.Available, run.Added, run.Dropped, run.Calls));
        // The model read the coming 14 days only.
        Assert.Equal(9, Assert.Single(model.Calls).Facts.Count);

        using var browser = await Admin(site);
        var waiting = await Waiting(browser);
        Assert.Equal(5, waiting.Length);
        var first = waiting[0];
        Assert.Equal("By the water", first.GetProperty("title").GetString());
        Assert.Equal("Sand and salt air", first.GetProperty("note").GetString());
        Assert.Equal("wide", first.GetProperty("size").GetString());
        Assert.Equal("Three swims fall on the next two weekends.", first.GetProperty("reason").GetString());
        Assert.Equal(["Swim 0", "Swim 1", "Swim 2"],
            first.GetProperty("events").EnumerateArray().Select(e => e.GetProperty("title").GetString()));
        Assert.All(waiting, item => Assert.InRange(item.GetProperty("events").GetArrayLength(), 3, 12));

        // A suggestion is not a carousel: it is in neither the admin's rows nor a household's Today.
        Assert.Empty((await browser.GetFromJsonAsync<JsonElement>(Carousels)).GetProperty("rows").EnumerateArray());
        Assert.Empty(await FamilyRows(site));

        // A second night keeps the five and asks for none.
        Assert.Equal(0, (await Nightly(site)).Added);
        Assert.Equal(5, (await Waiting(browser)).Length);
    }

    [Fact]
    public async Task ReviewOpensEveryFieldAndSavingMakesAnOrdinaryDraftThatOnlyPublishPutsOnToday()
    {
        // Six events today, so a household still has three once its picks are taken out.
        Listing[] today = [.. Enumerable.Range(0, 6).Select(i => Events[0] with
        {
            Title = "Dip " + i, Venue = "Lido " + i, Start = Now.AddHours(2 + i), End = Now.AddHours(3 + i)
        })];
        var model = new FakeCarouselModel();
        model.Answer(FakeCarouselModel.Theme("By the water", today, "Sand and salt air", "wide",
            "Six dips fall on the same afternoon."));
        await using var site = Site(model, listings: today);
        var run = await Nightly(site);
        Assert.Equal(1, run.Added);
        using var browser = await Admin(site);
        var id = Id(Assert.Single(await Waiting(browser)));

        var opened = await browser.GetFromJsonAsync<JsonElement>($"{Suggestions}/{id}");
        Assert.Equal("Six dips fall on the same afternoon.", opened.GetProperty("reason").GetString());
        var events = opened.GetProperty("events").EnumerateArray().Select(e => e.GetProperty("id").GetString()!).ToArray();
        Assert.Equal(today.Select(Verification.EventId), events);
        Assert.All(events, key => Assert.EndsWith(" fits.", opened.GetProperty("reasons").GetProperty(key).GetString()));

        // The admin changed the title before saving.
        var saved = await browser.PostAsJsonAsync($"{Suggestions}/{id}/accept",
            Draft("Beside the water", events, "Sand and salt air", "wide"));
        Assert.Equal(HttpStatusCode.Created, saved.StatusCode);
        var detail = await saved.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("draft", detail.GetProperty("status").GetString());
        Assert.Equal("Started from an AI suggestion",
            detail.GetProperty("history")[0].GetProperty("summary").GetString());
        Assert.Empty(await Waiting(browser));
        Assert.Equal(HttpStatusCode.NotFound, (await browser.GetAsync($"{Suggestions}/{id}")).StatusCode);
        Assert.Empty(await FamilyRows(site));

        var carousel = detail.GetProperty("id").GetString();
        var list = await browser.GetFromJsonAsync<JsonElement>(Carousels);
        await Read(browser.PostAsJsonAsync($"{Carousels}/{carousel}/publish",
            new { version = list.GetProperty("version").GetInt32() }));
        Assert.Equal("Beside the water", Assert.Single(await FamilyRows(site)).GetProperty("title").GetString());
        // The mark stays in the history after later changes, and families get no AI marker.
        var history = (await browser.GetFromJsonAsync<JsonElement>($"{Carousels}/{carousel}")).GetProperty("history");
        Assert.Equal("Started from an AI suggestion", history[history.GetArrayLength() - 1].GetProperty("summary").GetString());
        Assert.DoesNotContain("AI", (await FamilyRows(site))[0].GetRawText());
    }

    [Fact]
    public async Task AcceptingRefusesAnotherKindAndAnUnknownSuggestion()
    {
        var model = new FakeCarouselModel();
        model.Answer(Theme("By the water", 0));
        await using var site = Site(model);
        await Nightly(site);
        using var browser = await Admin(site);
        var id = Id(Assert.Single(await Waiting(browser)));
        var automatic = new { kind = "automatic", size = "standard", title = "Free", note = "", rule = "free", version = 0 };
        Assert.Equal(HttpStatusCode.BadRequest,
            (await browser.PostAsJsonAsync($"{Suggestions}/{id}/accept", automatic)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await browser.PostAsJsonAsync(
            $"{Suggestions}/{Guid.NewGuid()}/accept", Draft("Any", []))).StatusCode);
        // An invalid draft keeps the suggestion waiting.
        Assert.Equal(HttpStatusCode.BadRequest,
            (await browser.PostAsJsonAsync($"{Suggestions}/{id}/accept", Draft("", []))).StatusCode);
        Assert.Single(await Waiting(browser));
    }

    [Fact]
    public async Task DismissRemovesAtOnceUndoBringsItBackAndTheThemeStaysAwayFor30Days()
    {
        var model = new FakeCarouselModel();
        model.Answer(Theme("By the water", 3), Theme("Evening swims", 6));
        await using var site = Site(model);
        await Nightly(site);
        using var browser = await Admin(site);
        var id = Id((await Waiting(browser))[0]);

        var after = await Read(browser.PostAsync($"{Suggestions}/{id}/dismiss", null));
        Assert.Equal(["Evening swims"], Titles(after.GetProperty("suggestions").EnumerateArray()));
        var undone = await Read(browser.PostAsync($"{Suggestions}/{id}/restore", null));
        Assert.Equal(["By the water", "Evening swims"], Titles(undone.GetProperty("suggestions").EnumerateArray()));

        // Another admin cannot undo this admin's dismissal.
        await Read(browser.PostAsync($"{Suggestions}/{id}/dismiss", null));
        await Read(browser.PostAsJsonAsync("https://admin.oggio.ca/api/admin/admins",
            new { email = "editor@example.org", role = "Editor" }));
        using var other = await Admin(site, "editor@example.org");
        Assert.Equal(HttpStatusCode.NotFound, (await other.PostAsync($"{Suggestions}/{id}/restore", null)).StatusCode);

        // The model proposes the theme again, by title and then by its events under a new name.
        site.Clock.Advance(TimeSpan.FromDays(1));
        Assert.Equal(0, (await Nightly(site)).Added);
        model.Answer(Theme("Water again", 3));
        Assert.Equal(0, (await Nightly(site)).Added);
        using var later = await Admin(site);
        Assert.Equal(["Evening swims"], Titles(await Waiting(later)));
    }

    [Fact]
    public async Task ADismissedThemeMayReturnAfter30Days()
    {
        var events = Enumerable.Range(0, 3).Select(i => Events[0] with
        {
            Title = "Late swim " + i, Start = Now.AddDays(40), End = Now.AddDays(40).AddHours(1)
        }).ToArray();
        var model = new FakeCarouselModel();
        model.Answer(FakeCarouselModel.Theme("Late swims", events));
        await using var site = new AdminApiTests.Site(extend: builder => builder.ConfigureServices(services =>
        {
            services.AddSingleton<IListings>(new FakeListings(events));
            services.AddSingleton<ICarouselModel>(model);
        }));
        site.Clock.Set(Now.AddDays(27));
        Assert.Equal(1, (await Nightly(site)).Added);
        using var browser = await Admin(site);
        await Read(browser.PostAsync($"{Suggestions}/{Id(Assert.Single(await Waiting(browser)))}/dismiss", null));
        site.Clock.Advance(TimeSpan.FromDays(10));
        Assert.Equal(0, (await Nightly(site)).Added);
    }

    [Fact]
    public async Task TheNightlyRunClearsSuggestionsOlderThan7DaysOrLeftWithFewerThan3UpcomingEvents()
    {
        var model = new FakeCarouselModel();
        model.Answer(Theme("Soon", 0), Theme("Later", 3, 4));
        await using var site = Site(model);
        await Nightly(site);
        using (var browser = await Admin(site))
            Assert.Equal(["Soon", "Later"], Titles(await Waiting(browser)));

        // A day on, the events of "Soon" have started. It is hidden at once and cleared by the run.
        model.Answer();
        site.Clock.Advance(TimeSpan.FromDays(1));
        using (var browser = await Admin(site))
            Assert.Equal(["Later"], Titles(await Waiting(browser)));
        Assert.Equal(1, (await Nightly(site)).Removed);

        // "Later" still has four upcoming events at seven days, and is cleared once older.
        site.Clock.Set(Now.AddDays(6.9));
        Assert.Equal(0, (await Nightly(site)).Removed);
        site.Clock.Set(Now.AddDays(7.1));
        Assert.Equal(1, (await Nightly(site)).Removed);
        using var last = await Admin(site);
        Assert.Empty(await Waiting(last));
    }

    [Fact]
    public async Task AThemeALiveOrDraftCarouselCoversIsDropped()
    {
        var model = new FakeCarouselModel();
        await using var site = Site(model);
        using var browser = await Admin(site);
        string[] Ids(int from, int count) => [.. Events.Skip(from).Take(count).Select(Verification.EventId)];
        await Read(browser.PostAsJsonAsync(Carousels, Draft("Weekend swims", Ids(0, 3))));
        var paused = (await Read(browser.PostAsJsonAsync(Carousels, Draft("Rainy days", Ids(6, 3)))))
            .GetProperty("id").GetString();
        foreach (var action in new[] { "publish", "pause" })
            await Read(browser.PostAsJsonAsync($"{Carousels}/{paused}/{action}", new
            {
                version = (await browser.GetFromJsonAsync<JsonElement>(Carousels)).GetProperty("version").GetInt32()
            }));

        // The same title, then two of the draft's three events, then a theme only a paused carousel holds.
        model.Answer(Theme("weekend swims", 3), Theme("Morning dips", 1), Theme("Indoor pools", 6));
        var run = await Nightly(site);
        Assert.Equal((1, 2), (run.Added, run.Dropped));
        Assert.Equal(["Indoor pools"], Titles(await Waiting(browser)));
        Assert.Contains("Weekend swims", model.Calls[^1].Titles);
    }

    [Fact]
    public async Task SuggestCarouselsAnswersWithTheCountOnceAMinuteForEachAdmin()
    {
        var model = new FakeCarouselModel();
        model.Answer(Theme("By the water", 0), Theme("Evening swims", 4));
        await using var site = Site(model);
        using var browser = await Admin(site);
        var before = await browser.GetFromJsonAsync<JsonElement>(Suggestions);
        Assert.Equal((9, true), (before.GetProperty("upcoming").GetInt32(), before.GetProperty("available").GetBoolean()));
        // Listing calls no model.
        Assert.Empty(model.Calls);

        var asked = await Read(browser.PostAsync(Suggestions, null));
        Assert.Equal(2, asked.GetProperty("added").GetInt32());
        Assert.Equal(2, asked.GetProperty("list").GetProperty("suggestions").GetArrayLength());

        var again = await browser.PostAsync(Suggestions, null);
        Assert.Equal(HttpStatusCode.TooManyRequests, again.StatusCode);
        Assert.Equal(60, again.Headers.RetryAfter!.Delta!.Value.TotalSeconds);
        Assert.Single(model.Calls);

        // Another admin has their own minute, and the same themes are nothing new.
        await Read(browser.PostAsJsonAsync("https://admin.oggio.ca/api/admin/admins",
            new { email = "editor@example.org", role = "Editor" }));
        using var other = await Admin(site, "editor@example.org");
        Assert.Equal(0, (await Read(other.PostAsync(Suggestions, null))).GetProperty("added").GetInt32());

        site.Clock.Advance(TimeSpan.FromSeconds(61));
        Assert.Equal(0, (await Read(browser.PostAsync(Suggestions, null))).GetProperty("added").GetInt32());
        Assert.Equal(2, (await Waiting(browser)).Length);
    }

    [Theory]
    [InlineData("unreachable")]
    [InlineData("slow")]
    [InlineData("budget")]
    [InlineData("invalid")]
    [InlineData("off")]
    public async Task AnUnusableModelSaysSoAndLeavesCarouselsAndSuggestionsUntouched(string failure)
    {
        var model = new FakeCarouselModel();
        model.Answer(Theme("By the water", 0));
        await using var site = Site(model, failure == "budget" ? 1 : null);
        await Nightly(site);
        using var browser = await Admin(site);
        await Read(browser.PostAsJsonAsync(Carousels, Draft("Rainy days", [])));
        model.Calls.Clear();
        model.Available = failure != "off";
        model.Reply = failure switch
        {
            "unreachable" => _ => throw new HttpRequestException("down"),
            "slow" => async token =>
            {
                await Task.Delay(Timeout.Infinite, token);
                return null;
            },
            "invalid" => _ => Task.FromResult<string?>("{\"suggestions\":[{\"title\":\"<script>\"}]}"),
            _ => model.Reply
        };
        // The 30-second limit passes without the test waiting for it.
        if (failure == "slow") site.Clock.Hasten = TimeSpan.FromMilliseconds(50);

        var refused = await browser.PostAsync(Suggestions, null);
        Assert.Equal(HttpStatusCode.ServiceUnavailable, refused.StatusCode);
        Assert.Equal(Unavailable, (await refused.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("detail").GetString());
        // The nightly call used the month's one call, so the budget case never reaches the model.
        if (failure is "budget" or "off") Assert.Empty(model.Calls);

        Assert.Equal(["By the water"], Titles(await Waiting(browser)));
        var list = await browser.GetFromJsonAsync<JsonElement>(Carousels);
        Assert.Equal("Rainy days", Assert.Single(list.GetProperty("rows").EnumerateArray()).GetProperty("title").GetString());
        Assert.Equal(failure != "off",
            (await browser.GetFromJsonAsync<JsonElement>(Suggestions)).GetProperty("available").GetBoolean());
        // Manual work goes on.
        await Read(browser.PostAsJsonAsync(Carousels, Draft("Park days", [])));
    }

    [Fact]
    public async Task AFailingNightlyStepIsLoggedWithoutFailingTheRun()
    {
        var model = new FakeCarouselModel { Reply = _ => throw new InvalidOperationException("broken") };
        await using var site = Site(model);
        await using var scope = site.Services.CreateAsyncScope();
        Assert.Null(await scope.ServiceProvider.GetRequiredService<SuggestCarousels>().Nightly(default));
    }

    [Fact]
    public async Task SuggestionEndpointsNeedAnAdminSessionAndTheWriteHeader()
    {
        await using var site = Site(new FakeCarouselModel());
        using var anonymous = site.Browser();
        Assert.Equal(HttpStatusCode.Unauthorized, (await anonymous.GetAsync(Suggestions)).StatusCode);
        using var browser = await Admin(site);
        browser.DefaultRequestHeaders.Remove("X-Oggio-Admin");
        Assert.Equal(HttpStatusCode.Forbidden, (await browser.PostAsync(Suggestions, null)).StatusCode);
        var listed = await browser.GetAsync(Suggestions);
        Assert.Equal("no-store", listed.Headers.CacheControl?.ToString());
    }
}
