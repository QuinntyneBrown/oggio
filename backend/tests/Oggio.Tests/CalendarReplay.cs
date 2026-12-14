using MediatR;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Oggio.Application;
using Oggio.Application.Discovery;
using Oggio.Domain;
using Oggio.Infrastructure;
using Oggio.Infrastructure.Discovery;

namespace Oggio.Tests;

internal static class CalendarReplay
{
    private sealed class Replay(Dictionary<string, string> pages) : IFetcher
    {
        public Task<Download?> Read(Source source, FeedSnapshot? previous, CancellationToken token)
        {
            var key = source.Url.Host;
            if (source.Series != null && source.DetailPath is { } prefix &&
                source.Url.AbsolutePath.StartsWith(prefix, StringComparison.Ordinal))
            {
                // An index fixture can only supply its own direct events.
                // Series tests provide individual detail fixtures separately.
                return Task.FromResult<Download?>(null);
            }
            if (source.Series == null && source.DetailPath is { } path)
            {
                if (source.Url.AbsolutePath.EndsWith("/performance/", StringComparison.Ordinal)) key += "-performance";
                else if (!source.Url.AbsolutePath.EndsWith("/sessionfest/", StringComparison.Ordinal))
                {
                    if (source.EventMenu != null)
                        return Task.FromResult<Download?>(new($"""
                            <nav><ul><li><a href="{source.EventMenu}">Events</a><ul>
                              <li><a href="/sessionfest/">Spring Walk</a></li>
                            </ul></li></ul></nav></html>
                            """));
                    if (source.CategoryPath != null)
                        return Task.FromResult<Download?>(new($"""
                            <link rel=canonical href="{source.Url.AbsoluteUri}">
                            <div class="event_listing status-publish">
                              <a class="wpem-event-action-url" href="{path}sessionfest/">
                                <div class="wpem-event-title"><h3>Afternoon stroll</h3></div>
                                <div class="wpem-event-date-time-text">2026-12-22 @ 01:00 PM - 2026-12-22 @ 02:00 PM</div>
                                <div class="wpem-event-location-text">{source.Venues.Keys.First()}</div>
                              </a><span class="wpem-event-ticket-type-text">Free</span>
                            </div></html>
                            """));
                    if (source.DayCards != null)
                        return Task.FromResult<Download?>(new($"""
                            <article class="node--type-event node--view-mode-card"><a href="{path}sessionfest/">
                              <div class="event-dates"><span class="event-start-date">
                                <span class="month">DEC</span><span class="day">22</span>
                              </span></div><h3><span class="field--name-title">Open studio</span></h3>
                            </a></article></html>
                            """));
                    if (source.ConfirmStarts)
                        return Task.FromResult<Download?>(new($"""
                            <section class="post-listing__month" aria-labelledby="month-2034-04">
                              <div class="post-listing__day"><span class="post-listing__day-number">9</span>
                              <a class="post-listing__day-event" href="{path}sessionfest/">
                                <span class="post-listing__day-time">1:30 pm</span>
                                <span class="post-listing__day-title">Sunday workshop</span>
                              </a></div>
                            </section></html>
                            """));
                    var concert = pages.ContainsKey(key + "-performance") ? $"<a href='{path}performance/'>Music</a>" : "";
                    return Task.FromResult<Download?>(new($"<a href='{path}sessionfest/'>Session</a>{concert}</html>"));
                }
            }
            return Task.FromResult<Download?>(new(pages[key]));
        }
    }

    public static async Task Run(Source[] programs, Dictionary<string, string> examples, string prefix,
        Action<Listing[], ITravel, Catalog, DateTimeOffset, int, int> check)
    {
        var directory = Environment.GetEnvironmentVariable(prefix + "_REPLAY");
        var pages = programs.ToDictionary(s => s.Url.Host, s => directory == null
            ? examples[s.Url.Host] + "</html>" : File.ReadAllText(Path.Combine(directory, s.Url.Host + ".html")));
        foreach (var key in examples.Keys.Where(k => k.EndsWith("-performance", StringComparison.Ordinal)))
            pages[key] = directory == null ? examples[key] + "</html>" : File.ReadAllText(Path.Combine(directory, key + ".html"));
        var runs = directory == null ? 1 : int.Parse(Environment.GetEnvironmentVariable(prefix + "_RUNS") ?? "300");
        Assert.InRange(runs, 1, 400);
        var folder = Directory.CreateTempSubdirectory();
        var file = Path.Combine(folder.FullName, "replay.db");
        try
        {
            var services = new ServiceCollection();
            services.AddLogging();
            services.AddOggioData(null, file, new Registry(programs));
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
            var sources = programs.ToArray();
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
                check(items, travel, catalog, now, run, runs);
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
