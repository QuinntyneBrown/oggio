using MediatR;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Oggio.Application;
using Oggio.Application.Discovery;
using Oggio.Application.Outings;
using Oggio.Domain;
using Oggio.Infrastructure;
using Oggio.Infrastructure.Discovery;
using Xunit.Abstractions;

namespace Oggio.Tests;

public class LocalProgramTests(ITestOutputHelper output)
{
    private static readonly Source[] Programs = Registry.Load(includeLocal: true).Sources
        .Where(s => s.Format == "local-program").ToArray();

    // Reduced examples only. The optional replay directory holds unmodified local
    // responses for this same week, one per publisher. Never commit publisher HTML.
    private static readonly Dictionary<string, string> Examples = new()
    {
        ["oakvilledigest.ca"] = """
            <div class="event-description">All ages welcome. Live music.</div>
            <script type="application/ld+json">
            {"@type":"Event","name":"Oakville Christmas Market & Music Performance",
             "location":{"name":"Queen Elizabeth Park Community and Cultural Centre"},
             "startDate":"2026-12-19T13:00:00-05:00","endDate":"2026-12-19T17:00:00-05:00",
             "offers":{"price":"0","availability":"https://schema.org/InStock"}}
            </script>
            """,
        ["www.thechristmasstory.ca"] = """
            <title>Home | The Christmas Story</title><meta property="og:description" content="Children welcome. Lasts an hour and 15 minutes.">
            <h6>The Church of the Holy Trinity</h6><li><a href="https://www.canadahelps.org/en/charities/HolyTrinityTO/events/pageant-2026-sat/">Saturday, December 19 @ 4:30 pm</a></li>
            """,
        ["ca.tickets.secondcity.com"] = """
            <script id="__NEXT_DATA__" type="application/json">
            {"props":{"pageProps":{"sellerPage":{"events":[
              {"name":"Rudolph Runs Wild - Toronto","url":"noon","saleStatus":"onSale","locationCity":"Toronto","locationCountry":"CA","locationName":"The Second City Toronto Mainstage","eventType":"SINGLE","attributes":{"show_type":"Kids"},"showStartDate":true,"showStartTime":true,"start":"2026-12-26T17:00:16.254Z"},
              {"name":"Rudolph Runs Wild - Toronto","url":"three","saleStatus":"onSale","locationCity":"Toronto","locationCountry":"CA","locationName":"The Second City Toronto Mainstage","eventType":"SINGLE","attributes":{"show_type":"Kids"},"showStartDate":true,"showStartTime":true,"start":"2026-12-26T20:00:16.254Z"}
            ]}}}}
            </script>
            """,
        ["www.mississauga.ca"] = """
            <h1 class="event-title">Saturday Family Fun at Bradley Museum</h1>
            <div aria-label="Event location"><a>Bradley Museum</a></div>
            <div aria-label="Event age groups"><span class="small">Family</span></div><span class="price-free">Free</span>
            <ul class="recurring-events-schedule"><li><a href="?schedule=42">Saturday December 19, 2026</a><span class="event-time">1:00 p.m. to 4:00 p.m.</span></li></ul>
            """,
        ["downeysfarm.com"] = """
            <meta property="og:site_name" content="Downey's Farm"><h1>Christmas at the Farm</h1>
            <div class="x_elementToProof">Nov 28th – Dec 20th, 2026 | 10am – 3:30pm</div>
            <p>Family-friendly</p><div><div><div class="x_elementToProof">2026 Santa Dates</div></div></div>
            <div><p>Dec 19 &amp; 20</p></div>
            """,
        ["www.rbg.ca"] = """
            <h1>Winter Wonders</h1><ul><li>Location: Hendrie Park (Burlington)</li><li>Time: 5:30 to 10 p.m.</li></ul>
            <p>Child (age 3 to 12)</p><h2>2026 Operational Dates</h2>
            <ul><li><strong>December 19-27</strong></li><li><strong>January 2 to 3</strong></li></ul>
            <p>This activity is NOT available: December 24, 25, 26, 31, January 1.</p>
            """
    };

