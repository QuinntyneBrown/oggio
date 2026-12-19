// Acceptance Test
// Traces to: L2-368, L2-141, L2-144, L2-146, L2-150, L2-249
// Description: Publish, pause, reorder, delete and restore carousels and see each change on a household's next request.
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Oggio.Application;
using Oggio.Domain;

namespace Oggio.Tests;

public class AdminCarouselPublishTests
{
    private const string Admin = "https://admin.oggio.ca/api/admin/carousels";
    private const string Family = "https://oggio.ca/api/today/carousels";
    private static readonly DateTimeOffset Now = new(2026, 12, 18, 15, 0, 0, TimeSpan.Zero);
    private static readonly Listing[] Week = [.. Enumerable.Range(0, 6).Select(i => new Listing("Swim " + i,
        Now.AddHours(2 + i), Now.AddHours(3 + i), "Pool " + i, 43.65, -79.38, "https://example.org/" + i, 0, 0, 120,
        ["Swimming"], Now))];

    private static AdminApiTests.Site Site(params Listing[] listings)
    {
        var site = new AdminApiTests.Site(extend: builder => builder.UseSetting("Carousels:ApplyVisibilityRules", "true").ConfigureServices(services =>
            services.AddSingleton<IListings>(new FakeListings(listings.Length == 0 ? Week : listings))));
        site.Clock.Set(Now);
        return site;
    }

    private static object Draft(string title, IEnumerable<Listing> events, int version = 0) => new
    {
        kind = "editorial", size = "standard", title, note = "", eventIds = events.Select(Verification.EventId),
        version
    };

    private static async Task<JsonElement> Read(Task<HttpResponseMessage> call)
    {
        var response = await call;
        var body = await response.Content.ReadAsStringAsync();
        Assert.True(response.IsSuccessStatusCode, $"{(int)response.StatusCode} {body}");
        return JsonSerializer.Deserialize<JsonElement>(body);
    }

    private static Task<JsonElement> List(HttpClient browser) => browser.GetFromJsonAsync<JsonElement>(Admin);
    private static int Version(JsonElement list) => list.GetProperty("version").GetInt32();
    private static string[] Titles(JsonElement list) =>
        [.. list.GetProperty("rows").EnumerateArray().Select(row => row.GetProperty("title").GetString()!)];
    private static string? Status(JsonElement list, int row) =>
        list.GetProperty("rows")[row].GetProperty("status").GetString();

    private static async Task<string> Create(HttpClient browser, string title, params Listing[] events) =>
        (await Read(browser.PostAsJsonAsync(Admin, Draft(title, events)))).GetProperty("id").GetString()!;

    internal static async Task<JsonElement> Act(HttpClient browser, string id, string action) =>
        await Read(browser.PostAsJsonAsync($"{Admin}/{id}/{action}", new { version = Version(await List(browser)) }));

    internal static async Task<HttpClient> Household(AdminApiTests.Site site, bool sample = false)
    {
        var home = site.CreateClient(new() { BaseAddress = new Uri("https://oggio.ca") });
        (await home.PostAsync("/api/household", null)).EnsureSuccessStatusCode();
        await Read(home.PutAsJsonAsync("/api/steps/about", new { name = "Maya", home = sample ? "kids" : "solo" }));
        if (sample)
            await Read(home.PutAsJsonAsync("/api/steps/children", new
            {
                children = new[] {
                    new { name = "Leo", age = 8, interests = Array.Empty<string>() },
                    new { name = "Ada", age = 5, interests = Array.Empty<string>() }
                }
            }));
        await Read(home.PutAsJsonAsync("/api/steps/faith", new { faith = (string?)null }));
        await Read(home.PutAsJsonAsync("/api/steps/location", new { place = "Toronto" }));
        await Read(home.PutAsJsonAsync("/api/steps/driving", new { cars = 1, minutes = 30 }));
        if (sample)
            (await home.PostAsJsonAsync("/api/commitments",
                new { name = "Lunch", day = "Friday", start = "12:00", end = "13:00", who = "Everyone" }))
                .EnsureSuccessStatusCode();
        await Read(home.PutAsJsonAsync("/api/steps/commitments", new { }));
        return home;
    }

