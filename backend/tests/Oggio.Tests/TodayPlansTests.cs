// Acceptance Test
// Traces to: L2-044, L2-241
// Description: Add a pick to today's plans, work Today around it, refuse a clash and leave Ahead and search unchanged.
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Oggio.Domain;

namespace Oggio.Tests;

public class TodayPlansTests
{
    // 08:00 on Saturday 11 July in Ottawa.
    private static readonly DateTimeOffset Now = DateTimeOffset.Parse("2026-07-11T12:00:00Z");
    private static readonly Listing Swim = Outing("Swim", 3, 4) with { Interests = ["Music"] };
    private static readonly Listing Crafts = Outing("Crafts", 3.5, 4.5);
    private static readonly Listing Storytime = Outing("Storytime", 7, 8);
    private const string Url = "/api/today/plans";

    private static Listing Outing(string title, double from, double until) =>
        new(title, Now.AddHours(from), Now.AddHours(until), "Library", 45.42, -75.7,
            "https://example.org/" + title, 0, 0, 12, [], Now);

    private static async Task<HttpClient> Open(FamilyHost host)
    {
        var browser = host.Browser();
        (await browser.PostAsync("/api/household", null)).EnsureSuccessStatusCode();
        host.Store.Families[host.Store.Families.Keys.Single()] = new(new()
        {
            ["name"] = ["Maya"], ["partner"] = ["On my own"], ["kids"] = ["Yes"],
            ["child1-name"] = ["Ada"], ["child1-age"] = ["5"], ["child1-interests"] = ["Music"],
            ["child1-more"] = ["No"], ["faith"] = [], ["location"] = ["45.42", "-75.7", "America/Toronto"],
            ["cars"] = ["One"], ["travel"] = ["30"], ["commitments"] = []
        }, new(45.42, -75.7, "America/Toronto"));
        return browser;
    }

    private static async Task<JsonElement[]> Picks(HttpClient browser) =>
        [.. (await browser.GetFromJsonAsync<JsonElement>("/api/today")).GetProperty("picks").EnumerateArray()];

    private static string Title(JsonElement pick) => pick.GetProperty("title").GetString()!;
    private static string Id(JsonElement pick) => pick.GetProperty("id").GetString()!;
    private static Task<HttpResponseMessage> Add(HttpClient browser, string eventId) =>
        browser.PostAsJsonAsync(Url, new { eventId });
    private static Household Stored(FamilyHost host) => host.Store.Families.Values.Single();

