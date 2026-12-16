// Acceptance Test
// Traces to: L2-120, L2-122, L2-125, L2-126
// Description: Families receive the live score with each event and its breakdown, never a held number or an admin's name.
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Oggio.Application;
using Oggio.Domain;
using Oggio.Infrastructure;
using Oggio.Infrastructure.Scores;

namespace Oggio.Tests;

public class FamilyScoreTests
{
    [Fact]
    public async Task ServesTheLiveScoreAndItsReasonsWithoutHeldOrAdminDetails()
    {
        var now = DateTimeOffset.Parse("2026-07-11T12:00:00Z");
        var swim = new Listing("Swimming", now.AddHours(3), now.AddHours(4), "Pool", 45.42, -75.7,
            "https://example.org", 0, 0, 120, ["Swimming"], now);
        await using var host = new ScoredHost(new FakeListings(swim));
        using var browser = host.Browser();
        var id = Verification.EventId(swim);
        var url = "/api/scores/" + id;
        await host.Migrate();

        var none = await browser.GetFromJsonAsync<JsonElement>(url);
        Assert.Equal(JsonValueKind.Null, none.GetProperty("number").ValueKind);
        Assert.Empty(none.GetProperty("factors").EnumerateArray());

        await host.Save(id, state => state ?? ScoreState.First(Result(71, "Warm reviews.", now)));
        await host.Save(id, state => state!.Rescored(Result(40, "Rained-off evenings.", now.AddDays(1))));
        var held = await browser.GetStringAsync(url);
        Assert.DoesNotContain("Rained-off", held);
        Assert.DoesNotContain("40", held.Replace(id, ""));
        var breakdown = JsonSerializer.Deserialize<JsonElement>(held);
        Assert.Equal(71, breakdown.GetProperty("number").GetInt32());
        Assert.Equal(5, breakdown.GetProperty("sources").GetInt32());
        Assert.Equal(["What families say", "Made for children", "Value", "Runs as listed", "Easy to get to"],
            breakdown.GetProperty("factors").EnumerateArray().Select(f => f.GetProperty("label").GetString()));
        Assert.Equal(35, breakdown.GetProperty("factors")[0].GetProperty("weight").GetInt32());
        Assert.Equal("Warm reviews.", breakdown.GetProperty("factors")[0].GetProperty("reason").GetString());

        await host.Save(id, state => state!.Overridden(88, "We visited the new pool in June.", "Priya Shah", now));
        var reviewed = await browser.GetStringAsync(url);
        Assert.Contains("We visited the new pool in June.", reviewed);
        Assert.DoesNotContain("Priya", reviewed);

        (await browser.PostAsync("/api/household", null)).EnsureSuccessStatusCode();
        host.Store.Families[host.Store.Families.Keys.Single()] = new(new()
        {
            ["name"] = ["Maya"], ["home"] = ["Just me"], ["faith"] = ["Catholic"],
            ["location"] = ["45.42", "-75.7", "America/Toronto"], ["cars"] = ["One"],
            ["drive"] = ["90+ minutes"], ["commitments"] = [], ["interests"] = ["Swimming"]
        }, new(45.42, -75.7, "America/Toronto"));
        foreach (var (route, pick) in new (string, Func<JsonElement, JsonElement>)[]
        {
            ("/api/today", body => body.GetProperty("picks")[0]),
            ("/api/forecast?days=7", body => body[0].GetProperty("picks")[0]),
            ("/api/discovery?days=7", body => body.GetProperty("events")[0])
        })
        {
            var item = pick(await browser.GetFromJsonAsync<JsonElement>(route));
            Assert.Equal(id, item.GetProperty("id").GetString(), ignoreCase: true);
            Assert.Equal(88, item.GetProperty("score").GetProperty("number").GetInt32());
            Assert.Equal("We visited the new pool in June.", item.GetProperty("score").GetProperty("reason").GetString());
        }
    }

    private static EngineResult Result(int number, string reason, DateTimeOffset at) => new(number,
        [.. Enumerable.Range(1, 5).Select(i => new Evidence("review: 5/5", "https://venue.example.org", at))],
        [.. EventScore.Factors.Select(_ => new Factor(number, reason))], "fixture-model", "fixture", at);

    private sealed class ScoredHost(IListings listings) : FamilyHost(listings)
    {
        private readonly string path = Path.Combine(Path.GetTempPath(), $"oggio-scores-{Guid.NewGuid():N}.db");

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            base.ConfigureWebHost(builder);
            builder.UseSetting("ConnectionStrings:Sql", "").UseSetting("LocalDatabase", path)
                .ConfigureServices(services => services.AddScoped<IScores, ScoreStore>());
        }

        public async Task Migrate()
        {
            await using var scope = Services.CreateAsyncScope();
            await scope.ServiceProvider.GetRequiredService<FamilyDb>().Database.MigrateAsync();
        }

        public async Task Save(string id, Func<ScoreState?, ScoreState> change)
        {
            await using var scope = Services.CreateAsyncScope();
            var store = scope.ServiceProvider.GetRequiredService<ScoreStore>();
            await store.Save(id, change(await store.Read(id, default)), default);
        }

        public override async ValueTask DisposeAsync()
        {
            await base.DisposeAsync();
            using var connection = new SqliteConnection(new SqliteConnectionStringBuilder { DataSource = path }.ToString());
            SqliteConnection.ClearPool(connection);
            File.Delete(path);
        }
    }
}