    [Fact]
    public async Task UnfilteredHandPickedRowsKeepPublishedItemsWithoutFeedListings()
    {
        await using var site = new AdminApiTests.Site();
        using var admin = site.Browser();
        await site.SignIn(admin, "owner@example.org");
        using var home = await Household(site);
        var draft = new { kind = "editorial", title = "Concerts", note = "", size = "standard",
            eventIds = new[] { "charlie-brown-christmas" } };
        var created = await Read(admin.PostAsJsonAsync(Admin, draft));
        await Act(admin, created.GetProperty("id").GetString()!, "publish");
        var page = await home.GetFromJsonAsync<JsonElement>(Family + "/concerts");
        var card = Assert.Single(page.GetProperty("events").EnumerateArray());
        Assert.Equal("Charlie Brown Christmas", card.GetProperty("title").GetString());
        Assert.Equal(JsonValueKind.Null, card.GetProperty("minutes").ValueKind);
    }

    [Theory]
    [InlineData("thisAfternoon", "concerts")]
    [InlineData("thisWeekend", "this-weekend")]
    public async Task UnfilteredAutomaticRowsMatchThePublishedConcertInPreviewAndOnToday(string rule, string slug)
    {
        await using var site = new AdminApiTests.Site();
        site.Clock.Set(Now);
        using var admin = site.Browser();
        await site.SignIn(admin, "owner@example.org");
        using var home = await Household(site);
        var draft = new { kind = "automatic", rule, title = "Concerts", note = "", size = "standard" };
        var created = await Read(admin.PostAsJsonAsync(Admin, draft));
        await Act(admin, created.GetProperty("id").GetString()!, "publish");
        var preview = await Read(admin.PostAsJsonAsync(Admin + "/preview", draft));
        var page = await home.GetFromJsonAsync<JsonElement>(Family + "/" + slug);
        foreach (var result in new[] { page, preview })
            Assert.Contains(result.GetProperty("events").EnumerateArray(),
                item => item.GetProperty("id").GetString() == "charlie-brown-christmas");
    }

    [Fact]
    public async Task UnfilteredRowsSurviveAQuietDayDatesAndLimits()
    {
        var listings = Enumerable.Range(0, 205).Select(i => Week[0] with
        {
            Title = $"Future outing {i}", Start = Now.AddDays(9), End = Now.AddDays(9).AddHours(1),
            Url = $"https://example.org/next/{i}", Price = i == 204 ? 5 : 0
        }).ToArray();
        await using var site = new AdminApiTests.Site(extend: builder => builder.ConfigureServices(services =>
            services.AddSingleton<IListings>(new FakeListings(listings))));
        site.Clock.Set(Now);
        using var admin = site.Browser();
        await site.SignIn(admin, "owner@example.org");
        using var home = await Household(site);
        var today = await home.GetFromJsonAsync<JsonElement>("https://oggio.ca/api/today");
        Assert.Empty(today.GetProperty("picks").EnumerateArray());
        for (var i = 0; i < 16; i++)
        {
            var draft = new
            {
                kind = i == 0 ? "automatic" : i == 1 ? "personal" : "editorial",
                title = $"Row {i}", size = "standard", note = "", showFrom = "2027-01-01",
                rule = i == 0 ? "free" : null, signal = i == 1 ? "goodFits" : null,
                eventIds = i > 1 ? new[] { Verification.EventId(listings[204]) } : Array.Empty<string>()
            };
            var created = await Read(admin.PostAsJsonAsync(Admin, draft));
            await Act(admin, created.GetProperty("id").GetString()!, "publish");
        }
        var body = await home.GetFromJsonAsync<JsonElement>(Family);
        var rows = body.GetProperty("carousels");
        Assert.Equal(16, rows.GetArrayLength());
        Assert.Equal(205, body.GetProperty("total").GetInt32());
        Assert.Equal(204, rows[0].GetProperty("count").GetInt32());
        Assert.Equal(205, rows[1].GetProperty("count").GetInt32());
        Assert.Equal(1, rows[15].GetProperty("count").GetInt32());
        var page = await home.GetFromJsonAsync<JsonElement>(Family + "/row-0");
        Assert.Equal(204, page.GetProperty("events").GetArrayLength());
        Assert.True(today.GetProperty("unfilteredCarousels").GetBoolean());
    }