    [Fact]
    public async Task AddsAPickOnceAndWorksTodayAroundIt()
    {
        await using var host = new FamilyHost(new FakeListings(Swim, Crafts, Storytime));
        using var browser = await Open(host);

        var before = await Picks(browser);
        Assert.Equal(["Swim", "Crafts"], before.Select(Title));
        Assert.All(before, pick =>
        {
            Assert.InRange(Id(pick).Length, 1, 80);
            Assert.Equal(JsonValueKind.Null, pick.GetProperty("todayPlanId").ValueKind);
            Assert.False(pick.GetProperty("inTodaysPlans").GetBoolean());
        });

        var created = await Add(browser, Id(before[0]));
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var plan = await created.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("Swim", plan.GetProperty("title").GetString());
        Assert.Equal("Library", plan.GetProperty("venue").GetString());
        Assert.Equal("2026-07-11", plan.GetProperty("date").GetString());
        Assert.Equal(Swim.Start, plan.GetProperty("start").GetDateTimeOffset());
        Assert.Equal(Swim.End, plan.GetProperty("end").GetDateTimeOffset());
        Assert.Equal(Id(before[0]), plan.GetProperty("eventId").GetString());
        var planId = plan.GetProperty("id").GetGuid();

        var repeated = await Add(browser, Id(before[0]));
        Assert.Equal(HttpStatusCode.OK, repeated.StatusCode);
        Assert.Equal(planId, (await repeated.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid());
        Assert.Equal(Swim.Url, Assert.Single(Stored(host).TodayPlans).Url);

        // Crafts runs into the swim, so the next qualifying outing takes its place.
        var after = await Picks(browser);
        Assert.Equal(["Swim", "Storytime"], after.Select(Title));
        Assert.True(after[0].GetProperty("inTodaysPlans").GetBoolean());
        Assert.Equal(planId, after[0].GetProperty("todayPlanId").GetGuid());
        Assert.False(after[1].GetProperty("inTodaysPlans").GetBoolean());

        // Ahead and its search do not use a plan added for today.
        var week = await browser.GetFromJsonAsync<JsonElement[]>("/api/forecast?days=7");
        Assert.Equal(["Swim", "Crafts"], week![0].GetProperty("picks").EnumerateArray().Select(Title));
        var search = await browser.GetFromJsonAsync<JsonElement>("/api/discovery?days=7");
        Assert.Contains("Crafts", search.GetProperty("events").EnumerateArray().Select(Title));
    }

    [Fact]
    public async Task RefusesAnOutingThatClashesWithAPlanAddedAfterThePicksWereChosen()
    {
        await using var host = new FamilyHost(new FakeListings(Swim, Crafts, Storytime));
        using var browser = await Open(host);
        var picks = await Picks(browser);
        (await Add(browser, Id(picks[0]))).EnsureSuccessStatusCode();

        var refused = await Add(browser, Id(picks[1]));
        Assert.Equal(HttpStatusCode.Conflict, refused.StatusCode);
        var clash = (await refused.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("clashesWith");
        Assert.Equal("Swim", clash.GetProperty("title").GetString());
        Assert.Equal(Swim.Start, clash.GetProperty("start").GetDateTimeOffset());
        Assert.Equal(Swim.End, clash.GetProperty("end").GetDateTimeOffset());
        Assert.Single(Stored(host).TodayPlans);
    }

    [Fact]
    public async Task AnswersUnknownStartedAndMalformedRequestsWithoutStoringAnything()
    {
        await using var host = new FamilyHost(new FakeListings(Swim, Crafts, Storytime));
        using var browser = await Open(host);
        var swim = Id((await Picks(browser))[0]);

        Assert.Equal(HttpStatusCode.NotFound, (await Add(browser, new string('0', 64))).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await Add(browser, "")).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await Add(browser, new string('a', 81))).StatusCode);
        using (var stranger = host.Browser())
            Assert.Equal(HttpStatusCode.Unauthorized, (await Add(stranger, swim)).StatusCode);

        // By 11:00 the family can no longer reach the swim, so it is no longer a pick.
        ((Clock)host.Services.GetRequiredService<TimeProvider>()).Advance(TimeSpan.FromHours(3));
        Assert.Equal(HttpStatusCode.Gone, (await Add(browser, swim)).StatusCode);
        Assert.Empty(Stored(host).TodayPlans);
    }

    [Fact]
    public async Task AnOutingWithNoListedEndReservesAnHour()
    {
        var open = Swim with { End = Swim.Start.AddHours(6), UnknownEnd = true };
        await using var host = new FamilyHost(new FakeListings(open));
        using var browser = await Open(host);
        (await Add(browser, Id((await Picks(browser))[0]))).EnsureSuccessStatusCode();
        Assert.Equal(open.Start.AddHours(1), Assert.Single(Stored(host).TodayPlans).End);
    }

