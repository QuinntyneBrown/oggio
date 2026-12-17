// Acceptance Test
// Traces to: L2-286, L2-287, L2-291
// Description: A signed-in family saves who it shares with. Contacts stay private to the account and go with the person, household or account they belong to.
using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Oggio.Api.Accounts;
using Oggio.Api.Email;
using Oggio.Application;
using Oggio.Domain;
using Oggio.Infrastructure;

namespace Oggio.Tests;

public sealed class ShareContactsTests
{
    private const string People = "/api/share/people", Family = "/api/share/family/";
    private static readonly GooglePerson Maya = new("share-maya", "maya@example.test");
    private static readonly GooglePerson Omar = new("share-omar", "omar@example.test", "Omar Haddad");

    private sealed class Sink : IMailSender
    {
        public Task Send(Mail mail, CancellationToken token) => Task.CompletedTask;
    }

    private static AccountSite Site(string? without = null, LoggingTests.Capture? log = null)
    {
        var site = new AccountSite(log: log)
        {
            Settings = new()
            {
                ["Share:Enabled"] = "true", ["Email:Delivery"] = "true", ["Email:PostalAddress"] = "1 Test Street, Ottawa",
                ["Email:UnsubscribeKey"] = Convert.ToBase64String(Enumerable.Repeat((byte)9, 32).ToArray()),
            },
            Configure = services => services.AddSingleton<IMailSender>(new Sink()),
        };
        if (without != null) site.Settings.Remove(without);
        return site;
    }

    private static object Child(string name, int? previousIndex = null) => previousIndex == null
        ? new { name, age = 7, interests = Array.Empty<string>() }
        : new { name, age = 7, interests = Array.Empty<string>(), previousIndex };

    /// <summary>Maya, Luca, Leo and Ada, with setup finished.</summary>
    private static async Task<HttpClient> SignedIn(AccountSite site, GooglePerson person, bool household = true)
    {
        var browser = site.Browser();
        await site.SignIn(browser, person, "sign-up");
        if (!household)
        {
            // Signing up attaches an empty household, so an account has none only after deleting it.
            Assert.Equal(HttpStatusCode.NoContent, (await browser.DeleteAsync("/api/household")).StatusCode);
            return browser;
        }
        (await browser.PostAsync("/api/household", null)).EnsureSuccessStatusCode();
        foreach (var (key, answer) in new (string, object)[]
        {
            ("about", new { name = "Maya", home = "family" }),
            ("partner", new { name = "Luca", age = 38, interests = Array.Empty<string>() }),
            ("children", new { children = new[] { Child("Leo"), Child("Ada") } }),
            ("faith", new { faith = (string?)null }), ("location", new { place = "Ottawa" }),
            ("driving", new { cars = 1, minutes = 30 }), ("commitments", new { }),
        }) await Step(browser, key, answer, editing: false);
        return browser;
    }

    private static async Task Step(HttpClient browser, string key, object answer, bool editing = true)
    {
        using var saved = await browser.PutAsJsonAsync($"/api/steps/{key}{(editing ? "?returnToHousehold=true" : "")}", answer);
        Assert.True(saved.IsSuccessStatusCode, key + ": " + await saved.Content.ReadAsStringAsync());
    }

    private static Task<JsonElement> Read(HttpClient browser) => browser.GetFromJsonAsync<JsonElement>(People);

    private static async Task<string[]> FamilyOf(HttpClient browser) =>
        [.. (await Read(browser)).GetProperty("family").EnumerateArray()
            .Select(x => $"{x.GetProperty("name").GetString()} {x.GetProperty("email").GetString() ?? "-"}")];

    private static async Task<string[]> PeopleOf(HttpClient browser) =>
        [.. (await Read(browser)).GetProperty("people").EnumerateArray()
            .Select(x => $"{x.GetProperty("name").GetString()} {x.GetProperty("email").GetString()}")];

    private static async Task Email(HttpClient browser, string member, string email)
    {
        using var saved = await browser.PutAsJsonAsync(Family + member, new { email });
        Assert.True(saved.IsSuccessStatusCode, await saved.Content.ReadAsStringAsync());
    }

