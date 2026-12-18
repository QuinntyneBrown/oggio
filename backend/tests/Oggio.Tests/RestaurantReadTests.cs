// Acceptance Test
// Traces to: L2-375, L2-376
// Description: Anyone reads published restaurants by area and filters, opens one by its link, and never sees a draft or a closed restaurant.
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Oggio.Domain;
using Oggio.Infrastructure;

namespace Oggio.Tests;

public sealed class RestaurantReadTests : IAsyncLifetime
{
    private readonly AdminApiTests.Site site = new();
    private HttpClient visitor = null!;

    // The site's clock stands at Friday 18 December 2026, 16:30 in Toronto.
    public async Task InitializeAsync()
    {
        visitor = site.CreateClient();
        await using var scope = site.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<FamilyDb>();
        db.Restaurants.AddRange(
            Row("Pasta Corner", "Italian", 2, "Centretown", RestaurantRules.Published, new OpeningPeriod(5, "11:30", "21:00")),
            Row("Bangkok Table", "Thai", 1, "Centretown", RestaurantRules.Published, new OpeningPeriod(5, "17:00", "22:00")),
            Row("Late Diner", "Diner", 2, "Centretown", RestaurantRules.Published, new OpeningPeriod(4, "18:00", "17:00")),
            Row("Hidden Draft", "Italian", 2, "Centretown", RestaurantRules.Draft, new OpeningPeriod(5, "09:00", "23:00")),
            Row("Gone Grill", "Grill", 2, "Centretown", RestaurantRules.Closed, new OpeningPeriod(5, "09:00", "23:00")),
            Row("Kanata Kitchen", "Italian", 3, "Kanata", RestaurantRules.Published, new OpeningPeriod(5, "09:00", "23:00")));
        var pasta = db.Restaurants.Local.Single(x => x.Name == "Pasta Corner");
        // A rename keeps the old address (L2-376 criterion 2).
        db.RestaurantSlugs.Add(new() { Slug = "pasta-place", RestaurantId = pasta.Id });
        db.RestaurantSlugs.AddRange(db.Restaurants.Local.Select(x => new RestaurantSlugRow { Slug = x.Slug, RestaurantId = x.Id }).ToList());
        await db.SaveChangesAsync();
    }

    public async Task DisposeAsync()
    {
        visitor.Dispose();
        await site.DisposeAsync();
    }

    private static RestaurantRow Row(string name, string cuisine, int price, string area, string status, params OpeningPeriod[] hours) => new()
    {
        Id = Guid.NewGuid(), Slug = RestaurantRules.Slugify(name), Name = name, Cuisine = cuisine, Summary = "Somewhere to eat.", Address = "1 Main St",
        Area = area, TimeZone = "America/Toronto", PriceRange = price, Status = status, UpdatedBy = "owner@example.org",
        FamilyDetails = JsonSerializer.Serialize(new[] { "kidsMenu" }), DietaryOptions = "[\"vegetarian\"]",
        Hours = JsonSerializer.Serialize(hours, new JsonSerializerOptions(JsonSerializerDefaults.Web))
    };

    private async Task<string[]> Names(string query)
    {
        var body = await visitor.GetFromJsonAsync<JsonElement>("/api/restaurants" + query);
        return [.. body.GetProperty("restaurants").EnumerateArray().Select(x => x.GetProperty("name").GetString()!)];
    }

