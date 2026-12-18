// Acceptance Test
// Traces to: L2-104, L2-114, L2-119, L2-143, L2-144, L2-145, L2-150
// Description: Protect, validate and persist carousel drafts and their versioned change history.
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Oggio.Api;
using Oggio.Infrastructure;

namespace Oggio.Tests;

public class AdminCarouselTests
{
    private const string Path = "/api/admin/carousels";
    private const string Owner = "owner@example.org";
    private const string Accounts = "/api/admin/admins";
    private const string Concert = "charlie-brown-christmas";
    private static readonly Draft Original = new("editorial", "wide", "  On the water! ", "Try a swim", [Concert]);
    private record Draft(string Kind, string Size, string Title, string Note, string[] EventIds,
        string? Rule = null, string? Signal = null, string? ShowFrom = null, string? ShowUntil = null, int Version = 0);

    [Fact]
    public async Task UpgradeSeedsTheBookAndLeavesExistingEditorialDataAlone()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        await using var db = new FamilyDb(new DbContextOptionsBuilder<FamilyDb>().UseSqlite(connection).Options);
        await db.GetService<IMigrator>().MigrateAsync("20261215105700_Admin");
        var catalogue = await db.AdminDocuments.FindAsync("catalogue");
        catalogue!.Data = """{"DefaultId":"custom"}""";
        await db.SaveChangesAsync();
        await db.Database.MigrateAsync();
        db.ChangeTracker.Clear();
        Assert.Equal(catalogue.Data, (await db.AdminDocuments.FindAsync("catalogue"))!.Data);
        Assert.NotNull(await db.AdminDocuments.FindAsync("carousels"));
    }

    [Fact]
    public async Task OnlySignedInAdminsCanReadOrWriteOnTheAdminHost()
    {
        await using var site = new AdminApiTests.Site();
        using var browser = site.Browser();
        Assert.Equal(HttpStatusCode.Unauthorized, (await browser.GetAsync(Path)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await browser.PostAsJsonAsync(Path, new { })).StatusCode);
        await site.SignIn(browser, Owner);
        Assert.Equal(HttpStatusCode.NotFound, (await browser.GetAsync("https://oggio.ca" + Path)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await browser.PostAsJsonAsync("https://oggio.ca" + Path, new { })).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await browser.GetAsync(Path + "/" + Guid.NewGuid())).StatusCode);
        var read = await browser.GetAsync(Path);
        Assert.Equal(HttpStatusCode.OK, read.StatusCode);
        Assert.True(read.Headers.CacheControl?.NoStore);
        browser.DefaultRequestHeaders.Add("Origin", "https://oggio.ca");
        Assert.Equal(HttpStatusCode.Forbidden, (await browser.PostAsJsonAsync(Path, new { })).StatusCode);
        browser.DefaultRequestHeaders.Remove("Origin");
        browser.DefaultRequestHeaders.Remove("X-Oggio-Admin");
        Assert.Equal(HttpStatusCode.Forbidden, (await browser.PostAsJsonAsync(Path, new { })).StatusCode);
    }

    [Fact]
    public async Task BothRolesCanSaveDraftsAndHistorySurvivesRemovalAndStaleSaves()
    {
        await using var site = new AdminApiTests.Site(extend: b => b.UseSetting("Carousels:ApplyVisibilityRules", "true"));
        using var owner = site.Browser();
        await site.SignIn(owner, Owner);
        const string email = "editor@example.org";
        var invite = await owner.PostAsJsonAsync(Accounts, new { email, role = "Editor" });
        var member = Assert.Single((await invite.Content.ReadFromJsonAsync<AdminMember[]>())!, item => item.Pending);
        using var editor = site.Browser();
        await site.SignIn(editor, email);
        var response = await editor.PostAsJsonAsync(Path, Original);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.True(response.Headers.CacheControl?.NoStore);
        var created = await response.Content.ReadFromJsonAsync<JsonElement>();
        var url = Path + "/" + created.GetProperty("id").GetGuid();
        Assert.Equal("on-the-water", created.GetProperty("slug").GetString());
        Assert.Equal("On the water!", created.GetProperty("draft").GetProperty("title").GetString());
        Assert.Equal(1, created.GetProperty("draft").GetProperty("version").GetInt32());
        Assert.Equal(Concert, created.GetProperty("events")[0].GetProperty("id").GetString());
        var duplicate = await owner.PostAsJsonAsync(Path, Original);
        Assert.Equal("on-the-water-2", (await duplicate.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("slug").GetString());
        var changed = Original with { Version = 1, Title = "Music", EventIds = [] };
        var saved = await owner.PutAsJsonAsync(url, changed);
        Assert.Equal(HttpStatusCode.OK, saved.StatusCode);
        Assert.Equal(2, (await saved.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("draft").GetProperty("version").GetInt32());
        site.Clock.Advance(TimeSpan.FromMinutes(2));
        var stale = await editor.PutAsJsonAsync(url, changed with { Title = "Stale" });
        Assert.Equal(HttpStatusCode.Conflict, stale.StatusCode);
        Assert.Equal("Test Editor changed this carousel 2 minutes ago.",
            (await stale.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("detail").GetString());
        Assert.Equal(HttpStatusCode.OK, (await owner.DeleteAsync(Accounts + "/" + member.Id)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await editor.GetAsync(url)).StatusCode);
        var detail = await owner.GetFromJsonAsync<JsonElement>(url);
        Assert.Equal("on-the-water", detail.GetProperty("slug").GetString());
        Assert.Equal("Music", detail.GetProperty("draft").GetProperty("title").GetString());
        Assert.Equal(0, detail.GetProperty("events").GetArrayLength());
        var history = detail.GetProperty("history");
        Assert.Equal(2, history.GetArrayLength());
        Assert.Contains("Title", history[0].GetProperty("summary").GetString());
        Assert.Equal("Test Editor", history[1].GetProperty("actor").GetString());
        Assert.Equal(site.Clock.GetUtcNow().AddMinutes(-2), history[1].GetProperty("at").GetDateTimeOffset());
        var rows = (await owner.GetFromJsonAsync<JsonElement>(Path)).GetProperty("rows");
        Assert.Equal(2, rows.GetArrayLength());
        Assert.Equal("Music", rows[0].GetProperty("title").GetString());
        Assert.Equal("draft", rows[0].GetProperty("status").GetString());
        Assert.Equal("Needs 3 events", rows[0].GetProperty("issue").GetString());
        Assert.Equal(1, rows[1].GetProperty("eventCount").GetInt32());
    }

    [Fact]
    public async Task StaleDraftReportsTheNewerEditEvenWhenAChosenEventHasExpired()
    {
        await using var site = new AdminApiTests.Site();
        using var owner = site.Browser();
        await site.SignIn(owner, Owner);
        var events = await owner.GetFromJsonAsync<EventList>("/api/admin/events");
        var swimming = Assert.Single(events!.Events, e => e.Title == "Swimming");
        var original = Original with { EventIds = [swimming.Id] };
        var created = await owner.PostAsJsonAsync(Path, original);
        var url = Path + "/" + (await created.Content.ReadFromJsonAsync<CarouselDetail>())!.Id;

        site.Clock.Advance(TimeSpan.FromHours(4));
        var update = original with { Version = 1, Title = "Latest edit", EventIds = [] };
        Assert.Equal(HttpStatusCode.OK, (await owner.PutAsJsonAsync(url, update)).StatusCode);
        site.Clock.Advance(TimeSpan.FromMinutes(2));
        var stale = await owner.PutAsJsonAsync(url, original with { Version = 1 });
        Assert.Equal(HttpStatusCode.Conflict, stale.StatusCode);
        Assert.Equal("Test Editor changed this carousel 2 minutes ago.",
            (await stale.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("detail").GetString());

        var invalid = await owner.PutAsJsonAsync(url, original with { Version = 2 });
        Assert.Equal(HttpStatusCode.BadRequest, invalid.StatusCode);
        var saved = await owner.GetFromJsonAsync<CarouselDetail>(url);
        Assert.Equal("Latest edit", saved!.Draft.Title);
        Assert.Equal(2, saved.Draft.Version);
        Assert.Empty(saved.Draft.EventIds);
        Assert.Equal(2, saved.History.Length);
    }

    [Fact]
    public async Task ConcurrentWritersCannotOverwriteADraftOrLoseAnUnrelatedChange()
    {
        await using var site = new AdminApiTests.Site();
        using var owner = site.Browser();
        await site.SignIn(owner, Owner);
        var draft = Original with { EventIds = [] };
        var created = await Task.WhenAll(owner.PostAsJsonAsync(Path, draft), owner.PostAsJsonAsync(Path, draft));
        Assert.All(created, response => Assert.Equal(HttpStatusCode.Created, response.StatusCode));
        var first = await created[0].Content.ReadFromJsonAsync<JsonElement>();
        var second = await created[1].Content.ReadFromJsonAsync<JsonElement>();
        Assert.NotEqual(first.GetProperty("slug").GetString(), second.GetProperty("slug").GetString());
        var url = Path + "/" + first.GetProperty("id").GetGuid();
        var saves = await Task.WhenAll(
            owner.PutAsJsonAsync(url, draft with { Version = 1, Title = "First" }),
            owner.PutAsJsonAsync(url, draft with { Version = 1, Title = "Second" }));
        var winner = Assert.Single(saves, result => result.StatusCode == HttpStatusCode.OK);
        Assert.Single(saves, result => result.StatusCode == HttpStatusCode.Conflict);
        var saved = await winner.Content.ReadFromJsonAsync<JsonElement>();
        var read = await owner.GetFromJsonAsync<JsonElement>(url);
        Assert.Equal(saved.GetProperty("draft").GetProperty("title").GetString(),
            read.GetProperty("draft").GetProperty("title").GetString());
        Assert.Equal(2, read.GetProperty("draft").GetProperty("version").GetInt32());
        Assert.Equal(2, read.GetProperty("history").GetArrayLength());
        Assert.Equal(2, (await owner.GetFromJsonAsync<JsonElement>(Path)).GetProperty("rows").GetArrayLength());
    }

    [Fact]
    public async Task PickerOnlyOffersUpcomingPublishedEventsAndPreservesTheChosenOrder()
    {
        await using var site = new AdminApiTests.Site();
        using var owner = site.Browser();
        await site.SignIn(owner, Owner);
        var events = await owner.GetFromJsonAsync<JsonElement>(Path + "/events");
        Assert.Equal(2, events.GetArrayLength());
        Assert.Equal("Swimming", events[0].GetProperty("title").GetString());
        Assert.Equal(Concert, events[1].GetProperty("id").GetString());
        Assert.Equal("/images/charlie-brown-christmas.jpg", events[1].GetProperty("photo").GetString());
        var swimming = events[0].GetProperty("id").GetString()!;
        foreach (var term in new[] { "swim", "POOL", "example.org" })
        {
            var matches = await owner.GetFromJsonAsync<JsonElement>(Path + "/events?q=" + term);
            Assert.Equal(swimming, Assert.Single(matches.EnumerateArray()).GetProperty("id").GetString());
        }
        // A postal code moves where the drive starts. The sample household's reason stays put.
        int? Drive(JsonElement list) => list[0].GetProperty("facts").GetProperty("driveMinutes").GetInt32();
        var reason = events[0].GetProperty("facts").GetProperty("reason").GetString();
        var ottawa = await owner.GetFromJsonAsync<JsonElement>(Path + "/events?from=K1P%201J1");
        Assert.True(Drive(ottawa) > Drive(events) + 120);
        Assert.Equal(reason, ottawa[0].GetProperty("facts").GetProperty("reason").GetString());
        Assert.Equal(HttpStatusCode.BadRequest, (await owner.GetAsync(Path + "/events?from=Z9Z%209Z9")).StatusCode);
        var response = await owner.PostAsJsonAsync(Path, Original with { EventIds = [Concert, swimming] });
        var detail = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal([Concert, swimming], detail.GetProperty("events").EnumerateArray().Select(e => e.GetProperty("id").GetString()));
        site.Clock.Advance(TimeSpan.FromHours(6));
        detail = await owner.GetFromJsonAsync<JsonElement>(Path + "/" + detail.GetProperty("id").GetGuid());
        Assert.Equal(Concert, Assert.Single(detail.GetProperty("events").EnumerateArray()).GetProperty("id").GetString());
        Assert.Equal(1, detail.GetProperty("draft").GetProperty("eventIds").GetArrayLength());
        Assert.Equal(HttpStatusCode.BadRequest, (await owner.PostAsJsonAsync(Path, Original with { EventIds = [swimming] })).StatusCode);
    }

    [Fact]
    public async Task ServerChecksEveryFieldAndTheKindIsFixedAfterCreation()
    {
        await using var site = new AdminApiTests.Site();
        using var owner = site.Browser();
        await site.SignIn(owner, Owner);
        var events = await owner.GetFromJsonAsync<EventList>("/api/admin/events");
        var unpublished = Assert.Single(events!.Events, e => !e.Published);
        var automatic = Original with { Kind = "automatic", Rule = "free", EventIds = [] };
        var personal = Original with { Kind = "personal", Signal = "personInterest", Title = "{name} loves {interest}", EventIds = [] };
        var night = personal with { Signal = "aNightOut", Title = "A night out", Note = "Free {when}" };
        foreach (var request in new object[] {
            new { kind = "editorial", size = "wide", title = "Valid", eventIds = Array.Empty<string>(), note = "", status = "live" },
            Original with { Kind = "other" }, Original with { Size = "tall" }, Original with { Title = "  " },
            Original with { Title = new string('x', 41) }, Original with { Note = new string('x', 81) },
            Original with { ShowUntil = "2026-11-31" }, Original with { ShowFrom = "2026-12-13", ShowUntil = "2026-12-12" },
            Original with { EventIds = [Concert, Concert] }, Original with { EventIds = ["missing"] },
            Original with { EventIds = [unpublished.Id] }, Original with { EventIds = new string[31] },
            Original with { Rule = "free" }, Original with { Signal = "faith" }, Original with { Version = 1 },
            automatic with { Rule = "madeUp" }, automatic with { EventIds = [Concert] }, automatic with { Signal = "faith" },
            personal with { Title = "{name}" }, personal with { Signal = "madeUp" }, personal with { Note = "{other}" },
            personal with { Note = "{name" }, personal with { Title = "{name} {interest} {saved}" },
            personal with { Note = "{int{name}erest}" }, night with { Note = "" }
        })
        {
            var response = await owner.PostAsJsonAsync(Path, request);
            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
            Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        }
        Assert.Equal(0, (await owner.GetFromJsonAsync<JsonElement>(Path)).GetProperty("rows").GetArrayLength());
        foreach (var request in new[] { automatic, personal, night })
        {
            var response = await owner.PostAsJsonAsync(Path, request);
            Assert.Equal(HttpStatusCode.Created, response.StatusCode);
            var url = Path + "/" + (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();
            Assert.Equal(HttpStatusCode.BadRequest, (await owner.PutAsJsonAsync(url, Original with { Version = 1 })).StatusCode);
            Assert.Equal(HttpStatusCode.BadRequest, (await owner.PutAsJsonAsync(url, request with { Version = 1, Title = "" })).StatusCode);
            Assert.Equal(1, (await owner.GetFromJsonAsync<JsonElement>(url)).GetProperty("history").GetArrayLength());
        }
    }
}
