// Acceptance Test
// Traces to: L2-373, L2-374
// Description: An admin keeps restaurants: creates one, changes it, publishes it when it is complete, closes it and removes it. Others cannot write.
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace Oggio.Tests;

public sealed class AdminRestaurantTests : IAsyncLifetime
{
    private const string Path = "/api/admin/restaurants";
    private readonly AdminApiTests.Site site = new();
    private HttpClient admin = null!;

    public async Task InitializeAsync()
    {
        admin = site.Browser();
        await site.SignIn(admin, "owner@example.org");
    }

    public async Task DisposeAsync()
    {
        admin.Dispose();
        await site.DisposeAsync();
    }

    private static object Details(string name = "Pasta Corner", string? slug = null, int priceRange = 2, object[]? hours = null) => new
    {
        name, slug, cuisine = "Italian", summary = "Pasta for the whole table.", description = "A family place with a patio.",
        address = "12 Elgin St, Ottawa", latitude = 45.4215, longitude = -75.6972, area = "Centretown", timeZone = "America/Toronto",
        priceRange, website = "https://example.org/pasta", phone = "613-555-0100", bookingLink = "https://example.org/book",
        familyDetails = new[] { "kidsMenu", "highChairs", "patio" }, dietaryOptions = new[] { "vegetarian", "glutenFree" },
        hours = hours ?? [new { weekday = 5, opens = "11:30", closes = "21:00" }, new { weekday = 6, opens = "17:00", closes = "01:00" }]
    };

    private async Task<JsonElement> Created(object? details = null)
    {
        var response = await admin.PostAsJsonAsync(Path, details ?? Details());
        Assert.True(response.IsSuccessStatusCode, await response.Content.ReadAsStringAsync());
        return await response.Content.ReadFromJsonAsync<JsonElement>();
    }

    // L2-389 criterion 7: an owner turns restaurants in feeds on or off and sets how many.
    [Fact]
    public async Task An_admin_sets_how_many_restaurants_feeds_show_and_it_is_off_until_then()
    {
        var made = await Created();
        var id = made.GetProperty("id").GetGuid();
        Assert.True((await admin.PostAsync($"{Path}/{id}/publish", null)).IsSuccessStatusCode);
        using var visitor = site.CreateClient();
        Assert.Equal(0, (await admin.GetFromJsonAsync<JsonElement>($"{Path}/feed")).GetProperty("count").GetInt32());
        Assert.False((await visitor.GetFromJsonAsync<JsonElement>("/api/restaurants/feed")).GetProperty("enabled").GetBoolean());

        var saved = await admin.PutAsJsonAsync($"{Path}/feed", new { count = 3 });
        Assert.True(saved.IsSuccessStatusCode, await saved.Content.ReadAsStringAsync());
        var on = await visitor.GetFromJsonAsync<JsonElement>("/api/restaurants/feed");
        Assert.True(on.GetProperty("enabled").GetBoolean());
        Assert.Single(on.GetProperty("restaurants").EnumerateArray());

        Assert.Equal(HttpStatusCode.BadRequest, (await admin.PutAsJsonAsync($"{Path}/feed", new { count = 9 })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await admin.PutAsJsonAsync($"{Path}/feed", new { count = 0 })).StatusCode);
        Assert.False((await visitor.GetFromJsonAsync<JsonElement>("/api/restaurants/feed")).GetProperty("enabled").GetBoolean());
        Assert.False((await visitor.PutAsJsonAsync($"{Path}/feed", new { count = 2 })).IsSuccessStatusCode);
    }

    // L2-388 criterion 3: the form can ask whether a name is already listed at an address.
    [Fact]
    public async Task A_name_at_an_address_already_listed_is_found_whatever_its_case_and_spacing()
    {
        var made = await Created();
        var id = made.GetProperty("id").GetGuid();
        async Task<JsonElement> Ask(string name, string address, Guid? except = null) =>
            (await admin.GetFromJsonAsync<JsonElement>($"{Path}/listed?name={Uri.EscapeDataString(name)}&address={Uri.EscapeDataString(address)}" + (except is null ? "" : $"&except={except}"))).GetProperty("restaurant");

        var found = await Ask("  pasta   CORNER ", "12 elgin st, ottawa");
        Assert.Equal(id, found.GetProperty("id").GetGuid());
        Assert.Equal(JsonValueKind.Null, (await Ask("Pasta Corner", "99 Other St")).ValueKind);
        Assert.Equal(JsonValueKind.Null, (await Ask("Pasta Corner", "12 Elgin St, Ottawa", id)).ValueKind);
        Assert.Equal(JsonValueKind.Null, (await Ask("", "12 Elgin St, Ottawa")).ValueKind);
    }

