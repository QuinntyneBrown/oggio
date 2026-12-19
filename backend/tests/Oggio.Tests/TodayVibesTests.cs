// Acceptance Test
// Traces to: L2-140, L2-415
// Description: Every carousel card names the vibes Today's chip row filters by.
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Oggio.Application;
using Oggio.Domain;

namespace Oggio.Tests;

public class TodayVibesTests
{
    private const string Admin = "https://admin.oggio.ca/api/admin/carousels";
    private const string Family = "https://oggio.ca/api/today/carousels";
    private static readonly DateTimeOffset Now = new(2026, 12, 18, 15, 0, 0, TimeSpan.Zero);

    private static Listing Outing(string title, int hour, string[] interests, decimal price, int minAge) =>
        new(title, Now.AddHours(hour), Now.AddHours(hour + 1), "Hall " + title, 43.65, -79.38,
            "https://example.org/" + title.Replace(' ', '-'), price, minAge, 120, interests, Now);

    private static readonly Dictionary<string, string[]> Expected = new()
    {
        ["Farm feeding"] = ["animals", "outdoors", "free", "little"],
        ["Splash time"] = ["active"],
        ["Puppet show"] = ["culture", "free"],
        ["Clay club"] = ["creative"],
        ["Winter market"] = ["outdoors", "little"],
        ["Plain hour"] = [],
    };

    [Fact]
    public async Task EveryCarouselCardNamesItsVibes()
    {
        Listing[] listings =
        [
            Outing("Farm feeding", 2, ["Animals"], 0, 0),
            Outing("Splash time", 3, ["Swimming"], 8, 4),
            Outing("Puppet show", 4, ["Theatre"], 0, 3),
            Outing("Clay club", 5, ["Painting", "Lego"], 15, 6),
            Outing("Winter market", 6, ["Markets"], 5, 2),
            Outing("Plain hour", 7, [], 4, 5),
        ];
        await using var site = new AdminApiTests.Site(extend: builder => builder
            .UseSetting("Carousels:ApplyVisibilityRules", "false")
            .ConfigureServices(services => services.AddSingleton<IListings>(new FakeListings(listings))));
        site.Clock.Set(Now);
        using var admin = site.Browser();
        await site.SignIn(admin, "owner@example.org");
        using var home = await AdminCarouselPublishTests.Household(site);
        var draft = new { kind = "automatic", rule = "thisAfternoon", title = "This afternoon", note = "", size = "standard" };
        var created = await (await admin.PostAsJsonAsync(Admin, draft)).Content.ReadFromJsonAsync<JsonElement>();
        await AdminCarouselPublishTests.Act(admin, created.GetProperty("id").GetString()!, "publish");

        var page = await home.GetFromJsonAsync<JsonElement>(Family + "/this-afternoon");
        var cards = page.GetProperty("events").EnumerateArray()
            .Where(card => Expected.ContainsKey(card.GetProperty("title").GetString()!)).ToArray();
        Assert.NotEmpty(cards);
        Assert.All(cards, card => Assert.Equal(Expected[card.GetProperty("title").GetString()!],
            card.GetProperty("vibes").EnumerateArray().Select(v => v.GetString()!)));
    }

    [Theory]
    [InlineData("Nature walks", 5, 6, "outdoors")]
    [InlineData("Animals", 5, 6, "animals,outdoors")]
    [InlineData("Books", 5, 6, "creative")]
    [InlineData("Dinosaurs", 5, 6, "culture")]
    [InlineData("Films", 5, 6, "culture")]
    [InlineData("Dancing", 5, 6, "music")]
    [InlineData("Football", 5, 6, "active")]
    [InlineData("Books", 0, 6, "creative,free")]
    [InlineData("Books", 5, 2, "creative,little")]
    [InlineData("Cycling", 0, 0, "active,free,little")]
    public void MapsActivitiesPriceAndAgeToVibes(string interest, int price, int minAge, string vibes) =>
        Assert.Equal(vibes.Split(','), Vibes.Of(Outing("x", 2, [interest], price, minAge)));
}
