// Acceptance Test
// Traces to: L2-305, L2-306, L2-307, L2-308, L2-309, L2-310, L2-311, L2-312, L2-313, L2-314, L2-315, L2-316
// Description: A household's personalisation decides what Today suggests, and "Not interested" learns from a reason.
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Oggio.Application;
using Oggio.Domain;

namespace Oggio.Tests;

public class PersonalisationTests
{
    // 08:00 on Saturday 11 July in Ottawa.
    private static readonly DateTimeOffset Now = DateTimeOffset.Parse("2026-07-11T12:00:00Z");
    private static readonly Listing Film = Outing("Film club", 2, 3.5, "Films", "Cinema");
    private static readonly Listing Farm = Outing("Farm feeding", 3, 4, "Animals", "Farm") with { Price = 12 };
    private static readonly Listing Swim = Outing("Splash time", 4, 5, "Swimming", "Pool");
    private const string Url = "/api/personalisation";

    private static Listing Outing(string title, double from, double until, string interest, string venue) =>
        new(title, Now.AddHours(from), Now.AddHours(until), venue, 45.42, -75.7,
            "https://example.org/" + title.Replace(' ', '-'), 0, 0, 12, [interest], Now);

    private static async Task<HttpClient> Open(FamilyHost host)
    {
        var browser = host.Browser();
        (await browser.PostAsync("/api/household", null)).EnsureSuccessStatusCode();
        host.Store.Families[host.Store.Families.Keys.Single()] = new(new()
        {
            ["name"] = ["Maya"], ["partner"] = ["On my own"], ["kids"] = ["Yes"],
            ["child1-name"] = ["Ada"], ["child1-age"] = ["5"], ["child1-interests"] = [],
            ["child1-more"] = ["No"], ["faith"] = [], ["location"] = ["45.42", "-75.7", "America/Toronto"],
            ["cars"] = ["One"], ["travel"] = ["30"], ["commitments"] = []
        }, new(45.42, -75.7, "America/Toronto"));
        return browser;
    }

    private static async Task<JsonElement[]> Picks(HttpClient browser) =>
        [.. (await browser.GetFromJsonAsync<JsonElement>("/api/today")).GetProperty("picks").EnumerateArray()];

    private static async Task<string[]> Titles(HttpClient browser) =>
        [.. (await Picks(browser)).Select(p => p.GetProperty("title").GetString()!)];

    private static async Task<string> IdOf(HttpClient browser, string title) =>
        (await Picks(browser)).Single(p => p.GetProperty("title").GetString() == title).GetProperty("id").GetString()!;

    private static object Body(string mode = "mix", object? level = null, string[]? only = null, int? priceMax = null,
        string[]? times = null, string setting = "any", int? travel = null) => new
    {
        mode, level = level ?? new Dictionary<string, string>(), only = only ?? [], priceMax,
        timesOfDay = times ?? ["morning", "afternoon", "evening"], setting, discovery = "balanced", travel
    };

    [Fact]
    public void OldestHiddenEventsAndMutedOrganisersDropOffIndependently()
    {
        var current = Personalisation.Default;
        for (var i = 0; i <= 200; i++)
        {
            var item = Farm with { Provider = "Provider " + i };
            current = current.NotInterested("event-" + i, item, 12, 30, "organiser", Now.AddMinutes(i)).Next;
        }
        Assert.Equal(200, current.Hidden.Length);
        Assert.Equal("event-200", current.Hidden.First().Id);
        Assert.Equal("event-1", current.Hidden.Last().Id);
        Assert.Equal(50, current.MutedOrganisers.Length);
        Assert.Equal("Provider 151", current.MutedOrganisers.First());
        Assert.Equal("Provider 200", current.MutedOrganisers.Last());
        current = current.NotInterestedInFilm(42, "Lighthouse Fox", "once", Now.AddDays(1));
        Assert.Equal(200, current.Hidden.Length);
        Assert.Equal("event-2", current.Hidden.Last().Id);
        Assert.Equal("film-42", current.Hidden.First().Id);
    }

