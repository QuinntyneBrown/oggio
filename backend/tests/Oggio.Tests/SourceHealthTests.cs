// Acceptance Test
// Traces to: L2-058, L2-059, L2-390
// Description: Verify coverage tracking, retained old records and failures kept separate from source freshness.
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Oggio.Application.Discovery;
using Oggio.Domain;
using Oggio.Infrastructure;
using Oggio.Infrastructure.Discovery;

namespace Oggio.Tests;

public class SourceHealthTests
{
    private static readonly Source Source = LinkIndexTests.Site;
    private static readonly DateTimeOffset Now = new(2029, 11, 25, 10, 0, 0, TimeSpan.Zero);
    private static FeedSnapshot Snapshot(DateTimeOffset now, int count) => new(Source.Url.AbsoluteUri, now, null, null,
        Enumerable.Range(0, count).Select(i => new Listing($"Show {i}", now.AddDays(1), now.AddDays(1).AddHours(1),
            "Hall", 43, -79, "https://events.example/show", null, 0, 120, ["Theatre"], null, Category: "Play")).ToArray());

    [Fact]
    public void TracksCoverageWithoutCountingMultipleChecksAsSeparateDays()
    {
        var health = FeedHealth.Success(Snapshot(Now, 40), null);
        Assert.Equal("ok", health.Status(Now));
        Assert.Equal(40, health.NextWeek);
        Assert.Equal(40, health.Classified);
        Assert.Equal(1, health.Venues);
        Assert.Equal(1, health.Categories);
        Assert.Equal("drop", FeedHealth.Success(Snapshot(Now.AddHours(2), 3), health).Status(Now.AddHours(2)));
        var next = Now.AddDays(1);
        for (var hour = 0; hour < 12; hour++)
        {
            health = FeedHealth.Success(Snapshot(next.AddHours(hour), 6), health);
            Assert.Equal("drop", health.Status(next.AddHours(hour)));
            Assert.Equal(2, health.History.Length);
        }
        Assert.Equal("empty", FeedHealth.Success(Snapshot(next, 0), health).Status(next));
        Assert.Equal("stale", health.Status(next.AddDays(3)));
        for (var day = 2; day <= 90; day++) health = FeedHealth.Success(Snapshot(Now.AddDays(day), 40), health);
        Assert.Equal(15, health.History.Length);
        Assert.Equal("ok", health.Status(Now.AddDays(90)));
    }

    [Fact]
    public async Task OldPublisherRecordsRemainDiscoverableButRechecksAndHttpValidatorsCannotRefreshAvailability()
    {
        var first = Snapshot(Now, 1);
        var row = first.Listings.Single() with { PublisherUpdatedAt = Now.AddHours(-47), VerifiedAt = Now };
        var stored = first with { Listings = [row] };
        var health = FeedHealth.Success(stored, null);
        Assert.Equal(0, health.OlderRecords);
        var clock = new Clock(Now.AddHours(1).AddTicks(-1));
        using var index = new PublicEventIndex(clock, new([Source]));
        Task<Listing[]> Read() => index.Read(
            _ => Task.FromResult(new Dictionary<string, DateTimeOffset?> { [stored.Source] = Now }),
            (_, _) => Task.FromResult(new[] { stored }), default);
        Assert.Equal(Now, Assert.Single(await Read()).VerifiedAt);
        clock.Advance(TimeSpan.FromTicks(1));
        Assert.Null(Assert.Single(await Read()).VerifiedAt);
        var later = clock.GetUtcNow();
        var check = FeedHealth.Success(stored with { CheckedAt = later }, health);
        Assert.Equal(1, check.OlderRecords);
        Assert.Equal("partial", check.Status(later));
        foreach (var unchanged in new[] { false, true })
        {
            var result = Verification.Check(stored, [row], later, LocalData.Load(), revalidated: unchanged);
            Assert.Null(Assert.Single(result).VerifiedAt);
        }
        var fresh = row with { PublisherUpdatedAt = later };
        Assert.Equal(later, Assert.Single(Verification.Check(stored, [fresh], later, LocalData.Load())).VerifiedAt);
        var second = stored with { Source = "https://second.example/", CheckedAt = later, Listings = [fresh] };
        Assert.Equal(Now, Assert.Single(Verification.Merge([stored, second], later)).VerifiedAt);
    }

    [Fact]
    public async Task MigratesUpAndDownAndKeepsFailuresSeparateFromSourceFreshness()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        await using var db = new FamilyDb(new DbContextOptionsBuilder<FamilyDb>().UseSqlite(connection).Options);
        var migrator = db.GetService<IMigrator>();
        await db.Database.MigrateAsync();
        var clock = new Clock(Now);
        using var index = new PublicEventIndex(clock, new([Source]));
        var monitor = new SourceMonitor(db, clock);
        var store = new FeedStore(db, index);
        await monitor.Failure(Source, "unavailable", default);
        Assert.Null(await store.Find(Source.Url.AbsoluteUri, default));
        Assert.Equal("missing", (await monitor.Read(Source, default))!.Status(Now));
        await store.Put(Snapshot(Now, 4), default);
        Assert.Equal(4, (await store.Read(default)).Length);
        clock.Advance(TimeSpan.FromHours(2));
        await monitor.Failure(Source, "unavailable", default);
        await monitor.Failure(Source, "InvalidDataException", default);
        db.ChangeTracker.Clear();
        var report = await monitor.Read(Source, default);
        Assert.Equal("failed", report!.Status(clock.GetUtcNow()));
        Assert.Equal(2, report.Failures);
        Assert.Equal(Now, (await store.Find(Source.Url.AbsoluteUri, default))!.CheckedAt);
        // The source is stale, and its events stay listed (L2-390).
        clock.Advance(TimeSpan.FromHours(46));
        Assert.Equal("stale", (await monitor.Read(Source, default))!.Status(clock.GetUtcNow()));
        Assert.Equal(4, (await store.Read(default)).Length);
        await store.Put(Snapshot(clock.GetUtcNow(), 8), default);
        Assert.Equal(0, (await monitor.Read(Source, default))!.Failures);
        await migrator.MigrateAsync("20261214051042_CalendarRevision");
        await db.Database.MigrateAsync();
        db.ChangeTracker.Clear();
        Assert.Null(await monitor.Read(Source, default));
        Assert.Equal(8, (await store.Find(Source.Url.AbsoluteUri, default))!.Listings.Length);
    }
}