    // L2-385 criterion 5, L2-386 criteria 3 and 4.
    [Fact]
    public async Task The_pages_name_themselves_and_an_unknown_restaurant_is_a_404()
    {
        var list = System.Net.WebUtility.HtmlDecode(await visitor.GetStringAsync("/restaurants"));
        Assert.Contains("<title>Places to eat · Oggio</title>", list);
        var page = await visitor.GetAsync("/r/pasta-corner");
        Assert.Equal(HttpStatusCode.OK, page.StatusCode);
        var html = System.Net.WebUtility.HtmlDecode(await page.Content.ReadAsStringAsync());
        Assert.Contains("<title>Pasta Corner · Oggio</title>", html);
        Assert.Contains("""<link rel="canonical" href="https://oggio.ca/r/pasta-corner" />""", html);
        // An address the restaurant had before answers as the current one.
        Assert.Contains("<title>Pasta Corner · Oggio</title>", System.Net.WebUtility.HtmlDecode(await visitor.GetStringAsync("/r/pasta-place")));
        foreach (var hidden in new[] { "hidden-draft", "gone-grill", "nowhere" })
        {
            var missing = await visitor.GetAsync("/r/" + hidden);
            Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);
            Assert.Contains("""<meta name="robots" content="noindex" />""", await missing.Content.ReadAsStringAsync());
        }
    }

    [Fact]
    public async Task An_area_lists_only_its_published_restaurants_by_name()
    {
        Assert.Equal(["Bangkok Table", "Late Diner", "Pasta Corner"], await Names("?area=Centretown"));
        Assert.Equal(["Kanata Kitchen"], await Names("?area=kanata"));
    }

    [Fact]
    public async Task Filters_combine()
    {
        Assert.Equal(["Bangkok Table"], await Names("?area=Centretown&cuisine=Thai"));
        Assert.Equal(["Late Diner", "Pasta Corner"], await Names("?area=Centretown&price=2"));
        Assert.Equal(["Pasta Corner"], await Names("?area=Centretown&price=2&cuisine=italian"));
    }

    [Fact]
    public async Task Family_details_narrow_the_list_to_restaurants_that_list_all_of_them()
    {
        Assert.Equal(["Bangkok Table", "Kanata Kitchen", "Late Diner", "Pasta Corner"], await Names("?family=kidsMenu"));
        Assert.Empty(await Names("?family=kidsMenu,patio"));
        Assert.Empty(await Names("?family=playArea"));
    }

    [Fact]
    public async Task Open_now_uses_the_restaurants_own_hours_including_a_period_that_runs_past_midnight()
    {
        Assert.Equal(["Late Diner", "Pasta Corner"], await Names("?area=Centretown&openNow=true"));
    }

    // L2-385: a card says until when it is open, when it opens next, or that it is closed today.
    [Fact]
    public void A_card_note_says_until_when_or_when_it_opens_next()
    {
        Oggio.Domain.OpeningPeriod[] hours =
        [
            new(5, "11:30", "15:00"), new(5, "17:00", "21:00"), new(6, "20:00", "01:00")
        ];
        DateTime Friday(int h, int m) => new DateTime(2026, 12, 18, h, m, 0); // a Friday
        Assert.Equal("until 15:00", Oggio.Domain.OpeningHours.Note(hours, Friday(12, 0)));
        Assert.Equal("Opens today at 17:00", Oggio.Domain.OpeningHours.Note(hours, Friday(15, 30)));
        Assert.Equal("Opens today at 11:30", Oggio.Domain.OpeningHours.Note(hours, Friday(9, 0)));
        Assert.Equal("Closed for today", Oggio.Domain.OpeningHours.Note(hours, Friday(22, 0)));
        Assert.Equal("Closed today", Oggio.Domain.OpeningHours.Note(hours, new DateTime(2026, 12, 17, 12, 0, 0)));
        // A period that runs past midnight is still open after it.
        Assert.Equal("until 01:00", Oggio.Domain.OpeningHours.Note(hours, new DateTime(2026, 12, 20 - 0, 0, 30, 0)));
    }

    [Fact]
    public async Task The_list_carries_what_a_card_needs_and_no_admin_detail()
    {
        var body = await visitor.GetFromJsonAsync<JsonElement>("/api/restaurants?area=Centretown&cuisine=Italian");
        var card = body.GetProperty("restaurants").EnumerateArray().Single();
        Assert.Equal("pasta-corner", card.GetProperty("slug").GetString());
        Assert.Equal("Italian", card.GetProperty("cuisine").GetString());
        Assert.True(card.GetProperty("openNow").GetBoolean());
        Assert.False(card.TryGetProperty("status", out _));
        Assert.False(card.TryGetProperty("updatedBy", out _));
    }

    [Fact]
    public async Task One_restaurant_gives_its_hours_for_every_weekday()
    {
        var page = await visitor.GetFromJsonAsync<JsonElement>("/api/restaurants/pasta-corner");
        Assert.Equal(System.Text.Json.JsonValueKind.String, page.GetProperty("note").ValueKind);
        Assert.Equal("Pasta Corner", page.GetProperty("name").GetString());
        Assert.Equal(["kidsMenu"], page.GetProperty("familyDetails").EnumerateArray().Select(x => x.GetString()!));
        var hours = page.GetProperty("hours");
        Assert.Equal(7, hours.GetArrayLength());
        Assert.Equal("11:30", hours[5].GetProperty("periods")[0].GetProperty("opens").GetString());
        Assert.Equal(0, hours[1].GetProperty("periods").GetArrayLength());
        Assert.False(page.TryGetProperty("updatedBy", out _));
    }

    [Theory]
    [InlineData("hidden-draft")]
    [InlineData("gone-grill")]
    [InlineData("nowhere")]
    public async Task A_draft_a_closed_or_unknown_restaurant_is_not_found(string slug) =>
        Assert.Equal(HttpStatusCode.NotFound, (await visitor.GetAsync("/api/restaurants/" + slug)).StatusCode);

    [Fact]
    public async Task An_old_address_still_opens_the_same_restaurant()
    {
        var page = await visitor.GetFromJsonAsync<JsonElement>("/api/restaurants/pasta-place");
        Assert.Equal("pasta-corner", page.GetProperty("slug").GetString());
    }
}
