// Acceptance Test
// Traces to: L2-278, L2-317
// Description: A family can choose Films and see an opening without any local sources.
using System.Net.Http.Json;
using Oggio.Application;
using Oggio.Domain;

namespace Oggio.Tests;

public class FilmDayTests
{
    private static readonly DateOnly Opening = new(2026, 7, 11);
    private static readonly Film Film = new(42, "Lighthouse Fox", "14A", 108, Opening, "/api/films/42/poster", "Adventure", "A rescue.");

    private sealed class Cinema : IListings
    {
        public Task<Listing[]> Read(CancellationToken token) => Task.FromResult(Array.Empty<Listing>());
        public Task<FilmCatalogue?> Films(CancellationToken token) => Task.FromResult<FilmCatalogue?>(
            new(new(2026, 7, 11, 0, 0, 0, TimeSpan.Zero), new(), [Film]));
    }

    [Theory]
    [InlineData("Films", 14, 1)]
    [InlineData("Films", 13, 0)]
    [InlineData("Swimming", 15, 0)]
    public async Task OpeningDay(string interest, int sibling, int count)
    {
        await using var host = new FamilyHost(new Cinema());
        using var browser = host.Browser();
        (await browser.PostAsync("/api/household", null)).EnsureSuccessStatusCode();
        async Task Set(string key, object body) =>
            (await browser.PutAsJsonAsync("/api/steps/" + key, body)).EnsureSuccessStatusCode();
        await Set("about", new { name = "Ada", home = "kids" });
        await Set("children", new { children = new[] {
            new { name = "Mia", age = 15, interests = new[] { interest } },
            new { name = "Leo", age = sibling, interests = new[] { "Swimming" } }
        } });
        await Set("faith", new { faith = (string?)null });
        await Set("location", new { place = "Toronto" });
        await Set("driving", new { cars = 0, minutes = 5 });
        await Set("commitments", new { });
        var today = await browser.GetFromJsonAsync<OutingDay>("/api/today");
        Assert.Empty(today!.Picks);
        Assert.Equal(count, today.Films.Length);
        if (count > 0) Assert.Equal(Film, today.Films[0]);
    }

    [Theory]
    [InlineData(9, "PG", "Adventure", true)]
    [InlineData(9, "14A", "Adventure", false)]
    [InlineData(9, "", "Action, Adventure", true)]
    [InlineData(9, "", "Horror, Comedy", false)]
    [InlineData(14, "", "Horror, Comedy", true)]
    [InlineData(14, "18A", "Drama", false)]
    public void MonthsAheadAgesStillApply(int age, string certificate, string genres, bool visible)
    {
        // No Films interest: the family asked by opening the page.
        var family = new Household(new() { ["child1-age"] = [age.ToString(System.Globalization.CultureInfo.InvariantCulture)] });
        var film = Film with { Certificate = certificate, Genres = genres, Release = Opening.AddMonths(7) };
        Film[] Ahead(DateOnly day) => new FilmSettings().Ahead([film], family, day);
        Assert.Equal(visible, Ahead(Opening).Length == 1);
        Assert.Empty(Ahead(film.Release));
    }

    [Theory]
    [InlineData("release-day", 0, true)]
    [InlineData("release-day", 1, false)]
    [InlineData("first-weekend", 1, true)]
    [InlineData("first-weekend", 2, false)]
    [InlineData("whole-run", -1, false)]
    [InlineData("whole-run", 20, true)]
    [InlineData("whole-run", 21, false)]
    public void ReleaseWindows(string window, int offset, bool visible) =>
        Assert.Equal(visible, Film.On(Opening.AddDays(offset), window));
}