    [Fact]
    public async Task SampleRechecksDepartureAndNamesExcludedEventsWithoutRequiringPhotos()
    {
        var swim = Week[0] with { Start = Now.AddMinutes(20), End = Now.AddMinutes(40), Price = 25 };
        var later = Week[1..3].Select(x => x with { Start = x.Start.AddHours(3), End = x.End.AddHours(3) });
        Listing[] events = [swim, Week[0], Week[1] with { Latitude = 44.2 }, Week[2] with { MinAge = 9 },
            Week[3] with { VerifiedAt = Now.AddDays(-1) }, Week[4] with { Start = Week[4].Start.AddDays(1) }, .. later];
        await using var site = Site(events);
        using var browser = site.Browser();
        await site.SignIn(browser, "owner@example.org");
        var cards = await browser.GetFromJsonAsync<JsonElement>(Admin + "/events");
        var reasons = cards.EnumerateArray().Select(e => e.GetProperty("facts").GetProperty("reason").GetString()).ToArray();
        Assert.Null(reasons[0]);
        foreach (var reason in new[] { "plan", "drive limit", "age range", "verified today", "Different day", "Today pick" })
            Assert.Contains(reasons, r => r?.Contains(reason) == true);
        site.Clock.Set(Now.AddMinutes(19));
        var preview = await Read(browser.PostAsJsonAsync(Admin + "/preview", Draft("Swimming", [swim])));
        Assert.Equal(0, preview.GetProperty("sample").GetProperty("count").GetInt32());
        Assert.Contains("Leave by", preview.GetProperty("events")[0].GetProperty("facts").GetProperty("reason").GetString());
    }

    [Fact]
    public async Task SampleExplainsOneOfFourAndTwoReplacementsRestoreToday()
    {
        var late = Week.Take(3).Select((e, i) => e with
        {
            Title = "Art " + i, Start = Now.AddMinutes(1), End = Now.AddHours(1), Latitude = 43.70
        }).ToArray();
        var later = Week.Select(e => e with { Start = e.Start.AddHours(3), End = e.End.AddHours(3) }).ToArray();
        await using var site = Site([.. late, .. later]);
        using var browser = site.Browser();
        await site.SignIn(browser, "owner@example.org");
        var four = late.Append(later[3]).ToArray();
        var id = await Create(browser, "Afternoon", four);
        var list = await Act(browser, id, "publish");
        var check = list.GetProperty("rows")[0].GetProperty("sample");
        Assert.Equal(1, check.GetProperty("count").GetInt32());
        var preview = await Read(browser.PostAsJsonAsync(Admin + "/preview", Draft("Afternoon", four)));
        Assert.Equal(4, preview.GetProperty("events").GetArrayLength());
        Assert.All(preview.GetProperty("events").EnumerateArray().Take(3),
            e => Assert.Contains("Leave by", e.GetProperty("facts").GetProperty("reason").GetString()));
        using var home = await Household(site, sample: true);
        Assert.Empty((await home.GetFromJsonAsync<JsonElement>(Family)).GetProperty("carousels").EnumerateArray());
        var detail = await browser.GetFromJsonAsync<JsonElement>($"{Admin}/{id}");
        var replacements = new[] { late[0], later[3], later[4], later[5] };
        await Read(browser.PutAsJsonAsync($"{Admin}/{id}",
            Draft("Afternoon", replacements, detail.GetProperty("draft").GetProperty("version").GetInt32())));
        Assert.Equal(3, (await List(browser)).GetProperty("rows")[0].GetProperty("sample").GetProperty("count").GetInt32());
        var row = Assert.Single((await home.GetFromJsonAsync<JsonElement>(Family)).GetProperty("carousels").EnumerateArray());
        Assert.Equal(3, row.GetProperty("count").GetInt32());
        Assert.DoesNotContain("sample", row.GetRawText());
    }