    private static async Task<Guid> Add(HttpClient browser, string name, string email)
    {
        using var saved = await browser.PostAsJsonAsync(People, new { name, email });
        Assert.True(saved.IsSuccessStatusCode, await saved.Content.ReadAsStringAsync());
        return (await saved.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();
    }

    private static async Task Refused(Task<HttpResponseMessage> request, string field, string message)
    {
        using var response = await request;
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(message, problem.GetProperty("errors").GetProperty(field)[0].GetString());
    }

    [Fact]
    public async Task SharingAnswersOnlyWhenEverySettingIsThere()
    {
        await using (var site = Site())
        {
            using var stranger = site.Browser();
            Assert.Equal(HttpStatusCode.NoContent, (await stranger.GetAsync("/api/share")).StatusCode);
            Assert.Equal(HttpStatusCode.Unauthorized, (await stranger.GetAsync(People)).StatusCode);
            Assert.Equal(HttpStatusCode.Unauthorized,
                (await stranger.PostAsJsonAsync(People, new { name = "Priya", email = "priya@example.test" })).StatusCode);
        }
        foreach (var setting in new[] { "Share:Enabled", "Email:Delivery", "Email:PostalAddress", "Email:UnsubscribeKey" })
        {
            await using var site = Site(without: setting);
            using var maya = await SignedIn(site, Maya, household: false);
            Assert.Equal(HttpStatusCode.NotFound, (await maya.GetAsync("/api/share")).StatusCode);
            Assert.Equal(HttpStatusCode.NotFound, (await maya.GetAsync(People)).StatusCode);
            Assert.Equal(HttpStatusCode.NotFound,
                (await maya.PostAsJsonAsync(People, new { name = "Priya", email = "priya@example.test" })).StatusCode);
            await using var db = site.Database();
            Assert.False(await db.ShareContacts.AnyAsync());
        }
    }

    [Fact]
    public async Task TheFamilyIsEveryoneElseAtHomeInSetupOrder()
    {
        await using var site = Site();
        using var maya = await SignedIn(site, Maya);

        var family = (await Read(maya)).GetProperty("family").EnumerateArray().ToArray();

        Assert.Equal(["partner Luca 38", "child1 Leo 7", "child2 Ada 7"], family.Select(x =>
            $"{x.GetProperty("member").GetString()} {x.GetProperty("name").GetString()} {x.GetProperty("age").GetInt32()}"));
        Assert.All(family, x => Assert.Equal(JsonValueKind.Null, x.GetProperty("email").ValueKind));
        Assert.All(family, x => Assert.Equal(JsonValueKind.Null, x.GetProperty("id").ValueKind));
    }

    [Fact]
    public async Task AnAccountWithoutAHouseholdStillHasOtherPeople()
    {
        await using var site = Site();
        using var maya = await SignedIn(site, Maya, household: false);
        await Add(maya, "Nonna Rosa", "rosa@example.test");

        Assert.Empty(await FamilyOf(maya));
        Assert.Equal(["Nonna Rosa rosa@example.test"], await PeopleOf(maya));
        Assert.Equal(HttpStatusCode.NotFound,
            (await maya.PutAsJsonAsync(Family + "partner", new { email = "luca@example.test" })).StatusCode);
    }

    [Fact]
    public async Task AFamilyEmailIsSavedChangedAndRemoved()
    {
        await using var site = Site();
        using var maya = await SignedIn(site, Maya);

        await Email(maya, "partner", "  luca@example.test ");
        Assert.Equal(["Luca luca@example.test", "Leo -", "Ada -"], await FamilyOf(maya));
        await Email(maya, "partner", "luca.rossi@example.test");
        Assert.Equal(["Luca luca.rossi@example.test", "Leo -", "Ada -"], await FamilyOf(maya));
        await Email(maya, "partner", " ");

        Assert.Equal(["Luca -", "Leo -", "Ada -"], await FamilyOf(maya));
        await using var db = site.Database();
        Assert.False(await db.ShareContacts.AnyAsync());
        foreach (var unknown in new[] { "child3", "name", "Partner", "maya" })
            Assert.Equal(HttpStatusCode.NotFound,
                (await maya.PutAsJsonAsync(Family + unknown, new { email = "someone@example.test" })).StatusCode);
    }

    public static TheoryData<string> BadAddresses => new()
    {
        "rosa", "rosa@", "@example.test", "rosa@example", "rosa example@example.test", "Rosa <rosa@example.test>",
        "rosa@example.test,ana@example.test", "rosa@example.test\r\nBcc: all@example.test", "rosa@@example.test",
        "rosé@example.test", "rosa@[127.0.0.1]", "rosa@example..test", "\"rosa\"@example.test",
        new string('a', 65) + "@example.test", new string('a', 60) + "@" + new string('b', 190) + ".test",
    };

    [Theory]
    [MemberData(nameof(BadAddresses))]
    public async Task AnAddressThatCannotBeMailedIsNotSaved(string email)
    {
        await using var site = Site();
        using var maya = await SignedIn(site, Maya);

        await Refused(maya.PutAsJsonAsync(Family + "child1", new { email }), "email", "Check the email address");
        await Refused(maya.PostAsJsonAsync(People, new { name = "Rosa", email }), "email", "Check the email address");

        await using var db = site.Database();
        Assert.False(await db.ShareContacts.AnyAsync());
    }

    [Fact]
    public async Task OtherPeopleAreAddedChangedAndRemoved()
    {
        await using var site = Site();
        using var maya = await SignedIn(site, Maya);
        var rosa = await Add(maya, " Nonna Rosa ", "rosa@example.test");
        await Add(maya, "Priya", "priya@example.test");
        Assert.Equal(["Nonna Rosa rosa@example.test", "Priya priya@example.test"], await PeopleOf(maya));

        // Keeping the same address is not a clash with yourself.
        (await maya.PutAsJsonAsync($"{People}/{rosa}", new { name = "Rosa Bianchi", email = "ROSA@example.test" })).EnsureSuccessStatusCode();
        Assert.Contains("Rosa Bianchi ROSA@example.test", await PeopleOf(maya));
        Assert.Equal(HttpStatusCode.NoContent, (await maya.DeleteAsync($"{People}/{rosa}")).StatusCode);
        Assert.Equal(["Priya priya@example.test"], await PeopleOf(maya));
        Assert.Equal(HttpStatusCode.NotFound, (await maya.DeleteAsync($"{People}/{rosa}")).StatusCode);
    }

    [Theory]
    [InlineData("", "Add a name so you know who it is.")]
    [InlineData("   ", "Add a name so you know who it is.")]
    [InlineData("1234567890123456789012345678901234567890123456789012345678901", "Use 60 characters or fewer.")]
    [InlineData("Win at https://example.test", "Enter just a name.")]
    [InlineData("www.example.test", "Enter just a name.")]
    [InlineData("Rosa\nBianchi", "Enter just a name.")]
    [InlineData("<b>Rosa</b>", "Enter just a name.")]
    public async Task ANameIsShortAndHoldsNoAddress(string name, string message)
    {
        await using var site = Site();
        using var maya = await SignedIn(site, Maya, household: false);
        await Refused(maya.PostAsJsonAsync(People, new { name, email = "rosa@example.test" }), "name", message);
        Assert.Empty(await PeopleOf(maya));
    }

    [Fact]
    public async Task EachAddressIsSavedOnceAcrossBothLists()
    {
        await using var site = Site();
        using var maya = await SignedIn(site, Maya);
        await Email(maya, "partner", "luca@example.test");
        var rosa = await Add(maya, "Nonna Rosa", "rosa@example.test");

        await Refused(maya.PostAsJsonAsync(People, new { name = "L", email = " LUCA@example.test" }), "email", "Luca already has this email");
        await Refused(maya.PostAsJsonAsync(People, new { name = "R", email = "Rosa@Example.test" }), "email", "Nonna Rosa already has this email");
        await Refused(maya.PutAsJsonAsync($"{People}/{rosa}", new { name = "Rosa", email = "luca@example.test" }), "email", "Luca already has this email");
        await Refused(maya.PutAsJsonAsync(Family + "child1", new { email = "rosa@example.test" }), "email", "Nonna Rosa already has this email");
        Assert.Equal(["Nonna Rosa rosa@example.test"], await PeopleOf(maya));
    }

    [Fact]
    public async Task FiftyOtherPeopleAreKeptEvenWhenTwoAreAddedAtOnce()
    {
        await using var site = Site();
        using var maya = await SignedIn(site, Maya);
        await Email(maya, "partner", "luca@example.test");
        await using var db = site.Database();
        var account = (await db.Accounts.SingleAsync()).Id;
        db.AddRange(Enumerable.Range(1, 49).Select(i => new ShareContactRow
            { Id = Guid.NewGuid(), AccountId = account, Name = "Friend", Email = $"friend{i}@example.test" }));
        await db.SaveChangesAsync();

        var added = await Task.WhenAll(Enumerable.Range(1, 4).Select(i =>
            maya.PostAsJsonAsync(People, new { name = "Late", email = $"late{i}@example.test" })));

        Assert.Equal(1, added.Count(x => x.IsSuccessStatusCode));
        await Refused(maya.PostAsJsonAsync(People, new { name = "Late", email = "late5@example.test" }), "email",
            "You’ve saved 50 people. Remove one to add another.");
        // Family is not part of the fifty.
        await Email(maya, "child1", "leo@example.test");
    }

    [Fact]
    public async Task AnotherAccountsContactsCannotBeReadOrChanged()
    {
        await using var site = Site();
        using var maya = await SignedIn(site, Maya);
        using var omar = await SignedIn(site, Omar, household: false);
        var rosa = await Add(maya, "Nonna Rosa", "rosa@example.test");
        // The same address may be in two accounts. Neither learns of the other.
        await Add(omar, "Rosa", "rosa@example.test");

        Assert.Equal(["Rosa rosa@example.test"], await PeopleOf(omar));
        Assert.Equal(HttpStatusCode.NotFound,
            (await omar.PutAsJsonAsync($"{People}/{rosa}", new { name = "Mine", email = "mine@example.test" })).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await omar.DeleteAsync($"{People}/{rosa}")).StatusCode);
        Assert.Equal(["Nonna Rosa rosa@example.test"], await PeopleOf(maya));
        // A family address can't be changed or removed as if it were another person's.
        await Email(maya, "partner", "luca@example.test");
        var luca = (await Read(maya)).GetProperty("family")[0].GetProperty("id").GetGuid();
        Assert.Equal(HttpStatusCode.NotFound, (await maya.DeleteAsync($"{People}/{luca}")).StatusCode);
    }