    [Fact]
    public async Task RemovingAPlanTwiceSucceedsAndFreesTheTime()
    {
        await using var host = new FamilyHost(new FakeListings(Swim, Crafts, Storytime));
        using var browser = await Open(host);
        var added = await Add(browser, Id((await Picks(browser))[0]));
        var item = $"{Url}/{(await added.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid()}";

        Assert.Equal(HttpStatusCode.NoContent, (await browser.DeleteAsync(item)).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await browser.DeleteAsync(item)).StatusCode);
        Assert.Empty(Stored(host).TodayPlans);
        var picks = await Picks(browser);
        Assert.Equal(["Swim", "Crafts"], picks.Select(Title));
        Assert.False(picks[0].GetProperty("inTodaysPlans").GetBoolean());
    }

    [Fact]
    public async Task ListsOnlyTodaysPlansInStartOrderForTheirOwnHousehold()
    {
        await using var host = new FamilyHost(new FakeListings(Swim, Crafts, Storytime));
        using var browser = await Open(host);
        Assert.Empty((await browser.GetFromJsonAsync<JsonElement[]>(Url))!);
        var picks = await Picks(browser);
        var key = host.Store.Families.Keys.Single();
        var yesterday = new TodayPlan(Guid.NewGuid(), "Yesterday", "Park", new(2026, 7, 10),
            Now.AddHours(-20), Now.AddHours(-19), "yesterday", "https://example.org/yesterday", 5);
        var later = new TodayPlan(Guid.NewGuid(), "Later", "Park", new(2026, 7, 11),
            Now.AddHours(10), Now.AddHours(11), "later", "https://example.org/later", 5);
        host.Store.Families[key] = Stored(host) with { TodayPlans = [yesterday, later] };
        (await Add(browser, Id(picks[0]))).EnsureSuccessStatusCode();

        var listed = (await browser.GetFromJsonAsync<JsonElement[]>(Url))!;
        Assert.Equal(["Swim", "Later"], listed.Select(Title));
        Assert.Equal("Library", listed[0].GetProperty("venue").GetString());
        Assert.Equal(Id(picks[0]), listed[0].GetProperty("eventId").GetString());
        Assert.Equal("2026-07-11", listed[0].GetProperty("date").GetString());
        Assert.Equal(Swim.Start, listed[0].GetProperty("start").GetDateTimeOffset());
        Assert.False(listed[0].TryGetProperty("url", out _));
        // The weekly list and its limit never include a plan made for today.
        Assert.Empty((await browser.GetFromJsonAsync<JsonElement[]>("/api/commitments"))!);

        using var stranger = host.Browser();
        Assert.Equal(HttpStatusCode.Unauthorized, (await stranger.GetAsync(Url)).StatusCode);
        (await stranger.PostAsync("/api/household", null)).EnsureSuccessStatusCode();
        Assert.Empty((await stranger.GetFromJsonAsync<JsonElement[]>(Url))!);

        ((Clock)host.Services.GetRequiredService<TimeProvider>()).Advance(TimeSpan.FromHours(16));
        Assert.Empty((await browser.GetFromJsonAsync<JsonElement[]>(Url))!);
    }

    [Fact]
    public async Task KeepsAtMostFivePlansAndDropsYesterdaysAtLocalMidnight()
    {
        var sunday = Outing("Sunday swim", 27, 28) with { VerifiedAt = Now.AddHours(20) };
        await using var host = new FamilyHost(new FakeListings(Swim, sunday));
        using var browser = await Open(host);
        var key = host.Store.Families.Keys.Single();
        TodayPlan Earlier(int index) => new(Guid.NewGuid(), "Earlier " + index, "Park", new(2026, 7, 11),
            Now.AddHours(8 + index), Now.AddHours(8.5 + index), "earlier-" + index, "https://example.org/earlier", 5);
        host.Store.Families[key] = Stored(host) with { TodayPlans = [.. Enumerable.Range(0, 5).Select(Earlier)] };

        var sixth = await Add(browser, Id((await Picks(browser))[0]));
        Assert.Equal(HttpStatusCode.BadRequest, sixth.StatusCode);
        Assert.Equal("You can add up to 5 outings to today’s plans.",
            (await sixth.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("detail").GetString());

        // On Sunday morning yesterday's plans neither count nor block, and the next save drops them.
        ((Clock)host.Services.GetRequiredService<TimeProvider>()).Advance(TimeSpan.FromHours(22));
        var picks = await Picks(browser);
        Assert.Equal("Sunday swim", Title(Assert.Single(picks)));
        Assert.Equal(HttpStatusCode.Created, (await Add(browser, Id(picks[0]))).StatusCode);
        Assert.Equal("Sunday swim", Assert.Single(Stored(host).TodayPlans).Title);
    }
}
