// Acceptance Test
// Traces to: L2-005, L2-007, L2-011, L2-014, L2-015, L2-016, L2-017, L2-018, L2-019, L2-021, L2-046, L2-064, L2-065
// Description: Resume missing groups, keep today's selection during Household edits and rerank after setup.
using System.Net;
using System.Net.Http.Json;
using Oggio.Application.Commitments;
using Oggio.Domain;

namespace Oggio.Tests;

public class ChangeAnswerTests
{
    private static async Task<HttpClient> Open(FamilyHost host)
    {
        var browser = host.Browser();
        (await browser.PostAsync("/api/household", null)).EnsureSuccessStatusCode();
        // A household saved before the combined home question and travel slider.
        host.Store.Families[host.Store.Families.Keys.Single()] = new(new()
        {
            ["name"] = ["Maya"], ["partner"] = ["On my own"], ["kids"] = ["No"],
            ["faith"] = ["Catholic"], ["location"] = ["45.42", "-75.7", "America/Toronto"],
            ["cars"] = ["One"], ["drive"] = ["90+ minutes"], ["commitments"] = []
        }, new(45.42, -75.7, "America/Toronto"));
        return browser;
    }

    private static async Task<Journey> Edit(HttpClient browser, string key, object body)
    {
        using var save = await browser.PutAsJsonAsync($"/api/steps/{key}?returnToHousehold=true", body);
        return await save.ReadSaved(browser);
    }

    // Replaying setup recomputes the next ranking. A Household edit preserves today's selection.
    private static async Task Revisit(HttpClient browser, string key, object answer)
    {
        var answers = new Dictionary<string, object>
        {
            ["location"] = new { place = "Ottawa" }, ["driving"] = new { cars = 1, minutes = 30 },
            ["commitments"] = new { }, [key] = answer
        };
        string? next = key;
        while (next != null)
        {
            using var saved = await browser.PutAsJsonAsync("/api/steps/" + next, answers[next]);
            next = (await saved.ReadSaved(browser)).Next;
        }
    }

    private static object Person(string name, int age, params string[] interests) => new { name, age, interests };
    private static object Children(params object[] children) => new { children };
    private static object About(string home, string name = "Maya") => new { name, home };

    [Fact]
    public async Task UpdatesAndRemovesFaithWithoutReplayingLaterQuestions()
    {
        await using var host = new FamilyHost();
        using var browser = await Open(host);
        var changed = await Edit(browser, "faith", new { faith = "Hindu" });
        Assert.Null(changed.Next);
        Assert.Equal("Hindu", Assert.Single(changed.Steps.Single(s => s.Key == "faith").Values!));
        Assert.Equal("Ottawa", changed.PlaceName);
        Assert.Equal(120, changed.TravelLimit);

        foreach (var invalid in new object[] { new { faith = "Other" }, new { faith = new[] { "Hindu", "Buddhist" } } })
        {
            var rejected = await browser.PutAsJsonAsync("/api/steps/faith?returnToHousehold=true", invalid);
            Assert.Equal(HttpStatusCode.BadRequest, rejected.StatusCode);
            Assert.Equal("Hindu", host.Store.Families.Values.Single().Answer("faith"));
        }

        Assert.Null((await Edit(browser, "faith", new { faith = (string?)null })).Next);
        var reloaded = await browser.GetFromJsonAsync<Journey>("/api/household");
        Assert.Empty(reloaded!.Steps.Single(s => s.Key == "faith").Values!);
        Assert.Null(reloaded.Next);
        var ordinary = await browser.PutAsJsonAsync("/api/steps/faith", new { faith = "Christian" });
        Assert.Equal("location", (await ordinary.ReadSaved(browser)).Next);
        var bypass = await browser.PutAsJsonAsync("/api/steps/faith?returnToHousehold=true", new { faith = (string?)null });
        Assert.Equal(HttpStatusCode.BadRequest, bypass.StatusCode);
    }