    private static Listing[] Parse(string host, string from, string to)
        => new LocalProgramAdapter().Parse(Programs.Single(s => s.Url.Host == host),
            Examples[host].Replace(from, to) + "</html>").ToArray();

    [Theory]
    [InlineData("oakvilledigest.ca", "InStock", "SoldOut")]
    [InlineData("oakvilledigest.ca", "All ages", "Adults only")]
    [InlineData("ca.tickets.secondcity.com", "onSale", "soldOut")]
    [InlineData("ca.tickets.secondcity.com", "Kids", "Comedy")]
    [InlineData("ca.tickets.secondcity.com", "Toronto Mainstage", "Other Venue")]
    [InlineData("www.thechristmasstory.ca", "Saturday", "Sunday")]
    [InlineData("www.thechristmasstory.ca", "</li>", " SOLD OUT</li>")]
    [InlineData("www.mississauga.ca", ">Family<", ">Adults<")]
    [InlineData("www.mississauga.ca", "?schedule=42", "https://unrelated.example/")]
    [InlineData("downeysfarm.com", "Dec 19 &amp; 20", "Dec 19 &amp; 20 cancelled")]
    public void RejectsContradictions(string host, string from, string to) => Assert.Empty(Parse(host, from, to));

    [Fact]
    public void LocalOnlyAndRejectsIncompleteSchedules()
    {
        Assert.DoesNotContain(Registry.Load().Sources, s => s.Format == "local-program");
        foreach (var s in Programs)
        {
            var html = Examples[s.Url.Host];
            Assert.Throws<InvalidDataException>(() => new LocalProgramAdapter().Parse(s, html).ToArray());
            Assert.Empty(new LocalProgramAdapter().Parse(s, "<meta name=robots content=noindex>" + html + "</html>"));
        }
        var dates = Parse("www.rbg.ca", "2026", "2026");
        Assert.Throws<InvalidDataException>(() => Parse("www.rbg.ca", "24, 25, 26", "24 through 26"));
        Assert.Equal(2, dates.Count(x => x.Start.Year == 2027));
        Assert.DoesNotContain(dates, x => x.Start.Day is 24 or 25 or 26);
    }

    private sealed class Replay(Dictionary<string, string> pages) : IFetcher
    {
        public Task<Download?> Read(Source source, FeedSnapshot? previous, CancellationToken token) =>
            Task.FromResult<Download?>(new(pages[source.Url.Host]));
    }

