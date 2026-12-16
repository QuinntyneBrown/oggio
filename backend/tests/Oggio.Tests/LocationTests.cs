// Acceptance Test
// Traces to: L2-007, L2-019, L2-020, L2-021, L2-068
// Description: Preview a device location without saving and validate both paths to a coarse household location.
using Oggio.Domain;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace Oggio.Tests;

public class LocationTests
{
    private static async Task<HttpClient> AtLocation(FamilyHost host)
    {
        var browser = host.Browser();
        (await browser.PostAsync("/api/household", null)).EnsureSuccessStatusCode();
        (await browser.PutAsJsonAsync("/api/steps/name", new[] { "Maya" })).EnsureSuccessStatusCode();
        (await browser.PutAsJsonAsync("/api/steps/home", new[] { "Just me" })).EnsureSuccessStatusCode();
        (await browser.PutAsJsonAsync("/api/steps/faith", Array.Empty<string>())).EnsureSuccessStatusCode();
        return browser;
    }

    [Fact]
    public async Task PreviewRequiresAnExistingHouseholdAndNeverCommitsTheAnswer()
    {
        await using var host = new FamilyHost();
        var coordinates = new[] { "43.65", "-79.38", "America/Toronto" };
        using var guest = host.Browser();
        Assert.Equal(HttpStatusCode.Unauthorized, (await guest.PostAsJsonAsync("/api/location", coordinates)).StatusCode);
        using var browser = await AtLocation(host);
        var preview = await browser.PostAsJsonAsync("/api/location", coordinates);
        var response = await preview.EnsureSuccessStatusCode().Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("Toronto", Assert.Single(response.EnumerateObject()).Value.GetString());
        Assert.Equal("location", (await browser.GetFromJsonAsync<Journey>("/api/household"))!.Next);
        var before = host.Store.Families.Values.Single();
        Assert.Null(before.Home);
        Assert.DoesNotContain("location", before.Answers.Keys);

        var saved = await browser.PutAsJsonAsync("/api/steps/location", new[] { "43.65432", "-79.38321", "America/Toronto" });
        var journey = (await saved.EnsureSuccessStatusCode().Content.ReadFromJsonAsync<Journey>())!;
        Assert.Equal("driving", journey.Next);
        Assert.Contains(journey.Steps, step => step.Key == "cars");
        Assert.Contains(journey.Steps, step => step.Key == "travel");
        Assert.Equal(response.GetProperty("placeName").GetString(), journey.PlaceName);
        var after = host.Store.Families.Values.Single();
        Assert.Equal(coordinates, after.Home!.Coordinates());
        Assert.Equal(coordinates, after.Answers["location"]);
        host.Store.Families.Clear();
        Assert.Equal(HttpStatusCode.Unauthorized, (await browser.PostAsJsonAsync("/api/location", coordinates)).StatusCode);
    }

    [Fact]
    public async Task PreviewAndSaveRejectInvalidCoordinatesAndZones()
    {
        await using var host = new FamilyHost();
        using var browser = await AtLocation(host);
        foreach (var point in new[] { new[] { "91", "-79", "UTC" }, new[] { "43", "-181", "UTC" }, new[] { "43", "-79", "Unknown/Zone" } })
        {
            Assert.Equal(HttpStatusCode.BadRequest, (await browser.PostAsJsonAsync("/api/location", point)).StatusCode);
            Assert.Equal(HttpStatusCode.BadRequest, (await browser.PutAsJsonAsync("/api/steps/location", point)).StatusCode);
        }
        Assert.Equal(HttpStatusCode.BadRequest, (await browser.PostAsJsonAsync("/api/location", new[] { "Toronto" })).StatusCode);
        Assert.Null(host.Store.Families.Values.Single().Home);
    }

    [Theory]
    [InlineData("toronto", "43.65", "-79.38")]
    [InlineData(" Toronto ", "43.65", "-79.38")]
    [InlineData("Montréal", "45.5", "-73.57")]
    [InlineData("M5V", "43.65", "-79.38")]
    [InlineData("M5V 3L9", "43.65", "-79.38")]
    [InlineData("M2N 5N8", "43.77", "-79.41")]
    public async Task KeepsOnlyTheResolvedPointAndZone(string query, string latitude, string longitude)
    {
        await using var host = new FamilyHost();
        using var browser = await AtLocation(host);
        (await browser.PutAsJsonAsync("/api/steps/location", new[] { query })).EnsureSuccessStatusCode();
        Assert.Equal([latitude, longitude, "America/Toronto"], host.Store.Families.Values.Single().Answers["location"]);
    }
}