    [Fact]
    public async Task ReadsOldPartnerAndChildFlagsWithoutLosingDetailsOnTheFirstEdit()
    {
        await using var host = new FamilyHost();
        using var browser = await Open(host);
        var original = host.Store.Families.Values.Single().Answers;
        original["partner"] = ["With a partner"];
        original["partner-name"] = ["Luca"];
        original["partner-age"] = ["38"];
        original["partner-interests"] = ["Music"];
        original["kids"] = ["Yes"];
        original["child1-name"] = ["Leo"];
        original["child1-age"] = ["8"];
        original["child1-interests"] = ["Swimming"];
        original["child1-more"] = ["No"];

        var opened = (await browser.GetFromJsonAsync<Journey>("/api/household"))!;
        Assert.Null(opened.Next);
        Assert.Equal(["Me, a partner and kids"], opened.Steps.Single(s => s.Key == "home").Values!);
        Assert.DoesNotContain("home", original.Keys);
        Assert.Null((await Edit(browser, "children", Children(Person("Leo", 9, "Swimming")))).Next);
        var saved = host.Store.Families.Values.Single();
        Assert.Equal("Me, a partner and kids", saved.Answer("home"));
        Assert.DoesNotContain("partner", saved.Answers.Keys);
        Assert.DoesNotContain("kids", saved.Answers.Keys);
        Assert.Equal("9", saved.Answer("child1-age"));
        foreach (var key in original.Keys.Except(["partner", "kids", "child1-age"]))
            Assert.Equal(original[key], saved.Answers[key]);
    }

    [Fact]
    public async Task AddingChildrenResumesOnlyMissingAnswersAndChangesEligibility()
    {
        var now = DateTimeOffset.Parse("2026-07-11T12:00:00Z");
        var workshop = new Listing("Music", now.AddHours(3), now.AddHours(4), "Park", 45.42, -75.7,
            "https://example.org/music", 0, 8, 12, ["Live music"], now);
        await using var host = new FamilyHost(new FakeListings(workshop, workshop with { Start = workshop.Start.AddDays(1), End = workshop.End.AddDays(1) }));
        using var browser = await Open(host);
        var original = await browser.GetFromJsonAsync<Journey>("/api/household");
        Assert.Equal("Just me", Assert.Single(original!.Steps.Single(s => s.Key == "home").Values!));
        Assert.Single((await browser.GetFromJsonAsync<OutingDay>("/api/today"))!.Picks);

        Assert.Equal("children", (await Edit(browser, "about", About("kids"))).Next);
        var resumed = await browser.GetFromJsonAsync<Journey>("/api/household");
        Assert.True(resumed!.ReturnToHousehold);
        Assert.Equal("children", resumed.Next);
        foreach (var url in new[] { "/api/today", "/api/forecast?days=7" })
            Assert.Equal(HttpStatusCode.BadRequest, (await browser.GetAsync(url)).StatusCode);
        foreach (var (key, answer) in new[] { ("children", Children(Person("Ada", 18))), ("children", Children()), ("about", About("maybe")) })
        {
            var rejected = await browser.PutAsJsonAsync($"/api/steps/{key}?returnToHousehold=true", answer);
            Assert.Equal(HttpStatusCode.BadRequest, rejected.StatusCode);
        }
        Assert.Equal(HttpStatusCode.BadRequest, (await browser.GetAsync("/api/today")).StatusCode);
        var complete = await Edit(browser, "children", Children(Person("Ada", 5, "Live music")));
        Assert.Null(complete.Next);
        Assert.False(complete.ReturnToHousehold);
        Assert.Equal("Ottawa", complete.PlaceName);
        Assert.Single((await browser.GetFromJsonAsync<OutingDay>("/api/today"))!.Picks);
        Assert.Empty((await browser.GetFromJsonAsync<OutingDay[]>("/api/forecast?days=7"))![1].Picks);
        Assert.Null((await Edit(browser, "children", Children(Person("Ada", 8, "Live music")))).Next);
        var pick = Assert.Single((await browser.GetFromJsonAsync<OutingDay[]>("/api/forecast?days=7"))![1].Picks);
        Assert.Contains("Ada loves live music", pick.Reason);
    }

    [Fact]
    public async Task RetainsApplicablePeopleAndPrunesEveryoneWhoLeft()
    {
        await using var host = new FamilyHost();
        using var browser = await Open(host);
        Assert.Equal("partner", (await Edit(browser, "about", About("family"))).Next);
        var children = await Edit(browser, "partner", Person("Luca", 38, "Live music", "Cooking", "Cycling"));
        Assert.Equal("children", children.Next);
        Assert.Equal(["Live music", "Cooking", "Cycling"], children.Steps.Single(s => s.Key == "partner-interests").Values!);
        var leo = Person("Leo", 8, "Swimming");
        Assert.Null((await Edit(browser, "children", Children(leo, Person("Ada", 4)))).Next);
        Assert.Null((await Edit(browser, "children", Children(leo))).Next);
        Assert.Null((await Edit(browser, "about", About("kids"))).Next);
        var family = host.Store.Families.Values.Single();
        Assert.DoesNotContain(family.Answers.Keys, k => k.StartsWith("partner") || k.StartsWith("child2"));
        Assert.Equal("Leo", family.Answer("child1-name"));
        Assert.Equal("Catholic", family.Answer("faith"));
        Assert.Equal("partner", (await Edit(browser, "about", About("family"))).Next);
    }

