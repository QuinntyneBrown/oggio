// Acceptance Test
// Traces to: L2-389
// Description: Feeds can show a few places to eat: off by default, published and open ones first, changing by day, never a draft or a closed restaurant.
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Oggio.Domain;
using Oggio.Infrastructure;

namespace Oggio.Tests;

public sealed class RestaurantFeedTests : IAsyncLifetime
{
    private AdminApiTests.Site site = null!;
    private HttpClient visitor = null!;

    private async Task Start(string? count)
    {
        site = new(extend: builder => { if (count != null) builder.UseSetting("Restaurants:Feed:Count", count); });
        visitor = site.CreateClient();
        await using var scope = site.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<FamilyDb>();
        // The site's clock stands at Friday 18 December 2026, 16:30 in Toronto.
        db.Restaurants.AddRange(
            Row("Pasta Corner", "Centretown", RestaurantRules.Published, Daily("11:30", "21:00")),
            Row("Late Diner", "Centretown", RestaurantRules.Published, Daily("10:00", "20:00")),
            Row("Bangkok Table", "Centretown", RestaurantRules.Published, Daily("17:00", "22:00")),
            Row("Hidden Draft", "Centretown", RestaurantRules.Draft, Daily("09:00", "23:00")),
            Row("Gone Grill", "Centretown", RestaurantRules.Closed, Daily("09:00", "23:00")),
            Row("Kanata Kitchen", "Kanata", RestaurantRules.Published, Daily("09:00", "23:00")));
        await db.SaveChangesAsync();
    }

    public Task InitializeAsync() => Task.CompletedTask;

    public async Task DisposeAsync()
    {
        visitor?.Dispose();
        if (site != null) await site.DisposeAsync();
    }

    private static OpeningPeriod[] Daily(string opens, string closes) => [.. Enumerable.Range(0, 7).Select(day => new OpeningPeriod(day, opens, closes))];

    private static RestaurantRow Row(string name, string area, string status, params OpeningPeriod[] hours) => new()
    {
        Id = Guid.NewGuid(), Slug = RestaurantRules.Slugify(name), Name = name, Cuisine = "Italian", Summary = "Somewhere to eat.", Address = "1 Main St",
        Area = area, TimeZone = "America/Toronto", PriceRange = 2, Status = status, UpdatedBy = "owner@example.org", FamilyDetails = "[]", DietaryOptions = "[]",
        Hours = JsonSerializer.Serialize(hours, new JsonSerializerOptions(JsonSerializerDefaults.Web))
    };

    private async Task<(bool Enabled, string[] Names)> Feed(string query = "")
    {
        var body = await visitor.GetFromJsonAsync<JsonElement>("/api/restaurants/feed" + query);
        return (body.GetProperty("enabled").GetBoolean(), [.. body.GetProperty("restaurants").EnumerateArray().Select(x => x.GetProperty("name").GetString()!)]);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("0")]
    [InlineData("-3")]
    public async Task Feeds_show_no_restaurants_until_the_setting_is_turned_on(string? count)
    {
        await Start(count);
        var (enabled, names) = await Feed("?area=Centretown");
        Assert.False(enabled);
        Assert.Empty(names);
    }

    [Fact]
    public async Task The_selection_is_for_the_area_and_open_places_come_first()
    {
        await Start("3");
        var (enabled, names) = await Feed("?area=centretown");
        Assert.True(enabled);
        Assert.Equal(3, names.Length);
        Assert.Equal(["Late Diner", "Pasta Corner"], names[..2].Order());
        Assert.Equal("Bangkok Table", names[2]);
        Assert.Equal(["Kanata Kitchen"], (await Feed("?area=Kanata")).Names);
    }

    [Fact]
    public async Task A_draft_a_closed_restaurant_and_too_large_a_number_never_show()
    {
        await Start("50");
        var (_, names) = await Feed();
        Assert.DoesNotContain("Hidden Draft", names);
        Assert.DoesNotContain("Gone Grill", names);
        Assert.Equal(4, names.Length);
    }

    [Fact]
    public async Task The_choice_changes_by_day_and_is_the_same_all_day()
    {
        await Start("1");
        var seen = new HashSet<string>();
        for (var day = 0; day < 14; day++)
        {
            var (_, first) = await Feed("?area=Centretown");
            Assert.Equal(first, (await Feed("?area=Centretown")).Names);
            Assert.Single(first);
            seen.UnionWith(first);
            site.Clock.Advance(TimeSpan.FromDays(1));
        }
        // Only the two places that are open at 16:30 are chosen from, and both turn up.
        Assert.Equal(["Late Diner", "Pasta Corner"], seen.Order());
    }
}