    // L2-305, L2-309, L2-316. Only counts leave the server for excluded outings.
    [Fact]
    public async Task PreviewExplainsExclusionsAndNeverReturnsExcludedEvents()
    {
        await using var host = new FamilyHost(new FakeListings(Film with { Latitude = 45.46 }, Farm with { Latitude = 45.46 }, Swim with { Latitude = 45.46 }));
        using var browser = await Open(host);
        (await browser.PutAsJsonAsync(Url, Body(priceMax: 5, times: ["morning"]))).EnsureSuccessStatusCode();
        using var response = await browser.GetAsync(Url + "/preview");
        response.EnsureSuccessStatusCode();
        Assert.True(response.Headers.CacheControl?.Private);
        Assert.True(response.Headers.CacheControl?.NoStore);
        var preview = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("Film club", Assert.Single(preview.GetProperty("suggestions").EnumerateArray()).GetProperty("title").GetString());
        Assert.Equal(Verification.EventId(Film), preview.GetProperty("suggestions")[0].GetProperty("id").GetString());
        Assert.DoesNotContain("Farm feeding", preview.ToString());
        Assert.DoesNotContain("Splash time", preview.ToString());
        Assert.Equal(["Outside your times", "Over your price"], preview.GetProperty("excluded").EnumerateArray()
            .Select(x => x.GetProperty("reason").GetString()).Order(StringComparer.Ordinal));
        (await browser.PutAsJsonAsync(Url, Body(travel: 5))).EnsureSuccessStatusCode();
        preview = await browser.GetFromJsonAsync<JsonElement>(Url + "/preview");
        var group = Assert.Single(preview.GetProperty("excluded").EnumerateArray());
        Assert.Equal("Too far", group.GetProperty("reason").GetString());
        Assert.Equal(3, group.GetProperty("count").GetInt32());
        using var visitor = host.Browser();
        Assert.Equal(HttpStatusCode.Unauthorized, (await visitor.GetAsync(Url + "/preview")).StatusCode);
    }

    [Fact]
    public async Task PreviewIncludesFilmReleasesAndHonoursOutdoorOnly()
    {
        await using var host = new FamilyHost(new Cinema());
        using var browser = await Open(host);
        (await browser.PutAsJsonAsync(Url, Body("only", only: ["films"]))).EnsureSuccessStatusCode();
        var preview = await browser.GetFromJsonAsync<JsonElement>(Url + "/preview");
        Assert.Contains("Lighthouse Fox", preview.ToString());
        Assert.Equal("film-42", preview.GetProperty("suggestions")[0].GetProperty("id").GetString());
        (await browser.PutAsJsonAsync(Url, Body("only", only: ["films"], setting: "outdoor"))).EnsureSuccessStatusCode();
        var today = await browser.GetFromJsonAsync<JsonElement>("/api/today");
        Assert.Empty(today.GetProperty("films").EnumerateArray());
        preview = await browser.GetFromJsonAsync<JsonElement>(Url + "/preview");
        Assert.DoesNotContain("Lighthouse Fox", preview.ToString());
        Assert.Contains("Indoors", preview.ToString());
    }

    [Fact]
    public async Task ANewHouseholdSeesEverythingAndTheCatalogue()
    {
        await using var host = new FamilyHost(new FakeListings(Film, Farm, Swim));
        using var browser = await Open(host);

        var view = await browser.GetFromJsonAsync<JsonElement>(Url);
        Assert.Equal("mix", view.GetProperty("mode").GetString());
        Assert.Equal(30, view.GetProperty("travel").GetInt32());
        Assert.Equal(11, view.GetProperty("activities").GetArrayLength());
        Assert.Equal("Arts & crafts", view.GetProperty("activities")[3].GetProperty("label").GetString());
        Assert.Equal(0, view.GetProperty("hidden").GetArrayLength());
        Assert.Equal(2, (await Titles(browser)).Length);
    }