    [Fact]
    public async Task APlanSurvivesRenamingAndRemovingItsAttendeeWithoutLeakingOldNames()
    {
        await using var host = new FamilyHost();
        using var browser = await Open(host);
        await Revisit(browser, "location", new { place = "Toronto" });
        await Edit(browser, "about", About("partner"));
        await Edit(browser, "partner", Person("Luca", 38, "Swimming"));
        var created = await browser.PostAsJsonAsync("/api/commitments",
            new PlanInput("Choir", "Saturday", "09:00", "10:00", "Luca"));
        var plan = (await created.EnsureSuccessStatusCode().Content.ReadFromJsonAsync<Commitment>())!;

        Assert.Null((await Edit(browser, "partner", Person("Lou", 38, "Swimming"))).Next);
        var renamed = (await browser.GetFromJsonAsync<OutingDay>("/api/today"))!;
        Assert.Equal("Lou’s Choir", renamed.PlanLabel);
        Assert.Contains("Lou loves swimming", Assert.Single(renamed.Picks).Reason);
        Assert.Contains("after Lou's Choir.", renamed.Picks[0].Reason);

        Assert.Null((await Edit(browser, "about", About("solo"))).Next);
        var solo = (await browser.GetFromJsonAsync<OutingDay>("/api/today"))!;
        Assert.Equal("Choir", solo.PlanLabel);
        Assert.DoesNotContain("Lou", Assert.Single(solo.Picks).Reason);
        Assert.DoesNotContain("loves swimming", solo.Picks[0].Reason);
        Assert.Contains("after Choir.", solo.Picks[0].Reason);
        var plans = await browser.GetFromJsonAsync<Commitment[]>("/api/commitments");
        Assert.Equal(plan with { Who = "Everyone" }, Assert.Single(plans!));
    }

    [Fact]
    public async Task KeepsTheAttendeeWhenSomeoneElseStillHasThatName()
    {
        await using var host = new FamilyHost();
        using var browser = await Open(host);
        await Edit(browser, "about", About("partner"));
        await Edit(browser, "partner", Person("Maya", 38, "Live music"));
        var created = await browser.PostAsJsonAsync("/api/commitments",
            new PlanInput("Choir", "Saturday", "09:00", "10:00", "Maya"));
        created.EnsureSuccessStatusCode();
        await Edit(browser, "about", About("solo"));
        Assert.Equal("Maya", Assert.Single(host.Store.Families.Values.Single().Plans).Who);
        await Edit(browser, "about", About("solo", "Lily"));
        Assert.Equal("Lily", Assert.Single(host.Store.Families.Values.Single().Plans).Who);
    }

    [Fact]
    public async Task RepeatsInOrderThroughTenChildrenAndStops()
    {
        await using var host = new FamilyHost();
        using var browser = await Open(host);
        var state = await Edit(browser, "about", About("kids"));
        Assert.Equal("children", state.Next);
        var children = Enumerable.Range(1, 10).Select(i => Person("Ada" + i, i, "Live music")).ToArray();
        state = await Edit(browser, "children", Children(children));
        Assert.Null(state.Next);
        for (var i = 1; i <= 10; i++)
        {
            Assert.Equal("Ada" + i, state.Steps.Single(s => s.Key == $"child{i}-name").Values!.Single());
            Assert.Equal(i == 10 ? "No" : "Yes", state.Steps.Single(s => s.Key == $"child{i}-more").Values!.Single());
        }
        Assert.Equal(["No"], state.Steps.Single(s => s.Key == "child10-more").Options!);
        var rejected = await browser.PutAsJsonAsync("/api/steps/children?returnToHousehold=true",
            Children([.. children, Person("Extra", 0)]));
        Assert.Equal(HttpStatusCode.BadRequest, rejected.StatusCode);
        Assert.Equal("Ada10", host.Store.Families.Values.Single().Answer("child10-name"));
    }