    [Theory]
    [InlineData("""{"name":"Rosa","email":"rosa@example.test","account":"other"}""")]
    [InlineData("""{"name":"Rosa","email":"rosa@example.test","email":"ana@example.test"}""")]
    [InlineData("""{"name":"Rosa"}""")]
    [InlineData("""{"name":"Rosa","email":null}""")]
    [InlineData("""{"name":["Rosa"],"email":"rosa@example.test"}""")]
    [InlineData("""["rosa@example.test"]""")]
    [InlineData("null")]
    [InlineData("{")]
    public async Task ABodyWithAnythingUnexpectedSavesNothing(string body)
    {
        await using var site = Site();
        using var maya = await SignedIn(site, Maya, household: false);
        using var response = await maya.PostAsync(People, new StringContent(body, Encoding.UTF8, "application/json"));
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Empty(await PeopleOf(maya));
    }

    [Fact]
    public async Task AnotherSiteCannotAddAPerson()
    {
        await using var site = Site();
        using var maya = await SignedIn(site, Maya, household: false);
        var request = new HttpRequestMessage(HttpMethod.Post, People)
            { Content = JsonContent.Create(new { name = "Rosa", email = "rosa@example.test" }) };
        request.Headers.Add("Origin", "https://elsewhere.test");
        Assert.Equal(HttpStatusCode.Forbidden, (await maya.SendAsync(request)).StatusCode);
        Assert.Empty(await PeopleOf(maya));
    }