    [Fact]
    public async Task OnlyFilmsShowsNothingButFilms()
    {
        await using var host = new FamilyHost(new FakeListings(Film, Farm, Swim));
        using var browser = await Open(host);

        var saved = await browser.PutAsJsonAsync(Url, Body("only", only: ["films"]));
        Assert.Equal(HttpStatusCode.OK, saved.StatusCode);
        Assert.Equal(["Film club"], await Titles(browser));

        // With nothing chosen, nothing but the featured pick can show (L2-306).
        (await browser.PutAsJsonAsync(Url, Body("only"))).EnsureSuccessStatusCode();
        Assert.Empty(await Titles(browser));
    }

    [Fact]
    public async Task NeverHidesAnActivityAndLoveLeads()
    {
        await using var host = new FamilyHost(new FakeListings(Film, Farm, Swim));
        using var browser = await Open(host);

        (await browser.PutAsJsonAsync(Url, Body(level: new Dictionary<string, string>
        {
            ["films"] = "never", ["swimming"] = "love"
        }))).EnsureSuccessStatusCode();
        var titles = await Titles(browser);
        Assert.Equal("Splash time", titles[0]);
        Assert.DoesNotContain("Film club", titles);
    }

    [Fact]
    public async Task LimitsFilterByPriceAndTimeOfDayAndShareTheTravelAnswer()
    {
        await using var host = new FamilyHost(new FakeListings(Film, Farm, Swim));
        using var browser = await Open(host);

        (await browser.PutAsJsonAsync(Url, Body(priceMax: 10, travel: 45))).EnsureSuccessStatusCode();
        Assert.DoesNotContain("Farm feeding", await Titles(browser));
        Assert.Equal(["45"], host.Store.Families.Values.Single().Answers["travel"]);

        // Film starts at 10:00 local, the others after noon.
        (await browser.PutAsJsonAsync(Url, Body(times: ["afternoon", "evening"]))).EnsureSuccessStatusCode();
        Assert.DoesNotContain("Film club", await Titles(browser));
    }

