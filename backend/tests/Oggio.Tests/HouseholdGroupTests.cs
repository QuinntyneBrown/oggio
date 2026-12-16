// Acceptance Test
// Traces to: L2-007, L2-011, L2-012, L2-013, L2-014, L2-015, L2-016, L2-018, L2-021, L2-023, L2-044, L2-064, L2-065, L2-224, L2-230, L2-243
// Description: Edit a household atomically, resume missing groups and keep today's choices until local midnight.
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Oggio.Application.Households;
using Oggio.Application.Outings;
using Oggio.Domain;
using Oggio.Infrastructure;

namespace Oggio.Tests;

public class HouseholdGroupTests
{
    private record Person(string Name, int Age, params string[] Interests);
    private static readonly Person Leo = new("Leo", 8, "Swimming");
    private static readonly Person Ada = new("Ada", 0);
    private static readonly Person Luca = new("Luca", 38, "Cooking");
    private static string Path(string key) => $"/api/steps/{key}?returnToHousehold=true";
    private static Household Stored(FamilyHost host) => Assert.Single(host.Store.Families).Value;

    private static async Task<HttpClient> Open(FamilyHost host)
    {
        var browser = host.Browser();
        (await browser.PostAsync("/api/household", null)).EnsureSuccessStatusCode();
        var id = Assert.Single(host.Store.Families).Key;
        host.Store.Families[id] = new(new()
        {
            ["name"] = ["Maya"], ["partner"] = ["On my own"], ["kids"] = ["No"],
            ["faith"] = ["Catholic"], ["location"] = ["45.42", "-75.7", "America/Toronto"],
            ["cars"] = ["One"], ["drive"] = ["90+ minutes"], ["commitments"] = []
        }, new(45.42, -75.7, "America/Toronto"));
        return browser;
    }

    private static async Task<Journey> Edit(HttpClient browser, string key, object answer)
    {
        using var response = await browser.PutAsJsonAsync(Path(key), answer);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.True(response.Headers.CacheControl?.NoStore);
        return await response.ReadSaved(browser);
    }

    [Fact]
    public async Task AddingBothGroupsResumesInOrderWithEveryApplicableFieldAndKeepsTheOtherAnswers()
    {
        await using var host = new FamilyHost();
        using var browser = await Open(host);
        var changed = await Edit(browser, "about", new { name = " Mia ", home = "family" });
        Assert.Equal("partner", changed.Next);
        Assert.True(changed.ReturnToHousehold);
        Assert.Equal("Mia", Stored(host).Answer("name"));
        Assert.Equal("Ottawa", changed.PlaceName);
        Assert.Equal(120, changed.TravelLimit);
        Assert.Equal(15, changed.Steps.Single(s => s.Key == "partner-interests").Options!.Length);
        Assert.Null(changed.Steps.Single(s => s.Key == "child1-name").Values);
        Assert.Equal(["Catholic"], changed.Steps.Single(s => s.Key == "faith").Values!);
        Assert.Equal("partner", (await browser.GetFromJsonAsync<Journey>("/api/household"))!.Next);
        Assert.Equal(HttpStatusCode.BadRequest, (await browser.GetAsync("/api/today")).StatusCode);
        Assert.Equal("children", (await Edit(browser, "partner", Luca)).Next);
        var resumed = await browser.GetFromJsonAsync<Journey>("/api/household");
        Assert.Equal("children", resumed!.Next);
        Assert.True(resumed.ReturnToHousehold);
        Assert.Equal(["Luca"], resumed.Steps.Single(s => s.Key == "partner-name").Values!);
        var finished = await Edit(browser, "children", new { children = new[] { Leo, Ada } });
        Assert.Null(finished.Next);
        Assert.False(finished.ReturnToHousehold);
        Assert.Empty(finished.Steps.Single(s => s.Key == "child2-interests").Values!);
        Assert.Equal("0", Stored(host).Answer("child2-age"));
        Assert.Equal("Yes", Stored(host).Answer("child1-more"));
        Assert.Equal("No", Stored(host).Answer("child2-more"));
        Assert.Null((await browser.GetFromJsonAsync<Journey>("/api/household"))!.Next);
        Assert.Equal(120, (await Edit(browser, "driving", new { cars = 0, minutes = 120 })).TravelLimit);
        var solo = await Edit(browser, "about", new { name = "Mia", home = "solo" });
        Assert.Null(solo.Next);
        Assert.DoesNotContain(Stored(host).Answers.Keys, k => k.StartsWith("partner") || k.StartsWith("child"));
        Assert.Null((await Edit(browser, "driving", new { cars = 2, minutes = 25 })).Next);
        Assert.Equal("Two or more", Stored(host).Answer("cars"));
        Assert.Equal(25, Stored(host).TravelLimit());
        Assert.DoesNotContain("drive", Stored(host).Answers.Keys);
    }