    [Fact]
    public async Task PublishedPausedAndEditedRowsReachTheNextHouseholdRequest()
    {
        await using var site = Site();
        using var browser = site.Browser();
        await site.SignIn(browser, "owner@example.org");
        using var home = await Household(site);
        var id = await Create(browser, "On the water", Week);
        var thin = await Create(browser, "Just two", Week[0], Week[1]);
        Assert.Empty((await home.GetFromJsonAsync<JsonElement>(Family)).GetProperty("carousels").EnumerateArray());

        var list = await Act(browser, id, "publish");
        Assert.Equal("live", Status(list, 0));
        list = await Act(browser, thin, "publish");
        Assert.Equal("live", Status(list, 1));

        var picks = (await home.GetFromJsonAsync<JsonElement>("/api/today")).GetProperty("picks").EnumerateArray()
            .Select(p => p.GetProperty("title").GetString()).ToArray();
        var seen = await home.GetFromJsonAsync<JsonElement>(Family);
        // Two chosen events cannot make a row, so only the full one shows, without today's picks.
        var row = Assert.Single(seen.GetProperty("carousels").EnumerateArray());
        Assert.Equal("On the water", row.GetProperty("title").GetString());
        Assert.Equal(4, row.GetProperty("count").GetInt32());
        Assert.DoesNotContain(row.GetProperty("events").EnumerateArray(),
            e => picks.Contains(e.GetProperty("title").GetString()));
        Assert.DoesNotContain("Priya", seen.GetRawText());
        Assert.DoesNotContain("editorial", seen.GetRawText());

        var detail = await browser.GetFromJsonAsync<JsonElement>($"{Admin}/{id}");
        Assert.Equal("live", detail.GetProperty("status").GetString());
        await Read(browser.PutAsJsonAsync($"{Admin}/{id}",
            Draft("By the pool", Week, detail.GetProperty("draft").GetProperty("version").GetInt32())));
        var edited = await home.GetFromJsonAsync<JsonElement>(Family);
        Assert.Equal("By the pool", edited.GetProperty("carousels")[0].GetProperty("title").GetString());

        list = await Act(browser, id, "pause");
        Assert.Equal("paused", Status(list, 0));
        Assert.Empty((await home.GetFromJsonAsync<JsonElement>(Family)).GetProperty("carousels").EnumerateArray());
        Assert.Equal("live", Status(await Act(browser, id, "resume"), 0));
        var history = (await browser.GetFromJsonAsync<JsonElement>($"{Admin}/{id}")).GetProperty("history")
            .EnumerateArray().Select(h => h.GetProperty("summary").GetString()!);
        Assert.Equal(["Resumed", "Paused", "Title", "Published", "Draft created"], history);
    }

    [Fact]
    public async Task OneCarouselHasItsOwnAddressWhileItQualifies()
    {
        await using var site = Site();
        using var browser = site.Browser();
        await site.SignIn(browser, "owner@example.org");
        using var home = await Household(site);
        var id = await Create(browser, "On the water", Week);
        var thin = await Create(browser, "Just two", Week[0], Week[1]);
        Assert.Equal(HttpStatusCode.NotFound, (await home.GetAsync(Family + "/on-the-water")).StatusCode);
        await Act(browser, id, "publish");
        await Act(browser, thin, "publish");

        var row = await home.GetFromJsonAsync<JsonElement>(Family + "/on-the-water");
        Assert.Equal("On the water", row.GetProperty("title").GetString());
        Assert.Equal("2026-12-18", row.GetProperty("date").GetString());
        Assert.Equal(4, row.GetProperty("count").GetInt32());
        // The chosen order, without today's two picks.
        Assert.Equal(row.GetProperty("events").EnumerateArray().Select(e => e.GetProperty("title").GetString()!).Order(),
            row.GetProperty("events").EnumerateArray().Select(e => e.GetProperty("title").GetString()!));
        Assert.Equal(HttpStatusCode.NotFound, (await home.GetAsync(Family + "/just-two")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await home.GetAsync(Family + "/no-such-row")).StatusCode);
        await Act(browser, id, "pause");
        Assert.Equal(HttpStatusCode.NotFound, (await home.GetAsync(Family + "/on-the-water")).StatusCode);

        using var stranger = site.CreateClient(new() { BaseAddress = new Uri("https://oggio.ca") });
        Assert.Equal(HttpStatusCode.Unauthorized, (await stranger.GetAsync(Family + "/on-the-water")).StatusCode);
    }

