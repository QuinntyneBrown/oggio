// Acceptance Test
// Traces to: L2-398, L2-399, L2-400
// Description: Staff rename, merge and delete a tag on every item at once, and give a tag a colour and a meaning, through the Admin API.
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Oggio.Domain;
using Oggio.Infrastructure;
using Oggio.Infrastructure.Discovery;

namespace Oggio.Tests;

public sealed class AdminTagManageTests : IAsyncLifetime
{
    private const string Tags = "/api/admin/tags";
    private readonly AdminApiTests.Site site = new();
    private HttpClient admin = null!;
    private string swimming = "", music = "";
    private Guid pasta;
    private const int Film = 4101;

    public async Task InitializeAsync()
    {
        admin = site.Browser();
        await site.SignIn(admin, "owner@example.org");
        var events = (await admin.GetFromJsonAsync<JsonElement>("/api/admin/events")).GetProperty("events").EnumerateArray().ToArray();
        string Id(string title) => events.First(e => e.GetProperty("title").GetString() == title).GetProperty("id").GetString()!;
        (swimming, music) = (Id("Swimming"), Id("Music"));
        var made = await admin.PostAsJsonAsync("/api/admin/restaurants", new
        {
            name = "Pasta Corner", cuisine = "Italian", summary = "Pasta for the whole table.", description = "A family place.",
            address = "12 Elgin St, Ottawa", latitude = 45.4215, longitude = -75.6972, area = "Centretown", timeZone = "America/Toronto",
            priceRange = 2, hours = new[] { new { weekday = 5, opens = "11:30", closes = "21:00" } }
        });
        Assert.True(made.IsSuccessStatusCode, await made.Content.ReadAsStringAsync());
        pasta = (await made.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();
        using var scope = site.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<FamilyDb>();
        var day = DateOnly.FromDateTime(site.Clock.GetUtcNow().UtcDateTime).AddDays(5);
        db.Add(new AdminDocument
        {
            Id = FeedStore.FilmKey, Data = JsonSerializer.Serialize(new FilmCatalogue(site.Clock.GetUtcNow(), new(),
                [new Film(Film, "The Kite Makers", "G", 88, day, "/images/kite.jpg", "Family", "Two friends build a kite.")], FilmCatalogue.Horizon))
        });
        await db.SaveChangesAsync();
    }

    public async Task DisposeAsync()
    {
        admin.Dispose();
        await site.DisposeAsync();
    }

    private async Task Put(string kind, object id, params string[] tags) =>
        Assert.True((await admin.PutAsJsonAsync($"{Tags}/{kind}/{id}", new { tags })).IsSuccessStatusCode);

    private async Task<string[]> Of(string kind, object id) =>
        [.. (await admin.GetFromJsonAsync<JsonElement>($"{Tags}/{kind}/{id}")).GetProperty("tags").EnumerateArray().Select(x => x.GetString()!)];

    private async Task<JsonElement[]> InUse() => [.. (await admin.GetFromJsonAsync<JsonElement>(Tags)).GetProperty("tags").EnumerateArray()];

    private async Task<JsonElement> Tag(string name) => (await InUse()).Single(x => x.GetProperty("tag").GetString() == name);

    private async Task<Guid?> Revision()
    {
        using var scope = site.Services.CreateScope();
        return await scope.ServiceProvider.GetRequiredService<ItemTagStore>().Revision(CancellationToken.None);
    }

    private static async Task<string> Problem(HttpResponseMessage response) =>
        (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("problems")[0].GetString()!;

    // L2-398 criterion 2, L2-400 criteria 1 and 4: each tag in use comes with its colour, meaning and who first added it.
    [Fact]
    public async Task Each_tag_in_use_carries_its_colour_meaning_and_who_first_added_it()
    {
        await Put("event", swimming, "Date Night");
        site.Clock.Advance(TimeSpan.FromMinutes(1));
        await Put("restaurant", pasta, "date night", "Hidden gem");

        var date = await Tag("Date Night");
        Assert.Equal("sand", date.GetProperty("colour").GetString());
        Assert.Equal("", date.GetProperty("meaning").GetString());
        Assert.False(string.IsNullOrEmpty(date.GetProperty("addedBy").GetString()));
        var first = date.GetProperty("addedAt").GetDateTimeOffset();
        Assert.True(first < (await Tag("Hidden gem")).GetProperty("addedAt").GetDateTimeOffset());

        var styled = await admin.PutAsJsonAsync($"{Tags}/styles", new { tag = "DATE NIGHT", colour = "rose", meaning = "  Good for parents on a night off.  " });
        Assert.True(styled.IsSuccessStatusCode, await styled.Content.ReadAsStringAsync());
        date = (await styled.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("tags").EnumerateArray().Single(x => x.GetProperty("tag").GetString() == "Date Night");
        Assert.Equal(("rose", "Good for parents on a night off."), (date.GetProperty("colour").GetString(), date.GetProperty("meaning").GetString()));
        Assert.Equal("sand", (await Tag("Hidden gem")).GetProperty("colour").GetString());
    }

    // L2-400 criterion 4 and L2-399 criterion 6: an unknown colour, a long meaning or a tag nobody carries change nothing.
    [Fact]
    public async Task A_style_that_breaks_a_rule_or_names_a_tag_nobody_carries_is_refused()
    {
        await Put("event", swimming, "Rainy day");
        var colour = await admin.PutAsJsonAsync($"{Tags}/styles", new { tag = "Rainy day", colour = "purple", meaning = "" });
        Assert.Equal(HttpStatusCode.BadRequest, colour.StatusCode);
        Assert.Equal("Choose one of the six colours.", await Problem(colour));
        var meaning = await admin.PutAsJsonAsync($"{Tags}/styles", new { tag = "Rainy day", colour = "sky", meaning = new string('a', 201) });
        Assert.Equal(HttpStatusCode.BadRequest, meaning.StatusCode);
        Assert.Equal("Keep what it means to 200 characters.", await Problem(meaning));
        var nobody = await admin.PutAsJsonAsync($"{Tags}/styles", new { tag = "Sunny", colour = "sun", meaning = "" });
        Assert.Equal(HttpStatusCode.NotFound, nobody.StatusCode);
        Assert.Equal("Nobody uses “Sunny” any more.", await Problem(nobody));
        Assert.Equal("sand", (await Tag("Rainy day")).GetProperty("colour").GetString());
    }

    // L2-399 criteria 2 and 5, L2-400 criterion 4: a rename moves the tag on every item, with its colour, in one change.
    [Fact]
    public async Task A_rename_moves_the_tag_on_every_item_with_its_colour()
    {
        await Put("event", swimming, "Date night", "18+");
        await Put("restaurant", pasta, "date night");
        await Put("film", Film, "Date night");
        Assert.True((await admin.PutAsJsonAsync($"{Tags}/styles", new { tag = "Date night", colour = "rose", meaning = "Parents out." })).IsSuccessStatusCode);
        var before = await Revision();

        var renamed = await admin.PostAsJsonAsync($"{Tags}/rename", new { from = "date night", to = "  Evening   out " });
        Assert.True(renamed.IsSuccessStatusCode, await renamed.Content.ReadAsStringAsync());
        Assert.Equal(["Evening out", "18+"], await Of("event", swimming));
        Assert.Equal(["Evening out"], await Of("restaurant", pasta));
        Assert.Equal(["Evening out"], await Of("film", Film));
        var moved = await Tag("Evening out");
        Assert.Equal(("rose", "Parents out.", 3), (moved.GetProperty("colour").GetString(), moved.GetProperty("meaning").GetString(), moved.GetProperty("total").GetInt32()));
        Assert.DoesNotContain(await InUse(), x => x.GetProperty("tag").GetString() == "Date night");
        Assert.NotEqual(before, await Revision());

        // A change of letter case alone renames it too, and keeps the colour.
        Assert.True((await admin.PostAsJsonAsync($"{Tags}/rename", new { from = "Evening out", to = "Evening Out" })).IsSuccessStatusCode);
        Assert.Equal(["Evening Out", "18+"], await Of("event", swimming));
        Assert.Equal("rose", (await Tag("Evening Out")).GetProperty("colour").GetString());
    }

    // L2-399 criteria 2 and 3, L2-400 criterion 4: renaming to a tag in use merges them, once per item, keeping the target's colour.
    [Fact]
    public async Task Renaming_to_a_tag_in_use_merges_them_and_keeps_the_target_colour()
    {
        await Put("event", swimming, "Hidden gem", "New and exciting");
        await Put("event", music, "Hidden gem");
        await Put("restaurant", pasta, "New and exciting");
        Assert.True((await admin.PutAsJsonAsync($"{Tags}/styles", new { tag = "Hidden gem", colour = "leaf", meaning = "Small." })).IsSuccessStatusCode);
        Assert.True((await admin.PutAsJsonAsync($"{Tags}/styles", new { tag = "New and exciting", colour = "sun", meaning = "New." })).IsSuccessStatusCode);

        var merged = await admin.PostAsJsonAsync($"{Tags}/rename", new { from = "Hidden gem", to = "new and exciting" });
        Assert.True(merged.IsSuccessStatusCode, await merged.Content.ReadAsStringAsync());
        Assert.Equal(["New and exciting"], await Of("event", swimming));
        Assert.Equal(["New and exciting"], await Of("event", music));
        var into = await Tag("New and exciting");
        Assert.Equal(("sun", "New.", 3), (into.GetProperty("colour").GetString(), into.GetProperty("meaning").GetString(), into.GetProperty("total").GetInt32()));
        Assert.Single(await InUse());

        // The merged tag's colour is forgotten: used again, it starts as Sand.
        await Put("film", Film, "Hidden gem");
        Assert.Equal("sand", (await Tag("Hidden gem")).GetProperty("colour").GetString());
    }

    // L2-399 criteria 4 and 5, L2-400 criterion 4: a delete takes the tag off every item and forgets its colour.
    [Fact]
    public async Task A_delete_takes_the_tag_off_every_item_and_forgets_its_colour()
    {
        await Put("event", swimming, "Expensive", "18+");
        await Put("restaurant", pasta, "Expensive");
        Assert.True((await admin.PutAsJsonAsync($"{Tags}/styles", new { tag = "Expensive", colour = "ink", meaning = "Costs." })).IsSuccessStatusCode);
        var before = await Revision();

        var deleted = await admin.PostAsJsonAsync($"{Tags}/delete", new { tag = "EXPENSIVE" });
        Assert.True(deleted.IsSuccessStatusCode, await deleted.Content.ReadAsStringAsync());
        Assert.Equal(["18+"], await Of("event", swimming));
        Assert.Empty(await Of("restaurant", pasta));
        Assert.Equal(["18+"], (await deleted.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("tags").EnumerateArray().Select(x => x.GetProperty("tag").GetString()));
        Assert.NotEqual(before, await Revision());

        await Put("film", Film, "Expensive");
        Assert.Equal(("sand", ""), ((await Tag("Expensive")).GetProperty("colour").GetString(), (await Tag("Expensive")).GetProperty("meaning").GetString()));
    }

    // L2-399 criterion 6: a new name that breaks a rule, or a tag nobody carries, changes nothing.
    [Theory]
    [InlineData("", "Enter a tag.")]
    [InlineData("one, two", "A tag can’t contain a comma or a line break.")]
    [InlineData("0123456789012345678901234567890123456789012345678901234567890", "Keep a tag to 60 characters.")]
    public async Task A_rename_that_breaks_a_rule_changes_nothing(string to, string message)
    {
        await Put("event", swimming, "Kept");
        var refused = await admin.PostAsJsonAsync($"{Tags}/rename", new { from = "Kept", to });
        Assert.Equal(HttpStatusCode.BadRequest, refused.StatusCode);
        Assert.Equal(message, await Problem(refused));
        Assert.Equal(["Kept"], await Of("event", swimming));
    }

    [Fact]
    public async Task A_tag_nobody_carries_cannot_be_renamed_or_deleted_and_a_stranger_cannot_change_tags()
    {
        await Put("event", swimming, "Kept");
        foreach (var (path, body) in new (string, object)[] { ("rename", new { from = "Gone", to = "Kept" }), ("delete", new { tag = "Gone" }) })
        {
            var refused = await admin.PostAsJsonAsync($"{Tags}/{path}", body);
            Assert.Equal(HttpStatusCode.NotFound, refused.StatusCode);
            Assert.Equal("Nobody uses “Gone” any more.", await Problem(refused));
        }
        Assert.Equal(["Kept"], await Of("event", swimming));

        using var forged = site.CreateClient(new() { BaseAddress = new Uri("https://admin.oggio.ca"), AllowAutoRedirect = false });
        await site.SignIn(forged, "owner@example.org");
        Assert.Equal(HttpStatusCode.Forbidden, (await forged.PostAsJsonAsync($"{Tags}/delete", new { tag = "Kept" })).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await forged.PutAsJsonAsync($"{Tags}/styles", new { tag = "Kept", colour = "sun", meaning = "" })).StatusCode);
        Assert.Equal(["Kept"], await Of("event", swimming));
    }

    // An installation whose grants for TagStyles are not applied yet keeps listing, renaming and deleting tags until
    // the first colour or meaning is saved (docs/deployment.md).
    [Fact]
    public async Task Nothing_reads_the_styles_table_before_the_first_style_is_saved()
    {
        await Put("event", swimming, "Kept", "Gone");
        using (var scope = site.Services.CreateScope())
            await scope.ServiceProvider.GetRequiredService<FamilyDb>().Database.ExecuteSqlRawAsync("ALTER TABLE TagStyles RENAME TO TagStylesAway");
        Assert.Equal("sand", (await Tag("Kept")).GetProperty("colour").GetString());
        Assert.True((await admin.PostAsJsonAsync($"{Tags}/rename", new { from = "Kept", to = "Still kept" })).IsSuccessStatusCode);
        Assert.True((await admin.PostAsJsonAsync($"{Tags}/delete", new { tag = "Gone" })).IsSuccessStatusCode);
        Assert.Equal(["Still kept"], await Of("event", swimming));
    }

    // L2-400 criterion 5: no colour or meaning reaches a public answer.
    [Fact]
    public async Task No_public_answer_holds_a_colour_or_a_meaning()
    {
        await Put("restaurant", pasta, "Zebra");
        Assert.True((await admin.PutAsJsonAsync($"{Tags}/styles", new { tag = "Zebra", colour = "rose", meaning = "Okapi-stripes-meaning" })).IsSuccessStatusCode);
        Assert.True((await admin.PostAsync($"/api/admin/restaurants/{pasta}/publish", null)).IsSuccessStatusCode);
        using var visitor = site.CreateClient();
        foreach (var path in new[] { "/api/restaurants", "/api/restaurants/pasta-corner", "/api/restaurants/feed", "/api/events" })
        {
            var body = await (await visitor.GetAsync(path)).Content.ReadAsStringAsync();
            Assert.DoesNotContain("Okapi", body, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("\"colour\"", body, StringComparison.OrdinalIgnoreCase);
        }
    }
}