    [Theory]
    [InlineData("{\"mode\":\"sometimes\"}")]
    [InlineData("{\"level\":{\"films\":\"adore\"}}")]
    [InlineData("{\"level\":{\"golf\":\"love\"}}")]
    [InlineData("{\"only\":[\"films\",\"films\"]}")]
    [InlineData("{\"priceMax\":7}")]
    [InlineData("{\"timesOfDay\":[\"night\"]}")]
    [InlineData("{\"travel\":62}")]
    [InlineData("{\"hidden\":[]}")]
    public async Task RejectsChoicesOutsideTheCatalogue(string json)
    {
        await using var host = new FamilyHost(new FakeListings(Film));
        using var browser = await Open(host);
        var response = await browser.PutAsync(Url, new StringContent(json, System.Text.Encoding.UTF8, "application/json"));
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task NotInterestedHidesItListsItAndUndoBringsItBack()
    {
        await using var host = new FamilyHost(new FakeListings(Film, Farm, Swim));
        using var browser = await Open(host);
        var id = await IdOf(browser, (await Titles(browser))[0]);
        var first = (await Titles(browser))[0];

        var response = await browser.PostAsJsonAsync(Url + "/not-interested", new { eventId = id, reason = "once" });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("Hidden. We won’t suggest it again.", body.GetProperty("message").GetString());
        var hidden = body.GetProperty("personalisation").GetProperty("hidden")[0];
        Assert.Equal(first, hidden.GetProperty("title").GetString());
        Assert.Equal("Just not this one", hidden.GetProperty("detail").GetString());
        Assert.True(body.GetProperty("personalisation").GetProperty("canUndo").GetBoolean());
        Assert.DoesNotContain(first, await Titles(browser));

        (await browser.PostAsync(Url + "/undo", null)).EnsureSuccessStatusCode();
        Assert.Contains(first, await Titles(browser));
        Assert.Equal(HttpStatusCode.Conflict, (await browser.PostAsync(Url + "/undo", null)).StatusCode);
    }

    [Fact]
    public async Task BringBackAndStartAgainRestoreHiddenEvents()
    {
        await using var host = new FamilyHost(new FakeListings(Film, Farm, Swim));
        using var browser = await Open(host);
        var title = (await Titles(browser))[0];
        var id = await IdOf(browser, title);
        (await browser.PostAsJsonAsync(Url + "/not-interested", new { eventId = id, reason = "once" })).EnsureSuccessStatusCode();

        var back = await browser.DeleteAsync($"{Url}/hidden/{id}");
        Assert.Equal(0, (await back.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("hidden").GetArrayLength());
        Assert.Contains(title, await Titles(browser));

        (await browser.PutAsJsonAsync(Url, Body("only", only: ["films"], travel: 20))).EnsureSuccessStatusCode();
        (await browser.DeleteAsync(Url)).EnsureSuccessStatusCode();
        var view = await browser.GetFromJsonAsync<JsonElement>(Url);
        Assert.Equal("mix", view.GetProperty("mode").GetString());
        // Start again keeps the household's travel limit (L2-314).
        Assert.Equal(20, view.GetProperty("travel").GetInt32());
    }

    [Theory]
    [InlineData("activity", "No more animals suggestions.")]
    [InlineData("organiser", "Muted Farm.")]
    [InlineData("price", "Hidden, and your picks are updated.")]
    public async Task EachReasonTeachesItsOwnRule(string reason, string message)
    {
        await using var host = new FamilyHost(new FakeListings(Film, Farm, Swim));
        using var browser = await Open(host);
        var id = TodayPlan.EventIdOf(Farm);

        var response = await browser.PostAsJsonAsync(Url + "/not-interested", new { eventId = id, reason });
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(message, body.GetProperty("message").GetString());
        var view = body.GetProperty("personalisation");
        switch (reason)
        {
            case "activity":
                Assert.Equal("never", view.GetProperty("level").GetProperty("animals").GetString());
                break;
            case "organiser":
                Assert.Equal("Farm", view.GetProperty("mutedOrganisers")[0].GetString());
                break;
            case "price":
                Assert.Equal(11, view.GetProperty("priceMax").GetInt32());
                break;
        }
    }

    [Fact]
    public async Task TheSheetOffersReasonsForTheEvent()
    {
        await using var host = new FamilyHost(new FakeListings(Film, Farm, Swim));
        using var browser = await Open(host);
        var view = await browser.GetFromJsonAsync<JsonElement>($"{Url}/reasons/{TodayPlan.EventIdOf(Farm)}");
        Assert.Equal("Farm feeding", view.GetProperty("title").GetString());
        var labels = view.GetProperty("choices").EnumerateArray().Select(c => c.GetProperty("label").GetString()).ToArray();
        Assert.Equal("Just not this one", labels[0]);
        Assert.Contains("Not into animals", labels);
        Assert.Contains("Too expensive ($12)", labels);
        Assert.Contains("Not right for our ages (0–12)", labels);
        Assert.Equal("Not Farm", labels[^1]);
        Assert.DoesNotContain(labels, l => l!.StartsWith("Too far", StringComparison.Ordinal));
        Assert.Equal(HttpStatusCode.NotFound, (await browser.GetAsync($"{Url}/reasons/nope")).StatusCode);
    }

    [Fact]
    public async Task NotInterestedRejectsAnUnknownEventOrReason()
    {
        await using var host = new FamilyHost(new FakeListings(Film));
        using var browser = await Open(host);
        Assert.Equal(HttpStatusCode.NotFound,
            (await browser.PostAsJsonAsync(Url + "/not-interested", new { eventId = "abc", reason = "once" })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest,
            (await browser.PostAsJsonAsync(Url + "/not-interested", new { eventId = "abc", reason = "bored" })).StatusCode);
    }

    [Fact]
    public async Task PersonalisationIsNeverCached()
    {
        await using var host = new FamilyHost(new FakeListings(Film));
        using var browser = await Open(host);
        var response = await browser.GetAsync(Url);
        Assert.Contains("no-store", response.Headers.CacheControl!.ToString());
    }

    [Fact]
    public void TooFarLowersTheLimitBelowTheEvent()
    {
        var (next, travel) = Personalisation.Default.NotInterested("x", Swim, 27, 30, "far", Now);
        Assert.Equal(22, travel);
        Assert.Equal("Too far (27 min)", next.Hidden[0].Detail);
        Assert.Equal(5, Personalisation.Default.NotInterested("x", Swim, 6, 30, "far", Now).Travel);
    }

    [Fact]
    public async Task LearnedLimitsSurviveOtherChangesAndCannotBeRaisedByHidingSomething()
    {
        await using var host = new FamilyHost(new FakeListings(Farm));
        using var browser = await Open(host);
        var hide = new { eventId = TodayPlan.EventIdOf(Farm), reason = "price" };
        (await browser.PostAsJsonAsync(Url + "/not-interested", hide)).EnsureSuccessStatusCode();
        (await browser.PutAsJsonAsync(Url, Body(priceMax: 11, setting: "indoor"))).EnsureSuccessStatusCode();
        (await browser.PutAsJsonAsync(Url, Body(priceMax: 5))).EnsureSuccessStatusCode();
        (await browser.PostAsJsonAsync(Url + "/not-interested", hide)).EnsureSuccessStatusCode();
        var result = await browser.GetFromJsonAsync<JsonElement>(Url);
        Assert.Equal(5, result.GetProperty("priceMax").GetInt32());
    }

    [Fact]
    public async Task PersonalisationTravelOverridesAnEarlierRetainedSelection()
    {
        var outing = Farm with { Latitude = 45.46 };
        await using var host = new FamilyHost(new FakeListings(outing));
        using var browser = await Open(host);
        (await browser.PutAsJsonAsync("/api/steps/driving?returnToHousehold=true", new { cars = 1, minutes = 25 })).EnsureSuccessStatusCode();
        Assert.NotNull(host.Store.Families.Values.Single().Today);
        Assert.Contains("Farm feeding", await Titles(browser));
        (await browser.PutAsJsonAsync(Url, Body(travel: 5))).EnsureSuccessStatusCode();
        Assert.Empty(await Titles(browser));
    }

    [Fact]
    public void IndoorsComesFromTheFacilityCheckThenTheActivity()
    {
        var indoor = new Personalisation { Setting = "indoor" };
        Assert.True(indoor.Allows(Film, 10, "a"));
        Assert.False(indoor.Allows(Swim, 10, "b"));
        Assert.True(indoor.Allows(Swim with { Facility = new("p", true, Notice.NoneListed, Now) }, 10, "c"));
        Assert.Equal("evening", Personalisation.TimeOfDay(17));
        Assert.Equal("afternoon", Personalisation.TimeOfDay(12));
    }

    [Fact]
    public async Task TheFeaturedPickIgnoresPersonalisation()
    {
        await using var host = new FamilyHost(new FakeListings(Film, Farm, Swim));
        using var browser = await Open(host);
        (await browser.PutAsJsonAsync(Url, Body(mode: "only"))).EnsureSuccessStatusCode();
        using var visitor = host.Browser();

        var mine = await browser.GetAsync("/api/home-pick");
        var everyone = await visitor.GetAsync("/api/home-pick");

        Assert.Equal(everyone.StatusCode, mine.StatusCode);
        Assert.Equal(await everyone.Content.ReadAsStringAsync(), await mine.Content.ReadAsStringAsync());
        Assert.Empty(await Titles(browser));
    }

    [Fact]
    public async Task TodaySaysWhenPersonalisationLeavesNothing()
    {
        await using var host = new FamilyHost(new FakeListings(Film, Farm, Swim));
        using var browser = await Open(host);
        Assert.False((await browser.GetFromJsonAsync<JsonElement>("/api/today")).GetProperty("personalisationFilteredDay").GetBoolean());

        (await browser.PutAsJsonAsync(Url, Body(mode: "only", only: ["theatre"]))).EnsureSuccessStatusCode();
        var today = await browser.GetFromJsonAsync<JsonElement>("/api/today");

        Assert.Empty(today.GetProperty("picks").EnumerateArray());
        Assert.True(today.GetProperty("personalisationFilteredDay").GetBoolean());
    }

    private sealed class Cinema() : FakeListings(Farm), IListings
    {
        public static readonly Film Fox = new(42, "Lighthouse Fox", "G", 98, new(2026, 7, 11), "/api/films/42/poster", "Adventure", "A rescue.");
        public Task<FilmCatalogue?> Films(CancellationToken token) =>
            Task.FromResult<FilmCatalogue?>(new(Now.AddHours(-1), new(), [Fox]));
    }

    [Fact]
    public async Task AFilmCanBeHiddenLikeAnEvent()
    {
        await using var host = new FamilyHost(new Cinema());
        using var browser = await Open(host);
        (await browser.PutAsJsonAsync(Url, Body(level: new Dictionary<string, string> { ["films"] = "love" }))).EnsureSuccessStatusCode();
        async Task<int> Films() => (await browser.GetFromJsonAsync<JsonElement>("/api/today")).GetProperty("films").GetArrayLength();
        Assert.Equal(1, await Films());

        var reasons = await browser.GetFromJsonAsync<JsonElement>(Url + "/reasons/film-42");
        Assert.Equal("Lighthouse Fox", reasons.GetProperty("title").GetString());
        Assert.Equal(JsonValueKind.Null, reasons.GetProperty("start").ValueKind);
        Assert.Equal(["once", "activity"], reasons.GetProperty("choices").EnumerateArray().Select(c => c.GetProperty("id").GetString()));
        Assert.Equal(HttpStatusCode.BadRequest,
            (await browser.PostAsJsonAsync(Url + "/not-interested", new { eventId = "film-42", reason = "far" })).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound,
            (await browser.PostAsJsonAsync(Url + "/not-interested", new { eventId = "film-7", reason = "once" })).StatusCode);

        var hidden = await browser.PostAsJsonAsync(Url + "/not-interested", new { eventId = "film-42", reason = "once" });
        hidden.EnsureSuccessStatusCode();
        Assert.Equal(0, await Films());
        var view = await browser.GetFromJsonAsync<JsonElement>(Url);
        Assert.Equal("film-42", view.GetProperty("hidden")[0].GetProperty("id").GetString());

        (await browser.DeleteAsync(Url + "/hidden/film-42")).EnsureSuccessStatusCode();
        Assert.Equal(1, await Films());
        (await browser.PostAsJsonAsync(Url + "/not-interested", new { eventId = "film-42", reason = "activity" })).EnsureSuccessStatusCode();
        view = await browser.GetFromJsonAsync<JsonElement>(Url);
        Assert.Equal("never", view.GetProperty("level").GetProperty("films").GetString());
    }

    [Theory]
    [InlineData("film-42", 42)]
    [InlineData("film--33906", -33906)]
    [InlineData("FILM-7", 7)]
    [InlineData("film-", null)]
    [InlineData("film-4x", null)]
    [InlineData("a1b2", null)]
    public void FilmKeysRoundTrip(string key, int? id)
    {
        Assert.Equal(id, Personalisation.FilmIdOf(key));
        if (id is { } value) Assert.Equal(key.ToLowerInvariant(), Personalisation.FilmKey(value));
    }
}