    private static Listing[] Weekend => [.. new[] { "Friday", "Saturday", "Sunday" }.SelectMany((day, offset) =>
        Enumerable.Range(0, 4).Select(i => new Listing($"{day} {i}", Now.AddDays(offset).AddHours(2 + i),
            Now.AddDays(offset).AddHours(3 + i), $"{day} hall {i}", 43.65, -79.38,
            $"https://example.org/{day}{i}", i, 0, 120, ["Swimming"], Now.AddDays(offset))))];

    // Traces to: L2-246
    [Theory]
    [InlineData(18, "Sat,Sun", 8)]
    [InlineData(19, "Sun", 4)]
    [InlineData(20, "", 0)]
    public async Task TheWeekendRowHoldsTheComingWeekendDays(int day, string days, int count)
    {
        var clock = new DateTimeOffset(2026, 12, day, 15, 0, 0, TimeSpan.Zero);
        var listings = Weekend.Select(e => e with { VerifiedAt = clock }).ToArray();
        await using var site = Site(listings);
        site.Clock.Set(clock);
        using var browser = site.Browser();
        await site.SignIn(browser, "owner@example.org");
        using var home = await Household(site);
        var before = await home.GetFromJsonAsync<JsonElement>(Family);
        var ahead = await home.GetStringAsync("https://oggio.ca/api/forecast?days=7");
        var id = (await Read(browser.PostAsJsonAsync(Admin, new
        {
            kind = "automatic", size = "wide", title = "Coming up this weekend", note = "Ignored", rule = "thisWeekend",
            eventIds = Array.Empty<string>(), version = 0
        }))).GetProperty("id").GetString()!;
        await Act(browser, id, "publish");

        var today = await home.GetFromJsonAsync<JsonElement>(Family);
        Assert.Equal(before.GetProperty("total").GetInt32(), today.GetProperty("total").GetInt32());
        Assert.Equal(ahead, await home.GetStringAsync("https://oggio.ca/api/forecast?days=7"));
        if (count == 0)
        {
            Assert.Empty(today.GetProperty("carousels").EnumerateArray());
            Assert.Equal(HttpStatusCode.NotFound, (await home.GetAsync(Family + "/this-weekend")).StatusCode);
            return;
        }
        var row = Assert.Single(today.GetProperty("carousels").EnumerateArray());
        Assert.Equal("this-weekend", row.GetProperty("slug").GetString());
        Assert.Equal("wide", row.GetProperty("size").GetString());
        Assert.Equal("", row.GetProperty("note").GetString());
        Assert.Equal(count, row.GetProperty("count").GetInt32());
        var page = await home.GetFromJsonAsync<JsonElement>(Family + "/this-weekend");
        Assert.True(page.GetProperty("weekend").GetBoolean());
        var cards = page.GetProperty("events").EnumerateArray().ToArray();
        Assert.Equal(days, string.Join(",", cards.Select(e => e.GetProperty("start").GetDateTimeOffset())
            .OrderBy(start => start).Select(start => start.ToString("ddd", System.Globalization.CultureInfo.InvariantCulture))
            .Distinct()));
        // Free and earlier outings rank above dearer and later ones.
        Assert.EndsWith(" 0", cards[0].GetProperty("title").GetString());
    }