    [Fact]
    public async Task ChangingAndThenSkippingFaithReranksTheNextRequest()
    {
        var now = DateTimeOffset.Parse("2026-07-11T12:00:00Z");
        var morning = new Listing("Arts and crafts", now.AddHours(3), now.AddHours(4), "Park", 45.42, -75.7,
            "https://example.org/art", 0, 0, 99, [], now);
        var afternoon = morning with { Title = "Vesak festival", Start = now.AddHours(5), End = now.AddHours(6) };
        await using var host = new FamilyHost(new FakeListings(morning, afternoon));
        using var browser = await Open(host);
        await CheckOrder(morning, afternoon);
        await Revisit(browser, "faith", new { faith = "Buddhist" });
        await CheckOrder(afternoon, morning);
        await Revisit(browser, "faith", new { faith = (string?)null });
        await CheckOrder(morning, afternoon);
        await Revisit(browser, "faith", new { faith = "Jewish" });
        await CheckOrder(afternoon, morning);
        foreach (var neutral in new[] { "Something else", "No faith" })
        {
            await Revisit(browser, "faith", new { faith = neutral });
            await CheckOrder(morning, afternoon);
        }

        async Task CheckOrder(Listing first, Listing second)
        {
            var today = await browser.GetFromJsonAsync<OutingDay>("/api/today");
            var week = await browser.GetFromJsonAsync<OutingDay[]>("/api/forecast?days=7");
            foreach (var day in new[] { today!, week![0] })
                Assert.Equal([first.Title, second.Title], day.Picks.Select(p => p.Title));
        }
    }

    [Fact]
    public async Task KeepsTheCoarsePointUntilAValidMoveAndUsesTheNewAreaInTheForecast()
    {
        await using var host = new FamilyHost();
        using var browser = await Open(host);
        var ottawa = new[] { "45.42", "-75.7", "America/Toronto" };
        var unchanged = await Edit(browser, "location", new { point = ottawa });
        Assert.Equal("Ottawa", unchanged.PlaceName);
        Assert.Null(unchanged.Next);
        var rejected = await browser.PutAsJsonAsync("/api/steps/location?returnToHousehold=true", new { place = "Springfield" });
        Assert.Equal(HttpStatusCode.BadRequest, rejected.StatusCode);
        Assert.Equal(ottawa, host.Store.Families.Values.Single().Answers["location"]);
        Assert.Empty((await browser.GetFromJsonAsync<OutingDay>("/api/today"))!.Picks);

        var moved = await Edit(browser, "location", new { place = "M5V 3L9" });
        Assert.Null(moved.Next);
        Assert.Equal("Toronto", moved.PlaceName);
        var stored = host.Store.Families.Values.Single();
        Assert.Equal(["43.65", "-79.38", "America/Toronto"], stored.Answers["location"]);
        Assert.Equal(stored.Answers["location"], stored.Home!.Coordinates());
        Assert.Empty((await browser.GetFromJsonAsync<OutingDay>("/api/today"))!.Picks);
        Assert.Equal("Swimming", Assert.Single((await browser.GetFromJsonAsync<OutingDay[]>("/api/forecast?days=30"))![7].Picks).Title);
    }

    [Fact]
    public async Task AppliesTheSavedTravelLimitToTheNextPick()
    {
        var now = DateTimeOffset.Parse("2026-07-11T12:00:00Z");
        var eventAt25Minutes = new Listing("Music", now.AddHours(3), now.AddHours(4), "Park", 45.507, -75.7,
            "https://example.org/music", 0, 8, 12, ["Live music"], now);
        await using var host = new FamilyHost(new FakeListings(eventAt25Minutes));
        using var browser = await Open(host);

        await Revisit(browser, "driving", new { cars = 1, minutes = 25 });
        var today = await browser.GetFromJsonAsync<OutingDay>("/api/today");
        Assert.Equal(25, Assert.Single(today!.Picks).Minutes);

        await Revisit(browser, "driving", new { cars = 0, minutes = 25 });
        var walking = await browser.GetFromJsonAsync<OutingDay>("/api/today");
        Assert.Equal("walk", walking!.TravelMode);
        Assert.Equal(25, walking.TravelLimit);
        Assert.Empty(walking.Picks);
        await Revisit(browser, "driving", new { cars = 2, minutes = 25 });
        Assert.Single((await browser.GetFromJsonAsync<OutingDay>("/api/today"))!.Picks);

        await Revisit(browser, "driving", new { cars = 2, minutes = 20 });
        Assert.Empty((await browser.GetFromJsonAsync<OutingDay>("/api/today"))!.Picks);
        Assert.Empty((await browser.GetFromJsonAsync<OutingDay[]>("/api/forecast?days=7"))![0].Picks);
        Assert.DoesNotContain("drive", host.Store.Families.Values.Single().Answers.Keys);
    }
}
