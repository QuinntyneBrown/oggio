// Acceptance Test
// Traces to: L2-391, L2-392, L2-396
// Description: Staff tag events, restaurants and films through the Admin API and find them by tag. No public answer holds a tag.
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Oggio.Domain;
using Oggio.Infrastructure;
using Oggio.Infrastructure.Discovery;

namespace Oggio.Tests;

public sealed class AdminTagTests : IAsyncLifetime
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

    private async Task<string[]> Put(string kind, object id, params string[] tags)
    {
        var response = await admin.PutAsJsonAsync($"{Tags}/{kind}/{id}", new { tags });
        Assert.True(response.IsSuccessStatusCode, await response.Content.ReadAsStringAsync());
        return Strings((await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("tags"));
    }

    private static string[] Strings(JsonElement list) => [.. list.EnumerateArray().Select(x => x.GetString()!)];

    private async Task<(string Kind, string Id, string Title)[]> Items(string query)
    {
        var found = await admin.GetFromJsonAsync<JsonElement>($"{Tags}/items{query}");
        return [.. found.GetProperty("items").EnumerateArray().Select(x =>
            (x.GetProperty("kind").GetString()!, x.GetProperty("id").GetString()!, x.GetProperty("title").GetString()!))];
    }

    // An installation whose SQL grants are not yet applied cannot read the tags table (docs/deployment.md). Until
    // the first tag is stored nothing reads it, so every list keeps working.
    [Fact]
    public async Task Nothing_reads_the_tags_table_before_the_first_tag_is_stored()
    {
        using (var scope = site.Services.CreateScope())
            await scope.ServiceProvider.GetRequiredService<FamilyDb>().Database.ExecuteSqlRawAsync("ALTER TABLE ItemTags RENAME TO ItemTagsAway");
        foreach (var path in new[] { "/api/admin/events", "/api/admin/restaurants", Tags, Tags + "/items", $"{Tags}/restaurant/{pasta}" })
        {
            var response = await admin.GetAsync(path);
            Assert.True(response.IsSuccessStatusCode, path + " " + (int)response.StatusCode);
        }
        using (var scope = site.Services.CreateScope())
            Assert.Equal(0, await scope.ServiceProvider.GetRequiredService<ItemTagStore>().Erase(
                scope.ServiceProvider.GetRequiredService<Oggio.Application.IListings>(), default));
    }

    // L2-391 criteria 1 to 3, L2-392 criteria 1 and 2.
    [Fact]
    public async Task A_tag_is_tidied_kept_in_its_first_spelling_and_counted_by_kind()
    {
        Assert.Equal(["Date Night", "18+"], await Put("event", swimming, "  Date   Night ", "18+", "date night"));
        // The same tag in another case is the same tag, in the spelling first stored.
        Assert.Equal(["Date Night", "Hidden gem"], await Put("restaurant", pasta, "DATE NIGHT", "Hidden gem"));
        Assert.Equal(["Date Night"], await Put("film", Film, "date night"));

        var inUse = (await admin.GetFromJsonAsync<JsonElement>(Tags)).GetProperty("tags").EnumerateArray().ToArray();
        Assert.Equal(["Date Night", "18+", "Hidden gem"], inUse.Select(x => x.GetProperty("tag").GetString()));
        Assert.Equal((1, 1, 1, 3), (inUse[0].GetProperty("events").GetInt32(), inUse[0].GetProperty("restaurants").GetInt32(),
            inUse[0].GetProperty("films").GetInt32(), inUse[0].GetProperty("total").GetInt32()));

        // Replacing with fewer removes the rest, and an empty list removes them all.
        Assert.Equal(["18+"], await Put("event", swimming, "18+"));
        Assert.Empty(await Put("film", Film));
        inUse = (await admin.GetFromJsonAsync<JsonElement>(Tags)).GetProperty("tags").EnumerateArray().ToArray();
        Assert.Equal(["18+", "Date Night", "Hidden gem"], inUse.Select(x => x.GetProperty("tag").GetString()));
    }

    // L2-392 criteria 2 and 3.
    [Theory]
    [InlineData("", "Enter a tag.")]
    [InlineData("   ", "Enter a tag.")]
    [InlineData("one, two", "A tag can’t contain a comma or a line break.")]
    [InlineData("one\ntwo", "A tag can’t contain a comma or a line break.")]
    [InlineData("0123456789012345678901234567890123456789012345678901234567890", "Keep a tag to 60 characters.")]
    public async Task A_tag_that_breaks_a_rule_stores_nothing(string tag, string message)
    {
        await Put("event", swimming, "Kept");
        var refused = await admin.PutAsJsonAsync($"{Tags}/event/{swimming}", new { tags = new[] { "Fine", tag } });
        Assert.Equal(HttpStatusCode.BadRequest, refused.StatusCode);
        Assert.Equal([message], Strings((await refused.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("problems")));
        Assert.Equal([("event", swimming, "Swimming")], await Items("?tag=Kept"));
        Assert.Empty(await Items("?tag=Fine"));
    }

    [Fact]
    public async Task Sixty_characters_fit_and_an_unknown_item_or_a_stranger_is_refused()
    {
        var longest = new string('a', 60);
        Assert.Equal([longest], await Put("restaurant", pasta, longest));

        foreach (var path in new[] { "event/nope", $"restaurant/{Guid.NewGuid()}", "restaurant/nope", "film/7", "film/nope", $"place/{pasta}" })
            Assert.Equal(HttpStatusCode.NotFound, (await admin.PutAsJsonAsync($"{Tags}/{path}", new { tags = new[] { "X" } })).StatusCode);
        Assert.Empty(await Items("?tag=X"));

        using var forged = site.CreateClient(new() { BaseAddress = new Uri("https://admin.oggio.ca"), AllowAutoRedirect = false });
        Assert.Equal(HttpStatusCode.Unauthorized, (await forged.GetAsync(Tags)).StatusCode);
        // A signed-in page that does not send the Admin write header cannot change tags.
        await site.SignIn(forged, "owner@example.org");
        Assert.Equal(HttpStatusCode.Forbidden, (await forged.PutAsJsonAsync($"{Tags}/event/{swimming}", new { tags = new[] { "X" } })).StatusCode);
        // The public host has no tags at all.
        using var visitor = site.CreateClient();
        Assert.NotEqual(HttpStatusCode.OK, (await visitor.GetAsync(Tags)).StatusCode);
    }

    // L2-392 criterion 4.
    [Fact]
    public async Task Items_are_found_by_all_any_and_without_across_the_three_kinds()
    {
        await Put("event", swimming, "Date Night", "18+");
        await Put("event", music, "Rainy day");
        await Put("restaurant", pasta, "Date Night", "Rainy day");
        await Put("film", Film, "date night", "18+");

        Assert.Equal([("event", swimming, "Swimming"), ("restaurant", pasta.ToString(), "Pasta Corner"), ("film", Film.ToString(), "The Kite Makers")],
            await Items("?tag=date%20night"));
        Assert.Equal(["Swimming", "The Kite Makers"], (await Items("?tag=Date%20Night&tag=18%2B")).Select(x => x.Title));
        Assert.Equal(["Swimming", "The Kite Makers"], (await Items("?tag=Date%20Night&tag=18%2B&match=all")).Select(x => x.Title));
        Assert.Equal(["Music", "Swimming", "Pasta Corner", "The Kite Makers"], (await Items("?tag=Rainy%20day&tag=18%2B&match=any")).Select(x => x.Title));
        Assert.Equal(["Pasta Corner"], (await Items("?tag=Date%20Night&without=18%2B")).Select(x => x.Title));
        // With no tag asked for, everything tagged is listed, less what is left out.
        Assert.Equal(4, (await Items("")).Length);
        Assert.Equal(["Music", "Pasta Corner"], (await Items("?without=18%2B")).Select(x => x.Title));
        // A tag nothing carries finds nothing and is no error.
        Assert.Empty(await Items("?tag=Nobody"));
        Assert.Empty(await Items("?tag=Date%20Night&tag=Nobody"));

        var film = (await admin.GetFromJsonAsync<JsonElement>($"{Tags}/items?tag=18%2B")).GetProperty("items").EnumerateArray().Last();
        Assert.Equal("/images/kite.jpg", film.GetProperty("picture").GetString());
        Assert.Equal(["Date Night", "18+"], Strings(film.GetProperty("tags")));
        Assert.StartsWith("G · 1h 28m · ", film.GetProperty("line").GetString());
    }

    // L2-392 criterion 5.
    [Fact]
    public async Task The_lists_Admin_already_reads_carry_each_items_tags()
    {
        await Put("event", swimming, "Date Night");
        await Put("restaurant", pasta, "Hidden gem");
        await Put("film", Film, "Rainy day");

        var events = await admin.GetFromJsonAsync<JsonElement>("/api/admin/events");
        Assert.Equal(["Date Night"], Strings(events.GetProperty("facts").GetProperty(swimming).GetProperty("tags")));
        Assert.Empty(Strings(events.GetProperty("facts").GetProperty(music).GetProperty("tags")));
        var row = (await admin.GetFromJsonAsync<JsonElement>("/api/admin/restaurants")).GetProperty("restaurants").EnumerateArray().Single();
        Assert.Equal(["Hidden gem"], Strings(row.GetProperty("tags")));
        // L2-396 criterion 4: the event picker of a carousel and of the home page reads the same tags.
        var picker = (await admin.GetFromJsonAsync<JsonElement>("/api/admin/carousels/events")).EnumerateArray().ToArray();
        JsonElement Picked(string id) => picker.First(e => e.GetProperty("id").GetString() == id).GetProperty("facts").GetProperty("tags");
        Assert.Equal(["Date Night"], Strings(Picked(swimming)));
        // An untagged event carries an empty list.
        Assert.All(picker.Where(e => e.GetProperty("id").GetString() != swimming), e => Assert.Empty(Strings(e.GetProperty("facts").GetProperty("tags"))));
        var films = await admin.GetFromJsonAsync<JsonElement>("/api/admin/films");
        Assert.Equal(["Rainy day"], Strings(films.GetProperty("tags").GetProperty(Film.ToString())));
    }

    // L2-391 criteria 4 and 5.
    [Fact]
    public async Task Tags_stay_through_an_edit_and_go_with_a_removed_restaurant()
    {
        await Put("restaurant", pasta, "Date Night");
        await Put("event", swimming, "Date Night");
        var edited = await admin.PutAsJsonAsync($"/api/admin/restaurants/{pasta}", new
        {
            name = "Pasta Place", cuisine = "Italian", summary = "Pasta.", description = "A family place.", address = "12 Elgin St, Ottawa",
            latitude = 45.4215, longitude = -75.6972, area = "Centretown", timeZone = "America/Toronto", priceRange = 2,
            hours = new[] { new { weekday = 5, opens = "11:30", closes = "21:00" } }
        });
        Assert.True(edited.IsSuccessStatusCode, await edited.Content.ReadAsStringAsync());
        Assert.Equal(["Swimming", "Pasta Place"], (await Items("?tag=Date%20Night")).Select(x => x.Title));

        Assert.True((await admin.DeleteAsync($"/api/admin/restaurants/{pasta}")).IsSuccessStatusCode);
        Assert.Equal(["Swimming"], (await Items("?tag=Date%20Night")).Select(x => x.Title));
        using var scope = site.Services.CreateScope();
        Assert.False(await scope.ServiceProvider.GetRequiredService<FamilyDb>().ItemTags.AnyAsync(x => x.Kind == "restaurant"));
    }

    // L2-391 criterion 5, L2-392 criterion 6.
    [Fact]
    public async Task The_daily_clean_up_erases_the_tags_of_events_and_restaurants_that_are_gone()
    {
        using var scope = site.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<FamilyDb>();
        var store = new ItemTagStore(db, site.Clock);
        var now = site.Clock.GetUtcNow();
        var kept = new Listing("Skating", now.AddHours(3), now.AddHours(4), "Rink", 43.65, -79.38, "https://example.org", 0, 0, 120, ["Skating"], now);
        var live = Verification.EventId(kept);
        await store.Replace(TagRules.Event, live, ["Date Night"], "Owner", default);
        await store.Replace(TagRules.Event, new string('0', 64), ["Date Night"], "Owner", default);
        await store.Replace(TagRules.Restaurant, ItemTagStore.Id(Guid.NewGuid()), ["Date Night"], "Owner", default);
        await store.Replace(TagRules.Restaurant, ItemTagStore.Id(pasta), ["Date Night"], "Owner", default);
        await store.Replace(TagRules.Film, "4101", ["Date Night"], "Owner", default);
        var before = await store.Revision(default);

        // With no events at all nothing is erased for events, so a store that failed to answer cannot empty the tags.
        Assert.Equal(1, await store.Erase(new StoredListings(), default));
        Assert.Equal(1, await store.Erase(new StoredListings(kept), default));
        Assert.NotEqual(before, await store.Revision(default));
        Assert.Equal([(TagRules.Event, live), (TagRules.Film, "4101"), (TagRules.Restaurant, ItemTagStore.Id(pasta))],
            (await db.ItemTags.AsNoTracking().ToListAsync()).Select(row => (row.Kind, row.ItemId)).Order());
        Assert.Equal(0, await store.Erase(new StoredListings(kept), default));
    }

    // L2-391 criterion 6.
    [Fact]
    public async Task No_public_answer_holds_a_tag()
    {
        await Put("event", swimming, "Zebra-crossing-tag");
        await Put("restaurant", pasta, "Zebra-crossing-tag");
        await Put("film", Film, "Zebra-crossing-tag");
        Assert.True((await admin.PostAsync($"/api/admin/restaurants/{pasta}/publish", null)).IsSuccessStatusCode);

        using var visitor = site.CreateClient();
        foreach (var path in new[] { "/api/events/" + swimming[..16], "/api/restaurants", "/api/restaurants/pasta-corner", "/api/restaurants/feed", "/api/events", "/api/collections" })
        {
            var body = await (await visitor.GetAsync(path)).Content.ReadAsStringAsync();
            Assert.DoesNotContain("Zebra", body, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("\"tags\"", body, StringComparison.OrdinalIgnoreCase);
        }
    }
}