    [Fact]
    public async Task PendingEditsCanChangeOtherGroupsOrUndoAddingPeopleWithoutReplayingSetup()
    {
        await using var host = new FamilyHost();
        using var browser = await Open(host);
        var family = new { name = "Maya", home = "family" };
        Assert.Equal("partner", (await Edit(browser, "about", family)).Next);
        Assert.Equal("partner", (await Edit(browser, "driving", new { cars = 2, minutes = 45 })).Next);
        Assert.Equal("partner", (await Edit(browser, "children", new { children = new[] { Leo } })).Next);
        var changed = await Edit(browser, "about", new { name = "Maya", home = "kids" });
        Assert.Null(changed.Next);
        Assert.Equal(45, changed.TravelLimit);
        Assert.Equal("Leo", Stored(host).Answer("child1-name"));
        Assert.Equal("partner", (await Edit(browser, "about", family)).Next);
        Assert.Null((await Edit(browser, "about", new { name = "Maya", home = "solo" })).Next);
        Assert.Null(Stored(host).Answer("child1-name"));
        Assert.Equal(HttpStatusCode.OK, (await browser.GetAsync("/api/today")).StatusCode);
    }

    [Fact]
    public async Task FieldErrorsAreAtomicAndOnlyHouseholdMembersCanBeEdited()
    {
        await using var host = new FamilyHost();
        using var browser = await Open(host);
        foreach (var key in new[] { "partner", "children" })
        {
            var invalid = await browser.PutAsJsonAsync(Path(key), new { });
            Assert.Equal(HttpStatusCode.BadRequest, invalid.StatusCode);
            Assert.Equal("Return to your current question.",
                (await invalid.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("detail").GetString());
        }

        async Task Reject(string key, object answer, params string[] fields)
        {
            var before = JsonSerializer.Serialize(Stored(host));
            var failed = await browser.PutAsJsonAsync(Path(key), answer);
            Assert.Equal(HttpStatusCode.BadRequest, failed.StatusCode);
            Assert.Equal("application/problem+json", failed.Content.Headers.ContentType?.MediaType);
            var problem = await failed.Content.ReadFromJsonAsync<JsonElement>();
            Assert.Equal("Some answers need another look.", problem.GetProperty("detail").GetString());
            foreach (var field in fields) Assert.NotEmpty(problem.GetProperty("errors").GetProperty(field)[0].GetString()!);
            Assert.Equal(before, JsonSerializer.Serialize(Stored(host)));
        }
        await Reject("about", new { name = " ", home = "other" }, "name", "home");
        await Reject("about", new { name = "Two Words", home = "family" }, "name");
        await Reject("faith", new { faith = "Unlisted" }, "faith");
        await Reject("location", new { place = "Springfield" }, "location");
        await Reject("location", new { point = new object[] { 91, -10, "UTC" } }, "location");
        await Reject("driving", new { cars = 3, minutes = 17 }, "cars", "minutes");
        await Edit(browser, "about", new { name = "Maya", home = "family" });
        await Reject("partner", new Person("Luca", 17, "unknown"), "partner.age", "partner.interests");
        await Reject("partner", new { name = "123", age = "abc", interests = Array.Empty<string>() }, "partner.name", "partner.age");
        var tooMany = await browser.PutAsJsonAsync(Path("partner"), new Person("Luca", 38, [.. Enumerable.Repeat("Cooking", 51)]));
        Assert.Equal(HttpStatusCode.BadRequest, tooMany.StatusCode);
        Assert.Equal("Check your answer.", (await tooMany.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("detail").GetString());
        Assert.Null(Stored(host).Answer("partner-name"));
        await Edit(browser, "partner", new Person("Luca", 18));
        await Reject("children", new { children = Array.Empty<Person>() }, "children");
        await Reject("children", new { children = Enumerable.Repeat(Ada, 11) }, "children");
        await Reject("children", new { children = new[] { Leo, new Person("", 18, "unknown") } },
            "children[1].name", "children[1].age", "children[1].interests");
        var full = await Edit(browser, "children", new { children = Enumerable.Repeat(Ada, 10) });
        Assert.Null(full.Next);
        Assert.Equal("No", Stored(host).Answer("child10-more"));
    }

    [Fact]
    public async Task GroupedLongNamesReportTheNameFieldWithoutSavingOtherAnswers()
    {
        await using var host = new FamilyHost();
        using var browser = await Open(host);
        var tooLong = new string('A', 101);
        async Task Reject(string key, object answer, string field)
        {
            var before = JsonSerializer.Serialize(Stored(host));
            var failed = await browser.PutAsJsonAsync(Path(key), answer);
            Assert.Equal(HttpStatusCode.BadRequest, failed.StatusCode);
            var problem = await failed.Content.ReadFromJsonAsync<JsonElement>();
            Assert.Equal("Enter just a first name.", problem.GetProperty("errors").GetProperty(field)[0].GetString());
            Assert.Equal(before, JsonSerializer.Serialize(Stored(host)));
        }
        await Reject("about", new { name = tooLong, home = "kids" }, "name");
        await Edit(browser, "about", new { name = "Maya", home = "family" });
        await Reject("partner", new Person(tooLong, 25), "partner.name");
        await Reject("children", new { children = new[] { Leo, Ada with { Name = tooLong } } }, "children[1].name");
    }

    [Fact]
    public async Task NamesFollowRenamesAndSurvivingChildrenWhenAnEarlierSiblingLeaves()
    {
        await using var host = new FamilyHost();
        using var browser = await Open(host);
        await Edit(browser, "about", new { name = "Maya", home = "family" });
        await Edit(browser, "partner", Luca);
        await Edit(browser, "children", new { children = new[] { Leo, Ada } });
        string[] members = ["Maya", "Luca", "Leo", "Ada", "Everyone"];
        foreach (var who in members)
            (await browser.PostAsJsonAsync("/api/commitments",
                new { name = "Choir", day = "Monday", start = "09:00", end = "10:00", who })).EnsureSuccessStatusCode();
        await Edit(browser, "partner", Luca with { Name = "Lou" });
        await Edit(browser, "children", new { children = new[] { Ada } });
        Assert.Equal("Ada", Stored(host).Answer("child1-name"));
        Assert.Null(Stored(host).Answer("child2-name"));
        Assert.Equal(["Maya", "Lou", "Everyone", "Ada", "Everyone"], Stored(host).Plans.Select(p => p.Who));
        await Edit(browser, "children", new { children = new[] { Ada with { Name = "Ann" } } });
        await Edit(browser, "about", new { name = "Mia", home = "kids" });
        Assert.Equal(["Mia", "Everyone", "Everyone", "Ann", "Everyone"], Stored(host).Plans.Select(p => p.Who));
        Assert.DoesNotContain("Luca", JsonSerializer.Serialize(Stored(host)));
        Assert.DoesNotContain("Leo", JsonSerializer.Serialize(Stored(host)));
    }

    [Fact]
    public async Task APreviouslySavedInterestCanBeRetainedOrRemovedButNeverIntroducedForSomeoneElse()
    {
        await using var host = new FamilyHost();
        using var browser = await Open(host);
        await Edit(browser, "about", new { name = "Maya", home = "family" });
        await Edit(browser, "partner", Luca);
        await Edit(browser, "children", new { children = new[] { Leo, Ada } });
        Stored(host).Answers["child2-interests"] = ["Music"];
        var previous = new Person("Ada", 1, "Music");
        await Edit(browser, "children", new { children = new[] { previous } });
        Assert.Equal(["Music"], Stored(host).Answers["child1-interests"]);
        var duplicate = await browser.PutAsJsonAsync(Path("children"),
            new { children = new[] { previous with { Name = "Alex" }, previous } });
        Assert.Equal(HttpStatusCode.BadRequest, duplicate.StatusCode);
        Assert.Null(Stored(host).Answer("child2-name"));
        Assert.Equal(HttpStatusCode.BadRequest,
            (await browser.PutAsJsonAsync(Path("partner"), new Person("Luca", 38, "Music"))).StatusCode);
        await Edit(browser, "children", new { children = new[] { Ada } });
        Assert.Empty(Stored(host).Answers["child1-interests"]);
        Assert.Equal(HttpStatusCode.BadRequest,
            (await browser.PutAsJsonAsync(Path("children"), new { children = new[] { previous } })).StatusCode);
    }

    private static object Child(Person person, object? previousIndex) =>
        new { person.Name, person.Age, person.Interests, previousIndex };

    private static async Task<HttpClient> ChildrenWithPlans(FamilyHost host)
    {
        var browser = await Open(host);
        await Edit(browser, "about", new { name = "Maya", home = "kids" });
        await Edit(browser, "children", new { children = new[] { Leo, Ada } });
        Stored(host).Answers["child2-interests"] = ["Music"];
        foreach (var who in new[] { "Leo", "Ada", "Maya", "Everyone" })
            (await browser.PostAsJsonAsync("/api/commitments",
                new { name = "Choir", day = "Monday", start = "09:00", end = "10:00", who })).EnsureSuccessStatusCode();
        return browser;
    }

    [Fact]
    public async Task ANewChildReplacingASiblingInOneSaveInheritsNeitherPlansNorRetiredInterests()
    {
        await using var host = new FamilyHost();
        using var browser = await ChildrenWithPlans(host);
        var emil = new Person("Emil", 5);
        var invalid = new { children = new[] { Child(Leo, 1), Child(new("Emil", 5, "Music"), 0) } };
        Assert.Equal(HttpStatusCode.BadRequest, (await browser.PutAsJsonAsync(Path("children"), invalid)).StatusCode);
        var replaced = new { children = new[] { Child(Leo, 1), Child(emil, 0) } };
        await Edit(browser, "children", replaced);
        Assert.Equal(["Leo", "Everyone", "Maya", "Everyone"], Stored(host).Plans.Select(p => p.Who));
        Assert.Equal("Emil", Stored(host).Answer("child2-name"));
        Assert.DoesNotContain("Music", JsonSerializer.Serialize(Stored(host)));
        Assert.DoesNotContain("previousIndex", JsonSerializer.Serialize(Stored(host)), StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task AChildRenamedAndMovedDuringRemovalKeepsOnlyTheirOwnPlansAndInterests()
    {
        await using var host = new FamilyHost();
        using var browser = await ChildrenWithPlans(host);
        var ann = new Person("Ann", 1, "Music");
        var rejected = await browser.PutAsJsonAsync(Path("children"), new { children = new[] { Child(ann, 0), Child(Leo, 1) } });
        Assert.Equal(HttpStatusCode.BadRequest, rejected.StatusCode);
        await Edit(browser, "children", new { children = new[] { Child(ann, 2) } });
        Assert.Equal(["Everyone", "Ann", "Maya", "Everyone"], Stored(host).Plans.Select(p => p.Who));
        Assert.Equal(["Music"], Stored(host).Answers["child1-interests"]);
        Assert.Null(Stored(host).Answer("child2-name"));
    }

    [Fact]
    public async Task ChildPositionsMustBeCompleteDistinctAndReferToSavedChildrenOrZero()
    {
        await using var host = new FamilyHost();
        using var browser = await ChildrenWithPlans(host);
        var before = JsonSerializer.Serialize(Stored(host));
        foreach (var second in new object[] { Ada, Child(Ada, null), Child(Ada, 1), Child(Ada, 3), Child(Ada, -1),
            Child(Ada, 1.5), Child(Ada, "2") })
        {
            var failed = await browser.PutAsJsonAsync(Path("children"), new { children = new[] { Child(Leo, 1), second } });
            Assert.Equal(HttpStatusCode.BadRequest, failed.StatusCode);
            var problem = await failed.Content.ReadFromJsonAsync<JsonElement>();
            Assert.NotEmpty(problem.GetProperty("errors").GetProperty("children")[0].GetString()!);
            Assert.Equal(before, JsonSerializer.Serialize(Stored(host)));
        }
        await Edit(browser, "children", new { children = new[] { Child(new("Emil", 5), 0), Child(new("Ann", 1), 0) } });
        Assert.Equal(["Everyone", "Everyone", "Maya", "Everyone"], Stored(host).Plans.Select(p => p.Who));
    }

    [Fact]
    public async Task FaithAndLocationAreReplacedWithoutRetainingTheOriginalValues()
    {
        await using var host = new FamilyHost();
        using var browser = await Open(host);
        await Edit(browser, "faith", new { faith = "Buddhist" });
        Assert.Equal("Buddhist", Stored(host).Answer("faith"));
        await Edit(browser, "faith", new { faith = (string?)null });
        Assert.Empty(Stored(host).Answers["faith"]);
        Assert.Equal("Ottawa", (await Edit(browser, "location", new { })).PlaceName);
        Assert.Equal("Toronto", (await Edit(browser, "location", new { place = "M5V 3L9" })).PlaceName);
        await Edit(browser, "location", new { point = new object[] { 43.65432, -79.38321, "America/Toronto" } });
        Assert.Equal(["43.65", "-79.38", "America/Toronto"], Stored(host).Answers["location"]);
        var saved = JsonSerializer.Serialize(Stored(host));
        foreach (var deleted in new[] { "Catholic", "Buddhist", "45.42", "M5V", "43.65432" })
            Assert.DoesNotContain(deleted, saved);
    }

    [Fact]
    public async Task AGroupCannotStartBeforeSetupOrBeSavedWithoutAHousehold()
    {
        await using var host = new FamilyHost();
        using var browser = host.Browser();
        var about = new { name = "Maya", home = "family" };
        Assert.Equal(HttpStatusCode.Unauthorized, (await browser.PutAsJsonAsync(Path("about"), about)).StatusCode);
        (await browser.PostAsync("/api/household", null)).EnsureSuccessStatusCode();
        Assert.Equal(HttpStatusCode.BadRequest, (await browser.PutAsJsonAsync(Path("about"), about)).StatusCode);
        Assert.Empty(Stored(host).Answers);
    }

    [Fact]
    public async Task TheFirstEditKeepsTodaysRankingButNeverResurrectsAnExpiredPick()
    {
        var now = DateTimeOffset.Parse("2026-07-11T12:00:00Z");
        var morning = new Listing("Music", now.AddHours(3), now.AddHours(4), "Park", 45.42, -75.7,
            "https://example.org/music", 0, 0, 99, [], now);
        var afternoon = morning with { Title = "Vesak festival", Start = now.AddHours(6), End = now.AddHours(7) };
        var evening = morning with { Title = "Evening walk", Start = now.AddHours(8), End = now.AddHours(9) };
        var tomorrow = new[] { morning, afternoon }.Select(e => e with
        {
            Title = e.Title + " Sunday", Start = e.Start.AddDays(1), End = e.End.AddDays(1)
        });
        await using var host = new FamilyHost(new FakeListings([morning, afternoon, evening, .. tomorrow]));
        using var browser = await Open(host);
        await Edit(browser, "faith", new { faith = "Buddhist" });
        var week = (await browser.GetFromJsonAsync<OutingDay[]>("/api/forecast?days=7"))!;
        Assert.Equal(["Music", "Vesak festival"], week[0].Picks.Select(p => p.Title));
        Assert.Equal("Vesak festival Sunday", week[1].Picks[0].Title);
        Assert.IsType<Clock>(host.Services.GetRequiredService<TimeProvider>()).Advance(TimeSpan.FromHours(4));
        var later = (await browser.GetFromJsonAsync<OutingDay>("/api/today"))!;
        Assert.DoesNotContain(later.Picks, pick => pick.Title == "Music");
        Assert.Contains(later.Picks, pick => pick.Title == "Vesak festival");
    }

    [Fact]
    public async Task MovingKeepsTodaysPlanTravelButNewOrRelocatedPlansUseTheNewHome()
    {
        var now = DateTimeOffset.Parse("2026-07-11T12:00:00Z");
        var concert = new Listing("Concert", now.AddHours(3), now.AddHours(4), "Park", 45.42, -75.7,
            "https://example.org", 0, 0, 99, [], now);
        await using var host = new FamilyHost(new FakeListings(concert));
        using var browser = await Open(host);
        var plan = new { name = "Choir", day = "Saturday", start = "18:00", end = "19:00", where = "Ottawa" };
        async Task<Pick[]> Picks() => (await browser.GetFromJsonAsync<OutingDay>("/api/today"))!.Picks;
        async Task<string> AddPlan()
        {
            var response = await browser.PostAsJsonAsync("/api/commitments", plan);
            return response.EnsureSuccessStatusCode().Headers.Location!.ToString();
        }
        var saved = await AddPlan();
        var original = Assert.Single(await Picks());
        await Edit(browser, "location", new { place = "Toronto" });
        Assert.Equal(original, Assert.Single(await Picks()));
        var extra = await AddPlan();
        Assert.Empty(await Picks());
        (await browser.DeleteAsync(extra)).EnsureSuccessStatusCode();
        Assert.Equal(original, Assert.Single(await Picks()));
        (await browser.PutAsJsonAsync(saved, plan with { where = "Montreal" })).EnsureSuccessStatusCode();
        Assert.Empty(await Picks());
        (await browser.DeleteAsync(saved)).EnsureSuccessStatusCode();
        Assert.Single(await Picks());
        Assert.DoesNotContain("Ottawa", JsonSerializer.Serialize(Stored(host)));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task AReservedSecondPickRemainsFirstWhetherTheHouseholdIsEditedBeforeOrAfterAdding(bool editFirst)
    {
        var now = DateTimeOffset.Parse("2026-07-11T12:00:00Z");
        var music = new Listing("Music", now.AddHours(3), now.AddHours(4), "Park", 45.42, -75.7,
            "https://example.org", 0, 0, 99, [], now);
        var dance = music with { Title = "Dance", Start = now.AddHours(7), End = now.AddHours(8) };
        await using var host = new FamilyHost(new FakeListings(music, dance));
        using var browser = await Open(host);
        async Task<Pick[]> Picks() => (await browser.GetFromJsonAsync<OutingDay>("/api/today"))!.Picks;
        var original = await Picks();
        Assert.Equal(["Music", "Dance"], original.Select(p => p.Title));
        if (editFirst) await Edit(browser, "location", new { place = "Toronto" });
        var added = await browser.PostAsJsonAsync("/api/today/plans", new { eventId = original[1].Id });
        Assert.Equal(HttpStatusCode.Created, added.StatusCode);
        if (!editFirst) await Edit(browser, "location", new { place = "Toronto" });
        var picks = await Picks();
        Assert.Equal(["Dance", "Music"], picks.Select(p => p.Title));
        Assert.True(picks[0].InTodaysPlans);
        Assert.False(picks[1].InTodaysPlans);
        (await browser.DeleteAsync(added.Headers.Location)).EnsureSuccessStatusCode();
        Assert.All(await Picks(), pick => Assert.False(pick.InTodaysPlans));
    }

    [Fact]
    public async Task RetainedPicksAreWithdrawnIfThePublisherChangesAgeEligibility()
    {
        var now = DateTimeOffset.Parse("2026-07-11T12:00:00Z");
        var concert = new Listing("Concert", now.AddHours(3), now.AddHours(4), "Park", 45.42, -75.7,
            "https://example.org", 0, 0, 99, [], now);
        Listing[] feed = [concert];
        await using var host = new FamilyHost(new FakeListings(feed));
        using var browser = await Open(host);
        await Edit(browser, "faith", new { faith = "Buddhist" });
        Assert.Single((await browser.GetFromJsonAsync<OutingDay>("/api/today"))!.Picks);
        foreach (var updated in new[] { concert with { ChildRequired = true }, concert with { MinAge = 10 },
            concert with { MaxAge = 6 }, concert with { BirthToMonths = 12 } })
        {
            feed[0] = updated;
            Assert.Empty((await browser.GetFromJsonAsync<OutingDay>("/api/today"))!.Picks);
        }
    }

    [Fact]
    public async Task TravelEditsKeepTodaysPicksAcrossRequestsButTomorrowUsesNewAnswers()
    {
        var now = DateTimeOffset.Parse("2026-07-11T12:00:00Z");
        var concert = new Listing("Concert", now.AddHours(3), now.AddHours(4), "Park", 45.507, -75.7,
            "https://example.org", 0, 0, 99, [], now);
        var tomorrow = concert with { Start = concert.Start.AddDays(1), End = concert.End.AddDays(1), VerifiedAt = now.AddDays(1) };
        await using var host = new FamilyHost(new FakeListings(concert, tomorrow));
        using var browser = await Open(host);
        var original = (await browser.GetFromJsonAsync<OutingDay>("/api/today"))!;
        Assert.Single(original.Picks);
        await Edit(browser, "driving", new { cars = 0, minutes = 5 });
        var saved = JsonSerializer.Serialize(Stored(host));
        await Edit(browser, "driving", new { cars = 0, minutes = 5 });
        Assert.Equal(saved, JsonSerializer.Serialize(Stored(host)));
        await Edit(browser, "faith", new { faith = (string?)null });
        var stillToday = (await browser.GetFromJsonAsync<OutingDay>("/api/today"))!;
        Assert.Equal(original.Picks, stillToday.Picks);
        var week = (await browser.GetFromJsonAsync<OutingDay[]>("/api/forecast?days=7"))!;
        Assert.Equal(original.Picks, week[0].Picks);
        Assert.Empty(week[1].Picks);
        Assert.Equal("walk", week[1].TravelMode);
        var clock = Assert.IsType<Clock>(host.Services.GetRequiredService<TimeProvider>());
        // Ottawa is on daylight time. Midnight UTC is still the previous day here.
        clock.Advance(TimeSpan.FromHours(16) - TimeSpan.FromMinutes(1));
        Assert.Equal(120, (await browser.GetFromJsonAsync<OutingDay>("/api/today"))!.TravelLimit);
        clock.Advance(TimeSpan.FromMinutes(1));
        var next = (await browser.GetFromJsonAsync<OutingDay>("/api/today"))!;
        Assert.Empty(next.Picks);
        Assert.Equal(5, next.TravelLimit);
    }

    [Fact]
    public async Task ALocationMoveSurvivesSqliteReloadWithoutSavingPriorAnswersOrPersonalisedReasons()
    {
        await using var db = new FamilyDb(new DbContextOptionsBuilder<FamilyDb>().UseSqlite("Data Source=:memory:").Options);
        await db.Database.OpenConnectionAsync();
        await db.Database.MigrateAsync();
        var store = new Households(db);
        var catalog = LocalData.Load();
        var travel = new StraightLine(catalog);
        var now = DateTimeOffset.Parse("2026-07-11T12:00:00Z");
        var ottawa = catalog.Places["Ottawa"];
        var toronto = catalog.Places["Toronto"];
        var eventToday = new Listing("Concert", now.AddHours(3), now.AddHours(4), "Park",
            ottawa.Latitude, ottawa.Longitude, "https://example.org", 0, 0, 99, ["Cooking"], now);
        var eventTomorrow = eventToday with
        {
            Start = eventToday.Start.AddDays(1), End = eventToday.End.AddDays(1), Title = "Painting",
            Latitude = toronto.Latitude, Longitude = toronto.Longitude
        };
        var events = new FakeListings(eventToday, eventTomorrow);
        var clock = new Clock(now);
        var edit = new EditGroupHandler(store, catalog, events, travel, clock, new NoScores());
        await store.Save("test", new(new()
        {
            ["name"] = ["Maya"], ["home"] = ["Me and a partner"], ["partner-name"] = ["Luca"],
            ["partner-age"] = ["38"], ["partner-interests"] = ["Cooking"], ["location"] = ottawa.Coordinates(),
            ["faith"] = [], ["cars"] = ["One"], ["travel"] = ["25"], ["commitments"] = []
        }, ottawa), default);
        var forecast = new GetForecastHandler(store, events, travel, clock, catalog, new NoScores());
        var before = await forecast.Handle(new("test", 7), default);
        Assert.Contains("Luca", Assert.Single(before[0].Picks).Reason);
        Assert.Empty(before[1].Picks);
        var changed = await edit.Handle(new("test", new HouseholdEdit.About("Maya", "kids")), default);
        Assert.Equal("children", changed.Next);
        db.ChangeTracker.Clear();
        var resumed = await new GetHouseholdHandler(store, catalog).Handle(new("test"), default);
        Assert.Equal("children", resumed.Next);
        Assert.True(resumed.ReturnToHousehold);
        await edit.Handle(new("test", new HouseholdEdit.Children([new("Ada", 5, [])])), default);
        await edit.Handle(new("test", new HouseholdEdit.Location(["M5V"])), default);
        db.ChangeTracker.Clear();
        var json = (await db.Families.SingleAsync()).Data;
        foreach (var old in new[] { "Luca", "Cooking", "Concert", "M5V", ottawa.Coordinates()[0] })
            Assert.DoesNotContain(old, json);
        var after = await forecast.Handle(new("test", 7), default);
        var kept = Assert.Single(after[0].Picks);
        Assert.Equal("Concert", kept.Title);
        Assert.DoesNotContain("Luca", kept.Reason);
        Assert.Equal("Painting", Assert.Single(after[1].Picks).Title);
        await new DeleteHouseholdHandler(store).Handle(new("test"), default);
        Assert.Empty(await db.Families.ToListAsync());
    }
}
