// Acceptance Test
// Traces to: L2-277, L2-278, L2-280, L2-317, L2-390
// Description: Connect as staff, publish a real snapshot to Today, change filters and survive an outage.
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Oggio.Api;
using Oggio.Application;
using Oggio.Application.Outings;
using Oggio.Domain;
using Oggio.Infrastructure;
using Oggio.Infrastructure.Discovery;

namespace Oggio.Tests;

public class FilmFeedTests
{
    private const string Path = "/api/admin/films";

    [Fact]
    public async Task BeforeConnectionOnlyReviewedOpeningsInTheirWindowReachToday()
    {
        await using var host = new AdminApiTests.Site(extend: b => b.ConfigureServices(s =>
            s.AddScoped<IListings, FeedStore>()));
        host.Clock.Set(new DateTimeOffset(2026, 12, 17, 3, 0, 0, TimeSpan.Zero)); // 16 December in Toronto.
        using var family = host.CreateClient(new() { BaseAddress = new Uri("https://oggio.ca") });
        (await family.PostAsync("/api/household", null)).EnsureSuccessStatusCode();
        async Task Set(string key, object body) =>
            (await family.PutAsJsonAsync("/api/steps/" + key, body)).EnsureSuccessStatusCode();
        await Set("about", new { name = "Ada", home = "kids" });
        await Set("children", new { children = new[] { new { name = "Mia", age = 9, interests = new[] { "Films" } } } });
        await Set("faith", new { faith = (string?)null });
        await Set("location", new { place = "Toronto" });
        await Set("driving", new { cars = 0, minutes = 5 });
        await Set("commitments", new { });
        async Task<OutingDay> Today() => (await family.GetFromJsonAsync<OutingDay>("/api/today"))!;
        var day = await Today();
        var film = Assert.Single(day.Films);
        Assert.Equal("Flavia Girl Detective", film.Title);
        Assert.Equal("PG", film.Certificate);
        Assert.True(day.FilmSearch);
        Assert.StartsWith("/images/", film.Poster);
        host.Clock.Advance(TimeSpan.FromDays(35));
        Assert.Empty((await Today()).Films);
    }

    [Fact]
    public async Task ConnectAndRefresh()
    {
        var tmdb = new FilmReaderTests.TmdbStub();
        await using var host = new AdminApiTests.Site(extend: b => b.ConfigureServices(s =>
        {
            s.AddSingleton(new TmdbReader(new HttpClient(tmdb)));
            s.AddScoped<IListings, FeedStore>();
        }));
        using var admin = host.Browser();
        Assert.Equal(HttpStatusCode.Unauthorized, (await admin.GetAsync(Path)).StatusCode);
        await host.SignIn(admin, AdminApiTests.Owner);
        var secret = new { token = "secret-token" };
        admin.DefaultRequestHeaders.Remove("X-Oggio-Admin");
        Assert.Equal(HttpStatusCode.Forbidden, (await admin.PostAsJsonAsync(Path, secret)).StatusCode);
        admin.DefaultRequestHeaders.Add("X-Oggio-Admin", "1");
        var connect = await admin.PostAsJsonAsync(Path, secret);
        var result = await connect.EnsureSuccessStatusCode().Content.ReadAsStringAsync();
        Assert.DoesNotContain(secret.token, result);
        Assert.Contains("oken", result);
        using var response = JsonDocument.Parse(result);
        Assert.Single(response.RootElement.GetProperty("films").EnumerateArray());
        Assert.Equal(["ceiling", "enabled", "search", "window"],
            response.RootElement.GetProperty("settings").EnumerateObject().Select(p => p.Name).Order());
        var dashboard = await admin.GetFromJsonAsync<JsonElement>("/api/admin/jobs");
        Assert.Equal("Healthy", dashboard.GetProperty("filmStatus").GetString());
        await using var scope = host.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<FamilyDb>();
        Assert.False(await db.AdminDocuments.AnyAsync(d => d.Data.Contains(secret.token)));
        using var family = host.CreateClient(new() { BaseAddress = new Uri("https://oggio.ca") });
        (await family.PostAsync("/api/household", null)).EnsureSuccessStatusCode();
        async Task Set(string key, object body) =>
            (await family.PutAsJsonAsync("/api/steps/" + key, body)).EnsureSuccessStatusCode();
        await Set("about", new { name = "Ada", home = "kids" });
        await Set("children", new { children = new[] { new { name = "Mia", age = 15, interests = new[] { "Films" } } } });
        await Set("faith", new { faith = (string?)null });
        await Set("location", new { place = "Toronto" });
        await Set("driving", new { cars = 0, minutes = 5 });
        await Set("commitments", new { });
        async Task<Film[]> Today() => (await family.GetFromJsonAsync<OutingDay>("/api/today"))!.Films;
        var film = Assert.Single(await Today());
        Assert.Equal("Fox", film.Title);
        Assert.NotEmpty(await family.GetByteArrayAsync(film.Poster));
        Assert.Equal(4, tmdb.Lists);
        async Task<Film[]> Coming() => (await family.GetFromJsonAsync<ComingFilms>("/api/films"))!.Films;
        Assert.Equal(["Summer Heroes", "Far Planet"], (await Coming()).Select(f => f.Title));
        Assert.Equal(HttpStatusCode.Unauthorized, (await host.CreateClient(new() { BaseAddress = new Uri("https://oggio.ca") })
            .GetAsync("/api/films")).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.PutAsJsonAsync(Path, new FilmSettings("bad"))).StatusCode);
        (await admin.PutAsJsonAsync(Path, new FilmSettings("PG"))).EnsureSuccessStatusCode();
        Assert.Empty(await Today());
        (await admin.PutAsJsonAsync(Path, new FilmSettings(Window: "whole-run"))).EnsureSuccessStatusCode();
        (await admin.PutAsJsonAsync(Path, new FilmSettings(Enabled: false))).EnsureSuccessStatusCode();
        Assert.Empty(await Today());
        Assert.Empty(await Coming());
        (await admin.PutAsJsonAsync(Path, new FilmSettings(Window: "whole-run"))).EnsureSuccessStatusCode();
        tmdb.Fail = true;
        Assert.Equal(HttpStatusCode.BadGateway, (await admin.PostAsync(Path + "/run", null)).StatusCode);
        Assert.Single(await Today());
        // A failed refresh keeps the films however long ago they were read (L2-390).
        host.Clock.Advance(TimeSpan.FromHours(48));
        Assert.Single(await Today());
        tmdb.Fail = false;
        await using var run = host.Services.CreateAsyncScope();
        var scheduled = run.ServiceProvider.GetRequiredService<FilmFeed>();
        Assert.True(await scheduled.Refresh(null, true, default));
        Assert.Single(await Today());
        var requests = tmdb.Lists;
        Assert.True(await scheduled.Refresh(null, true, default));
        Assert.Equal(requests, tmdb.Lists);
        // A snapshot from a version that looked one month ahead is refreshed without waiting a day.
        await using var upgrade = host.Services.CreateAsyncScope();
        var store = upgrade.ServiceProvider.GetRequiredService<FamilyDb>();
        var row = await store.AdminDocuments.SingleAsync(d => d.Id == FeedStore.FilmKey);
        row.Data = JsonSerializer.Serialize(JsonSerializer.Deserialize<FilmCatalogue>(row.Data)! with { Days = 0 });
        await store.SaveChangesAsync();
        host.Clock.Advance(TimeSpan.FromHours(1));
        Assert.True(await upgrade.ServiceProvider.GetRequiredService<FilmFeed>().Refresh(null, true, default));
        Assert.True(tmdb.Lists > requests);
    }
}