    [Fact]
    public async Task FamilyWeekendIngest()
    {
        var directory = Environment.GetEnvironmentVariable("OGGIO_PROGRAM_REPLAY");
        var pages = Programs.ToDictionary(s => s.Url.Host, s => directory == null
            ? Examples[s.Url.Host] + "</html>" : File.ReadAllText(Path.Combine(directory, s.Url.Host + ".html")));
        var runs = directory == null ? 1 : int.Parse(Environment.GetEnvironmentVariable("OGGIO_PROGRAM_RUNS") ?? "300");
        Assert.InRange(runs, 1, 400);
        var folder = Directory.CreateTempSubdirectory();
        var file = Path.Combine(folder.FullName, "replay.db");
        try
        {
            var services = new ServiceCollection();
            services.AddLogging();
            services.AddOggioData(null, file, new Registry(Programs));
            services.AddOggioRequests();
            services.AddSingleton<IFetcher>(new Replay(pages));
            var clock = new Clock(new DateTimeOffset(2026, 12, 14, 14, 0, 0, TimeSpan.Zero));
            services.AddSingleton<TimeProvider>(clock);
            await using var provider = services.BuildServiceProvider();
            await using var reader = provider.CreateAsyncScope();
            var db = reader.ServiceProvider.GetRequiredService<FamilyDb>();
            await db.Database.MigrateAsync();
            var travel = provider.GetRequiredService<ITravel>();
            var catalog = provider.GetRequiredService<Catalog>();
            var family = new Household(new()
            {
                ["child1-age"] = ["7"], ["child2-age"] = ["9"], ["child3-age"] = ["11"],
                ["faith"] = ["Catholic"], ["travel"] = ["90"],
                ["adult1-interests"] = ["Theatre", "Animals", "Markets", "Nature walks"]
            }, Place.Find("Mississauga", catalog));
            var sources = Programs.ToArray();
            var random = new Random(19);
            for (var run = 1; run <= runs; run++)
            {
                await db.Feeds.ExecuteDeleteAsync();
                random.Shuffle(sources);
                Assert.True(await CalendarPass.Run(sources, clock, async (source, token) =>
                {
                    await using var scope = provider.CreateAsyncScope();
                    var result = await scope.ServiceProvider.GetRequiredService<IMediator>().Send(new Refresh(source), token);
                    Assert.StartsWith("Checked ", result);
                }, default));
                var now = clock.GetUtcNow();
                var items = await reader.ServiceProvider.GetRequiredService<IListings>().Read(default);
                Assert.Equal(sources.Length, await db.Feeds.CountAsync());
                Assert.All(items, item => Assert.Null(item.VerifiedAt));
                var days = Schedule.Options(family, items, travel, now, 14, catalog, merged: true).ToArray();
                Listing Match(int day, int hour, int minute, string title, string venue)
                {
                    var at = new DateTimeOffset(2026, 12, day, hour, minute, 0, TimeSpan.FromHours(-5));
                    return Assert.Single(days[day - 14].Eligible, x => x.Event.Start == at &&
                        x.Event.Title == title && x.Event.Venue == venue).Event;
                }
                var play = Match(19, 16, 30, "The Christmas Story", "The Church of the Holy Trinity");
                Assert.Equal(TimeSpan.FromMinutes(75), play.End - play.Start);
                var market = Match(19, 13, 0, "Oakville Christmas Market & Music Performance", "Queen Elizabeth Park Community and Cultural Centre");
                Assert.Equal(0m, market.Price);
                Assert.Equal(TimeSpan.FromHours(4), market.End - market.Start);
                Assert.Contains("Markets", market.Interests);
                Assert.Contains("Live music", market.Interests);
                Assert.Equal(0m, Match(19, 13, 0, "Saturday Family Fun at Bradley Museum", "Bradley Museum").Price);
                var farm = Match(19, 10, 0, "Christmas at the Farm", "Downey's Farm");
                Assert.Equal(TimeSpan.FromMinutes(330), farm.End - farm.Start);
                foreach (var hour in new[] { 12, 15 })
                    Assert.True(Match(26, hour, 0, "Rudolph Runs Wild - Toronto", "The Second City Toronto Mainstage").UnknownEnd);
                Assert.DoesNotContain(days[12].Eligible, x => x.Event.Title == "Winter Wonders");
                var lights = Match(27, 17, 30, "Winter Wonders", "Hendrie Park");
                Assert.Equal(TimeSpan.FromMinutes(270), lights.End - lights.Start);
                var forecast = Schedule.Build(family, items, travel, now, 14, catalog, merged: true);
                Assert.Equal([market.Title, play.Title], forecast[5].Picks.Select(p => p.Title));
                Assert.Equal("Rudolph Runs Wild - Toronto", forecast[12].Picks.First().Title);
                if (run == 1 || run % 50 == 0 || run == runs)
                    output.WriteLine($"Pass {run}: {items.Length} listings, all 7 sessions matched. Saturday leads: " +
                        string.Join(", ", days.Where(d => d.Date.DayOfWeek == DayOfWeek.Saturday).Select(d => d.Eligible.First().Event.Title)));
                // Expire both the index and revision timestamps before the next cold start.
                clock.Advance(TimeSpan.FromMinutes(2));
            }
        }
        finally
        {
            using var connection = new SqliteConnection(new SqliteConnectionStringBuilder { DataSource = file }.ToString());
            SqliteConnection.ClearPool(connection);
            folder.Delete(recursive: true);
        }
    }
}