    // Traces to: L2-246
    [Fact]
    public async Task ADayFarOffNeedsTwoSourcesAndTheRowShowsTenOfItsEvents()
    {
        var clock = new DateTimeOffset(2026, 12, 14, 15, 0, 0, TimeSpan.Zero);
        Listing Event(string title, int days, int i, int sources) => new(title + i, clock.AddDays(days).AddHours(2),
            clock.AddDays(days).AddHours(3), "Hall " + title + i, 43.65, -79.38, $"https://example.org/{title}{i}", 0,
            0, 120, ["Swimming"], clock) { Sources = sources };
        await using var site = Site([.. Enumerable.Range(0, 3).Select(i => Event("Monday", 0, i, 1)),
            .. Enumerable.Range(0, 11).Select(i => Event("Saturday", 5, i, 2)),
            .. Enumerable.Range(0, 3).Select(i => Event("Sunday", 6, i, 1))]);
        using var browser = site.Browser();
        await site.SignIn(browser, "owner@example.org");
        // Signing in needs the fixture's own clock. The household asks on an earlier day.
        site.Clock.Set(clock);
        using var home = await Household(site);
        var id = (await Read(browser.PostAsJsonAsync(Admin, new
        {
            kind = "automatic", size = "wide", title = "Coming up this weekend", note = "", rule = "thisWeekend",
            eventIds = Array.Empty<string>(), version = 0
        }))).GetProperty("id").GetString()!;
        await Act(browser, id, "publish");

        var row = Assert.Single((await home.GetFromJsonAsync<JsonElement>(Family)).GetProperty("carousels")
            .EnumerateArray());
        Assert.Equal(11, row.GetProperty("count").GetInt32());
        Assert.Equal(10, row.GetProperty("events").GetArrayLength());
        var page = await home.GetFromJsonAsync<JsonElement>(Family + "/this-weekend");
        Assert.All(page.GetProperty("events").EnumerateArray(),
            e => Assert.StartsWith("Saturday", e.GetProperty("title").GetString()));
    }

    [Fact]
    public async Task RefusesATwentyFirstLiveRowAndAStaleList()
    {
        await using var site = Site();
        using var browser = site.Browser();
        await site.SignIn(browser, "owner@example.org");
        var ids = new List<string>();
        for (var i = 0; i < 21; i++) ids.Add(await Create(browser, "Row " + i));
        foreach (var id in ids.Take(20)) await Act(browser, id, "publish");
        var refused = await browser.PostAsJsonAsync($"{Admin}/{ids[20]}/publish",
            new { version = Version(await List(browser)) });
        Assert.Equal(HttpStatusCode.Conflict, refused.StatusCode);
        Assert.Contains("20 carousels are live. Pause one first.", await refused.Content.ReadAsStringAsync());

        var stale = Version(await List(browser));
        await Act(browser, ids[0], "pause");
        var late = await browser.PostAsJsonAsync($"{Admin}/{ids[1]}/pause", new { version = stale });
        Assert.Equal(HttpStatusCode.Conflict, late.StatusCode);
        Assert.Equal("live", Status(await List(browser), 1));
    }