    [Fact]
    public async Task A_new_restaurant_is_a_draft_with_every_detail_the_admin_gave()
    {
        var made = await Created();
        Assert.Equal("draft", made.GetProperty("status").GetString());
        Assert.Equal("pasta-corner", made.GetProperty("slug").GetString());

        var read = await admin.GetFromJsonAsync<JsonElement>($"{Path}/{made.GetProperty("id").GetGuid()}");
        Assert.Equal("Italian", read.GetProperty("cuisine").GetString());
        Assert.Equal(2, read.GetProperty("priceRange").GetInt32());
        Assert.Equal(["kidsMenu", "highChairs", "patio"], read.GetProperty("familyDetails").EnumerateArray().Select(x => x.GetString()));
        Assert.Equal(2, read.GetProperty("hours").GetArrayLength());
        Assert.Equal("01:00", read.GetProperty("hours")[1].GetProperty("closes").GetString());
        Assert.False(string.IsNullOrEmpty(read.GetProperty("updatedBy").GetString()));
    }

    [Fact]
    public async Task Changes_are_saved_and_the_list_shows_them_at_once()
    {
        var id = (await Created()).GetProperty("id").GetGuid();
        var saved = await admin.PutAsJsonAsync($"{Path}/{id}", Details(name: "Pasta Corner East"));
        Assert.Equal(HttpStatusCode.OK, saved.StatusCode);

        var list = await admin.GetFromJsonAsync<JsonElement>(Path);
        var row = list.GetProperty("restaurants").EnumerateArray().Single();
        Assert.Equal("Pasta Corner East", row.GetProperty("name").GetString());
        Assert.Equal("draft", row.GetProperty("status").GetString());
    }

    [Theory]
    [InlineData("")]
    [InlineData(null)]
    public async Task A_restaurant_needs_a_name(string? name)
    {
        var response = await admin.PostAsJsonAsync(Path, Details(name: name!));
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Empty((await admin.GetFromJsonAsync<JsonElement>(Path)).GetProperty("restaurants").EnumerateArray());
    }

    [Fact]
    public async Task Each_problem_is_named_and_nothing_is_saved()
    {
        var response = await admin.PostAsJsonAsync(Path, new
        {
            name = "Bad Bistro", priceRange = 5, website = "ftp://example.org", bookingLink = "javascript:alert(1)",
            hours = new object[] { new { weekday = 9, opens = "11:00", closes = "21:00" }, new { weekday = 1, opens = "10:00", closes = "10:00" },
                new { weekday = 2, opens = "10:00", closes = "14:00" }, new { weekday = 2, opens = "13:00", closes = "16:00" } }
        });
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problems = (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("problems").EnumerateArray()
            .Select(x => x.GetString()!).ToArray();
        Assert.True(problems.Length >= 5, string.Join("\n", problems));
        Assert.Empty((await admin.GetFromJsonAsync<JsonElement>(Path)).GetProperty("restaurants").EnumerateArray());
    }

    [Fact]
    public async Task A_slug_another_restaurant_uses_is_refused()
    {
        await Created();
        var response = await admin.PostAsJsonAsync(Path, Details(name: "Another Place", slug: "pasta-corner"));
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task A_draft_missing_details_cannot_be_published_and_the_answer_lists_them()
    {
        var thin = await admin.PostAsJsonAsync(Path, new { name = "Thin Place" });
        Assert.True(thin.IsSuccessStatusCode);
        var id = (await thin.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();

        var response = await admin.PostAsync($"{Path}/{id}/publish", null);
        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        var missing = (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("missing").EnumerateArray().Select(x => x.GetString()!).ToArray();
        Assert.Equal(["cuisine", "summary", "address", "area", "hours"], missing);
        Assert.Equal("draft", (await admin.GetFromJsonAsync<JsonElement>($"{Path}/{id}")).GetProperty("status").GetString());
    }

    [Fact]
    public async Task A_complete_restaurant_is_published_unpublished_closed_and_removed()
    {
        var id = (await Created()).GetProperty("id").GetGuid();
        Assert.Equal("published", await Status(id, "publish"));
        Assert.Equal("draft", await Status(id, "unpublish"));
        Assert.Equal("published", await Status(id, "publish"));
        Assert.Equal("closed", await Status(id, "close"));

        var removed = await admin.DeleteAsync($"{Path}/{id}");
        Assert.Equal(HttpStatusCode.NoContent, removed.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await admin.GetAsync($"{Path}/{id}")).StatusCode);
    }

    private async Task<string?> Status(Guid id, string action)
    {
        var response = await admin.PostAsync($"{Path}/{id}/{action}", null);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("status").GetString();
    }

    [Fact]
    public async Task People_who_are_not_signed_in_cannot_read_or_write()
    {
        using var visitor = site.Browser();
        Assert.Equal(HttpStatusCode.Unauthorized, (await visitor.GetAsync(Path)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await visitor.PostAsJsonAsync(Path, Details())).StatusCode);
    }

    [Fact]
    public async Task A_write_that_does_not_come_from_the_admin_app_is_refused()
    {
        // Signed in, but not from the admin app: a page on another site could send this request.
        admin.DefaultRequestHeaders.Remove("X-Oggio-Admin");
        Assert.Equal(HttpStatusCode.Forbidden, (await admin.PostAsJsonAsync(Path, Details())).StatusCode);
    }
}