    [Fact]
    public async Task AnEmailStaysWithItsPersonWhenTheHouseholdChanges()
    {
        await using var site = Site();
        using var maya = await SignedIn(site, Maya);
        await Email(maya, "partner", "luca@example.test");
        await Email(maya, "child1", "leo@example.test");
        await Email(maya, "child2", "ada@example.test");
        await Add(maya, "Nonna Rosa", "rosa@example.test");

        // A new name or age is the same person.
        await Step(maya, "partner", new { name = "Lucas", age = 39, interests = Array.Empty<string>() });
        // Each child takes the other's place.
        await Step(maya, "children", new { children = new[] { Child("Ada"), Child("Leo") } });
        Assert.Equal(["Lucas luca@example.test", "Ada ada@example.test", "Leo leo@example.test"], await FamilyOf(maya));

        // Ada leaves, and a new child takes the first place. Leo stays second.
        await Step(maya, "children", new { children = new[] { Child("Zoe", 0), Child("Leo", 2) } });
        Assert.Equal(["Lucas luca@example.test", "Zoe -", "Leo leo@example.test"], await FamilyOf(maya));

        // The partner's group is cleared. Coming back later starts with no address.
        await Step(maya, "about", new { name = "Maya", home = "kids" });
        Assert.Equal(["Zoe -", "Leo leo@example.test"], await FamilyOf(maya));
        await Step(maya, "about", new { name = "Maya", home = "solo" });
        Assert.Empty(await FamilyOf(maya));
        Assert.Equal(["Nonna Rosa rosa@example.test"], await PeopleOf(maya));
        await using var db = site.Database();
        Assert.Equal(1, await db.ShareContacts.CountAsync());
    }