    [Fact]
    public async Task ReordersAtOnceAndRestoresADeletedRowForOneMinute()
    {
        await using var site = Site();
        using var browser = site.Browser();
        await site.SignIn(browser, "owner@example.org");
        var first = await Create(browser, "First", Week);
        var second = await Create(browser, "Second", Week);
        var third = await Create(browser, "Third");

        var list = await List(browser);
        list = await Read(browser.PutAsJsonAsync(Admin + "/order",
            new { ids = new[] { second, first, third }, version = Version(list) }));
        Assert.Equal(["Second", "First", "Third"], Titles(list));
        Assert.Equal(HttpStatusCode.BadRequest, (await browser.PutAsJsonAsync(Admin + "/order",
            new { ids = new[] { second }, version = Version(list) })).StatusCode);

        list = await Read(browser.DeleteAsync($"{Admin}/{first}?version={Version(list)}"));
        Assert.Equal(["Second", "Third"], Titles(list));
        Assert.Equal(HttpStatusCode.NotFound, (await browser.GetAsync($"{Admin}/{first}")).StatusCode);
        list = await Read(browser.PostAsync($"{Admin}/{first}/restore", null));
        Assert.Equal(["Second", "First", "Third"], Titles(list));
        // The chosen events stayed with it, and the events themselves were never touched.
        Assert.Equal(6, list.GetProperty("rows")[1].GetProperty("eventCount").GetInt32());

        await Read(browser.DeleteAsync($"{Admin}/{third}?version={Version(list)}"));
        site.Clock.Advance(TimeSpan.FromSeconds(61));
        var late = await browser.PostAsync($"{Admin}/{third}/restore", null);
        Assert.Equal(HttpStatusCode.Gone, late.StatusCode);
        Assert.Contains("can no longer be restored", await late.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task DatesAndTheHouseholdsOwnRulesKeepRowsOff()
    {
        await using var site = Site();
        using var browser = site.Browser();
        await site.SignIn(browser, "owner@example.org");
        using var home = await Household(site);
        var version = 0;
        string? id = null;
        async Task<int> Shown(string? from, string? until)
        {
            var draft = new
            {
                kind = "editorial", size = "wide", title = "Dated", note = "Soon",
                eventIds = Week.Select(Verification.EventId), showFrom = from, showUntil = until, version
            };
            var saved = await Read(id == null ? browser.PostAsJsonAsync(Admin, draft)
                : browser.PutAsJsonAsync($"{Admin}/{id}", draft));
            version = saved.GetProperty("draft").GetProperty("version").GetInt32();
            if (id == null) await Act(browser, id = saved.GetProperty("id").GetString()!, "publish");
            return (await home.GetFromJsonAsync<JsonElement>(Family)).GetProperty("carousels").GetArrayLength();
        }
        Assert.Equal(0, await Shown("2026-12-19", null));
        Assert.Equal(0, await Shown(null, "2026-12-17"));
        Assert.Equal(1, await Shown("2026-12-18", "2026-12-18"));

        using var stranger = site.CreateClient(new() { BaseAddress = new Uri("https://oggio.ca") });
        Assert.Equal(HttpStatusCode.Unauthorized, (await stranger.GetAsync(Family)).StatusCode);
    }

    [Fact]
    public async Task PreviewsUseFirstSeenTimesAndLiveScores()
    {
        var fresh = Week[0] with { Title = "Brand new", FirstSeen = Now.AddHours(-1) };
        var old = Week[1] with { Title = "Old news", FirstSeen = Now.AddDays(-3) };
        await using var site = Site(fresh, old, Week[2]);
        using var browser = site.Browser();
        await site.SignIn(browser, "owner@example.org");
        var preview = await Read(browser.PostAsJsonAsync(Admin + "/preview", new
        {
            kind = "automatic", size = "standard", title = "New", note = "", rule = "newOnOggio", version = 0
        }));
        Assert.Equal(["Brand new"], preview.GetProperty("events").EnumerateArray()
            .Select(e => e.GetProperty("title").GetString()!));

        await using var scope = site.Services.CreateAsyncScope();
        var scores = scope.ServiceProvider.GetRequiredService<Infrastructure.Scores.ScoreStore>();
        await scores.Save(Verification.EventId(old), Infrastructure.Scores.ScoreState.First(new(90, [], [.. Enumerable
            .Range(0, 5).Select(_ => new Infrastructure.Scores.Factor(90, "Loved."))], "m", "p", Now)), default);
        preview = await Read(browser.PostAsJsonAsync(Admin + "/preview", new
        {
            kind = "automatic", size = "standard", title = "Loved", note = "", rule = "familyFavourites", version = 0
        }));
        var favourite = Assert.Single(preview.GetProperty("events").EnumerateArray());
        Assert.Equal(90, favourite.GetProperty("score").GetInt32());
    }
}
