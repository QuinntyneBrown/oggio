// Acceptance Test
// Traces to: L2-377
// Description: The team adds photos to a restaurant, describes them, chooses a cover and removes them. Families see only a published restaurant's photos, from Oggio's own address.
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Oggio.Infrastructure;

namespace Oggio.Tests;

public sealed class RestaurantPhotoTests : IAsyncLifetime
{
    private const string Path = "/api/admin/restaurants";
    private readonly AdminApiTests.Site site = new();
    private HttpClient admin = null!;
    private HttpClient visitor = null!;
    private Guid restaurant;

    public async Task InitializeAsync()
    {
        admin = site.Browser();
        visitor = site.CreateClient();
        await site.SignIn(admin, "owner@example.org");
        var made = await admin.PostAsJsonAsync(Path, new
        {
            name = "Pasta Corner", cuisine = "Italian", summary = "Pasta for all.", address = "12 Elgin St", area = "Centretown",
            hours = new[] { new { weekday = 5, opens = "11:30", closes = "21:00" } }
        });
        restaurant = (await made.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();
    }

    public async Task DisposeAsync()
    {
        admin.Dispose();
        visitor.Dispose();
        await site.DisposeAsync();
    }

    private async Task<JsonElement> Upload(int width = 1600, int height = 900)
    {
        using var form = AdminApiTests.Form(AdminApiTests.Picture(width, height));
        var response = await admin.PostAsync($"{Path}/{restaurant}/photos", form);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return await response.Content.ReadFromJsonAsync<JsonElement>();
    }

    private static string[] Ids(JsonElement view) => [.. view.GetProperty("photos").EnumerateArray().Select(x => x.GetProperty("id").GetString()!)];

    private async Task<JsonElement> Change(string photo, object body) =>
        await (await admin.PutAsJsonAsync($"{Path}/{restaurant}/photos/{photo}", body)).Content.ReadFromJsonAsync<JsonElement>();

    // L2-387: the Admin list says how many photos each restaurant has, so one without can be found.
    [Fact]
    public async Task The_admin_list_counts_each_restaurants_photos()
    {
        async Task<int> Count() => (await admin.GetFromJsonAsync<JsonElement>(Path)).GetProperty("restaurants").EnumerateArray()
            .Single(x => x.GetProperty("id").GetGuid() == restaurant).GetProperty("photos").GetInt32();
        Assert.Equal(0, await Count());
        await Upload();
        await Upload();
        Assert.Equal(2, await Count());
    }

    // L2-376 criterion 4: a removed restaurant's pictures stay in the image catalogue, as an event's do.
    [Fact]
    public async Task Removing_a_restaurant_leaves_its_picture_bytes_in_the_catalogue()
    {
        var photo = Guid.Parse(Ids(await Upload())[0]);
        await using (var scope = site.Services.CreateAsyncScope())
            Assert.True(scope.ServiceProvider.GetRequiredService<FamilyDb>().AdminPhotos.Any(x => x.Id == photo));

        Assert.True((await admin.DeleteAsync($"{Path}/{restaurant}")).IsSuccessStatusCode);
        await using var after = site.Services.CreateAsyncScope();
        var db = after.ServiceProvider.GetRequiredService<FamilyDb>();
        Assert.False(db.RestaurantPhotos.Any(x => x.Id == photo));
        Assert.True(db.AdminPhotos.Any(x => x.Id == photo));
    }

    [Fact]
    public async Task The_first_upload_is_the_cover_and_a_later_choice_replaces_it()
    {
        var first = Ids(await Upload())[0];
        var view = await Upload();
        var second = Ids(view)[1];
        Assert.True(view.GetProperty("photos")[0].GetProperty("cover").GetBoolean());
        Assert.False(view.GetProperty("photos")[1].GetProperty("cover").GetBoolean());

        view = await Change(second, new { cover = true });
        Assert.Equal([false, true], view.GetProperty("photos").EnumerateArray().Select(x => x.GetProperty("cover").GetBoolean()));
        Assert.NotEqual(first, second);
        var row = (await admin.GetFromJsonAsync<JsonElement>("/api/admin/restaurants")).GetProperty("restaurants").EnumerateArray().Single(x => x.GetProperty("id").GetGuid() == restaurant);
        Assert.Equal("/api/admin/photos/" + second, row.GetProperty("cover").GetString());
    }

    [Fact]
    public async Task A_picture_that_breaks_the_rules_is_refused_and_nothing_is_kept()
    {
        using var form = AdminApiTests.Form(AdminApiTests.Picture(800, 400));
        var response = await admin.PostAsync($"{Path}/{restaurant}/photos", form);
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Empty((await admin.GetFromJsonAsync<JsonElement>($"{Path}/{restaurant}")).GetProperty("photos").EnumerateArray());
    }

    [Fact]
    public async Task A_published_restaurant_needs_alt_text_on_every_photo()
    {
        var photo = Ids(await Upload())[0];
        var refused = await admin.PostAsync($"{Path}/{restaurant}/publish", null);
        Assert.Equal(HttpStatusCode.Conflict, refused.StatusCode);
        Assert.Contains("photo alt text", (await refused.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("missing").EnumerateArray().Select(x => x.GetString()));

        await Change(photo, new { alt = "A plate of pasta on a patio table" });
        Assert.Equal(HttpStatusCode.OK, (await admin.PostAsync($"{Path}/{restaurant}/publish", null)).StatusCode);
    }

    [Fact]
    public async Task Families_see_a_published_restaurants_photos_from_oggios_own_address_and_nothing_before()
    {
        var photo = Ids(await Upload())[0];
        await Change(photo, new { alt = "A plate of pasta" });
        Assert.Equal(HttpStatusCode.NotFound, (await visitor.GetAsync($"/api/restaurants/pasta-corner/photos/{photo}")).StatusCode);
        await admin.PostAsync($"{Path}/{restaurant}/publish", null);

        var page = await visitor.GetFromJsonAsync<JsonElement>("/api/restaurants/pasta-corner");
        var picture = page.GetProperty("photos")[0];
        Assert.Equal($"/api/restaurants/pasta-corner/photos/{photo}", picture.GetProperty("src").GetString());
        Assert.Equal("A plate of pasta", picture.GetProperty("alt").GetString());
        Assert.False(picture.TryGetProperty("illustration", out _));
        var served = await visitor.GetAsync(picture.GetProperty("src").GetString());
        Assert.Equal(HttpStatusCode.OK, served.StatusCode);
        Assert.Equal("image/png", served.Content.Headers.ContentType!.MediaType);

        var list = await visitor.GetFromJsonAsync<JsonElement>("/api/restaurants");
        Assert.Equal(picture.GetProperty("src").GetString(), list.GetProperty("restaurants")[0].GetProperty("cover").GetProperty("src").GetString());
    }

    [Fact]
    public async Task A_restaurant_with_no_photo_can_still_be_published_and_has_no_cover()
    {
        Assert.Equal(HttpStatusCode.OK, (await admin.PostAsync($"{Path}/{restaurant}/publish", null)).StatusCode);
        var list = await visitor.GetFromJsonAsync<JsonElement>("/api/restaurants");
        Assert.False(list.GetProperty("restaurants")[0].TryGetProperty("cover", out var cover) && cover.ValueKind != JsonValueKind.Null);
    }

    [Fact]
    public async Task A_generated_photo_is_labelled_Illustration()
    {
        var photo = Ids(await Upload())[0];
        await Change(photo, new { alt = "A generated plate" });
        await using (var scope = site.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<FamilyDb>();
            db.RestaurantPhotos.Single().Origin = "generated";
            await db.SaveChangesAsync();
        }
        await admin.PostAsync($"{Path}/{restaurant}/publish", null);
        var page = await visitor.GetFromJsonAsync<JsonElement>("/api/restaurants/pasta-corner");
        Assert.True(page.GetProperty("photos")[0].GetProperty("illustration").GetBoolean());
    }

    [Fact]
    public async Task A_removed_photo_passes_the_cover_on_and_an_expired_draft_is_refused()
    {
        var first = Ids(await Upload())[0];
        var view = await Upload();
        var response = await admin.DeleteAsync($"{Path}/{restaurant}/photos/{first}");
        view = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Single(view.GetProperty("photos").EnumerateArray());
        Assert.True(view.GetProperty("photos")[0].GetProperty("cover").GetBoolean());

        var expired = await admin.PostAsJsonAsync($"{Path}/{restaurant}/photos/generated", new { imageId = Guid.NewGuid().ToString("N") });
        Assert.Equal(HttpStatusCode.Conflict, expired.StatusCode);
    }

    [Fact]
    public async Task Only_an_admin_changes_photos()
    {
        using var other = site.Browser();
        using var form = AdminApiTests.Form(AdminApiTests.Picture(1600, 900));
        Assert.Equal(HttpStatusCode.Unauthorized, (await other.PostAsync($"{Path}/{restaurant}/photos", form)).StatusCode);
    }
}