    [Fact]
    public async Task ARefusedHouseholdEditKeepsEveryEmail()
    {
        await using var site = Site();
        using var maya = await SignedIn(site, Maya);
        await Email(maya, "child1", "leo@example.test");
        using var refused = await maya.PutAsJsonAsync("/api/steps/children?returnToHousehold=true",
            new { children = new[] { Child("") } });
        Assert.Equal(HttpStatusCode.BadRequest, refused.StatusCode);
        Assert.Equal(["Luca -", "Leo leo@example.test", "Ada -"], await FamilyOf(maya));
    }

    /// <summary>A household read before an address was saved must not be written back over it.</summary>
    [Fact]
    public async Task SavingAnEmailMakesAnOlderCopyOfTheHouseholdStale()
    {
        await using var site = Site();
        using var maya = await SignedIn(site, Maya);
        await using var scope = site.Services.CreateAsyncScope();
        var store = scope.ServiceProvider.GetRequiredService<IHouseholds>();
        await using var db = site.Database();
        var id = (await db.Accounts.SingleAsync()).HouseholdId!;
        var older = await store.Find(id, default);

        await Email(maya, "child1", "leo@example.test");

        await Assert.ThrowsAsync<DbUpdateConcurrencyException>(() => store.Save(id, older!, default));
    }

    // GitHub Actions supplies a disposable SQL Server, whose unique index reads each change as it is made.
    [Fact]
    public async Task SqlServerAlsoLetsTwoChildrenChangePlaces()
    {
        if (Environment.GetEnvironmentVariable("OGGIO_TEST_SQL") is not { Length: > 0 }) return;
        await using var server = await TestSqlServer.Create();
        var account = Guid.NewGuid();
        var family = new Household(new() { ["name"] = ["Maya"], ["child1-name"] = ["Leo"], ["child2-name"] = ["Ada"] });
        await using (var db = server.Db())
        {
            db.Add(new FamilyRow { Id = "home", Data = JsonSerializer.Serialize(family), Version = Guid.NewGuid() });
            db.Add(new AccountRow { Id = account, Subject = "s", Email = Maya.Email, Name = "Maya", HouseholdId = "home", CreatedAt = DateTimeOffset.UtcNow });
            db.AddRange(new ShareContactRow { Id = Guid.NewGuid(), AccountId = account, Member = "child1", Email = "leo@example.test" },
                new ShareContactRow { Id = Guid.NewGuid(), AccountId = account, Member = "child2", Email = "ada@example.test" });
            await db.SaveChangesAsync();
        }
        await using (var db = server.Db())
        {
            var store = new Households(db);
            await store.Find("home", default);
            await store.Save("home", family, new Dictionary<string, string> { ["child1"] = "child2", ["child2"] = "child1" }, default);
        }
        await using var after = server.Db();
        Assert.Equal(["child1 ada@example.test", "child2 leo@example.test"],
            (await after.ShareContacts.OrderBy(x => x.Member).ToListAsync()).Select(x => $"{x.Member} {x.Email}"));
    }

    [Fact]
    public async Task DeletingTheHouseholdForgetsTheFamilyAndKeepsOtherPeople()
    {
        await using var site = Site();
        using var maya = await SignedIn(site, Maya);
        using var omar = await SignedIn(site, Omar);
        foreach (var browser in new[] { maya, omar })
        {
            await Email(browser, "partner", "luca@example.test");
            await Add(browser, "Nonna Rosa", "rosa@example.test");
        }

        Assert.Equal(HttpStatusCode.NoContent, (await maya.DeleteAsync("/api/household")).StatusCode);

        Assert.Empty(await FamilyOf(maya));
        Assert.Equal(["Nonna Rosa rosa@example.test"], await PeopleOf(maya));
        Assert.Contains("Luca luca@example.test", await FamilyOf(omar));
        await using var db = site.Database();
        Assert.Equal(1, await db.ShareContacts.CountAsync(x => x.Member != null));
    }

    [Fact]
    public async Task DeletingTheAccountErasesItsContactsSharesAndOwnStops()
    {
        await using var site = Site();
        using var maya = await SignedIn(site, Maya);
        using var omar = await SignedIn(site, Omar, household: false);
        await Email(maya, "partner", "luca@example.test");
        await Add(maya, "Nonna Rosa", "rosa@example.test");
        await Add(omar, "Priya", "priya@example.test");
        await using var db = site.Database();
        var accounts = await db.Accounts.AsNoTracking().ToDictionaryAsync(x => x.Email, x => x.Id);
        foreach (var id in accounts.Values)
        {
            db.Add(new ShareRow { Id = Guid.NewGuid(), AccountId = id, Key = "k", Kind = "event", EventId = "e", State = "queued", Email = "q@example.test" });
            db.Add(new ShareStopRow { AddressHash = "one", AccountId = id, StoppedAt = site.Clock.GetUtcNow() });
        }
        // Someone who stopped every Oggio email keeps that choice, whoever leaves.
        db.Add(new ShareStopRow { AddressHash = "all", AccountId = Guid.Empty, StoppedAt = site.Clock.GetUtcNow() });
        await db.SaveChangesAsync();

        Assert.Equal(HttpStatusCode.NoContent, (await maya.DeleteAsync("/api/account")).StatusCode);

        var left = accounts[Omar.Email];
        Assert.Equal([left], await db.ShareContacts.Select(x => x.AccountId).ToListAsync());
        Assert.Equal([left], await db.Shares.AsNoTracking().Select(x => x.AccountId).ToListAsync());
        Assert.Equal(new[] { Guid.Empty, left }.Order(),
            (await db.ShareStops.AsNoTracking().Select(x => x.AccountId).ToListAsync()).Order());
    }

    [Fact]
    public async Task TheExportHoldsTheAccountsContactsAndNoOthers()
    {
        await using var site = Site();
        using var maya = await SignedIn(site, Maya);
        using var omar = await SignedIn(site, Omar, household: false);
        await Email(maya, "child2", "ada@example.test");
        await Add(maya, "Nonna Rosa", "rosa@example.test");
        await Add(omar, "Priya", "priya@example.test");
        await using var db = site.Database();
        var id = (await db.Accounts.SingleAsync(x => x.Email == Maya.Email)).Id;

        await using var scope = site.Services.CreateAsyncScope();
        var (_, content) = await scope.ServiceProvider.GetRequiredService<ExportBuilder>().Build(id, site.Clock.GetUtcNow(), default);

        var file = JsonDocument.Parse(content).RootElement;
        Assert.Equal(2, file.GetProperty("version").GetInt32());
        Assert.Contains("contacts:", file.GetProperty("about").GetString());
        Assert.Equal(["Ada ada@example.test True", "Nonna Rosa rosa@example.test False"],
            file.GetProperty("contacts").EnumerateArray().Select(x =>
                $"{x.GetProperty("name").GetString()} {x.GetProperty("email").GetString()} {x.GetProperty("family").GetBoolean()}"));
        Assert.DoesNotContain("priya@example.test", Encoding.UTF8.GetString(content));
    }

    [Fact]
    public async Task ContactsStayOutOfLogsTelemetryAndCachesAndAreLimited()
    {
        using var log = new LoggingTests.Capture();
        await using var site = Site(log: log);
        // No household, so the household limits cannot be what stops it.
        using var maya = await SignedIn(site, Maya, household: false);
        await Add(maya, "Rosalinda", "rosalinda@example.test");
        await Refused(maya.PostAsJsonAsync(People, new { name = "Rosalinda", email = "rosalinda@" }), "email", "Check the email address");
        using var read = await maya.GetAsync(People);
        Assert.True(read.Headers.CacheControl!.NoStore);
        Assert.Contains("Cookie", read.Headers.Vary);

        HttpStatusCode last = default;
        for (var i = 0; i < 61 && last != HttpStatusCode.TooManyRequests; i++)
        {
            using var response = await maya.DeleteAsync($"{People}/{Guid.NewGuid()}");
            last = response.StatusCode;
        }
        Assert.Equal(HttpStatusCode.TooManyRequests, last);
        Assert.DoesNotContain(log.Records, x => (x.Text + x.Exception).Contains("rosalinda", StringComparison.OrdinalIgnoreCase));
        Assert.DoesNotContain(log.Spans.SelectMany(x => x.TagObjects),
            x => x.Value?.ToString()?.Contains("rosalinda", StringComparison.OrdinalIgnoreCase) == true);
    }
}
