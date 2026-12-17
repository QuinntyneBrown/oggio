// Acceptance Test
// Traces to: L2-054, L2-298
// Description: Saving a large source writes its snapshot and its kept events in one command, so it gets the same
// two minutes as Oggio's other large writes instead of SQL's default 30 seconds.
using System.Data.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Oggio.Application;
using Oggio.Application.Discovery;
using Oggio.Domain;
using Oggio.Infrastructure;
using Oggio.Infrastructure.Discovery;

namespace Oggio.Tests;

public sealed class FeedSaveTimeoutTests : IAsyncLifetime
{
    private static readonly DateTimeOffset Now = new(2026, 7, 10, 20, 0, 0, TimeSpan.Zero);
    private static readonly Source Feed = new("Toronto", "ical", new("https://example.org/feed"), "America/Toronto", true,
        "https://example.org/terms", []);
    private readonly string file = Path.Combine(Path.GetTempPath(), $"oggio-feed-timeout-{Guid.NewGuid():N}.db");

    public Task InitializeAsync()
    {
        TestDatabase.Create(file);
        return Task.CompletedTask;
    }
    public Task DisposeAsync()
    {
        File.Delete(file);
        return Task.CompletedTask;
    }

    private sealed class Timeouts : DbCommandInterceptor
    {
        public readonly List<int> Writes = [];
        public override ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(DbCommand command,
            CommandEventData eventData, InterceptionResult<DbDataReader> result, CancellationToken cancellationToken = default)
        {
            if (command.CommandText.Contains("\"Feeds\"") && !command.CommandText.TrimStart().StartsWith("SELECT"))
                Writes.Add(command.CommandTimeout);
            return base.ReaderExecutingAsync(command, eventData, result, cancellationToken);
        }
    }

    [Fact]
    public async Task ASourceIsSavedWithTwoMinutes()
    {
        var timeouts = new Timeouts();
        await using var db = new FamilyDb(new DbContextOptionsBuilder<FamilyDb>()
            .UseSqlite($"Data Source={file};Pooling=False").AddInterceptors(TestDatabase.NoDiskSync, timeouts).Options);
        using var index = new PublicEventIndex(new Clock(Now), new Registry([Feed]));
        var start = Now.AddDays(5);
        await new FeedStore(db, index).Put(new(Feed.Url.AbsoluteUri, Now, null, null,
            [new("Drop-in swim", start, start.AddHours(1), "Pool", 43.6, -79.4, "https://example.org/event", 0, 6, 12, [], Now)]), default);

        Assert.NotEmpty(timeouts.Writes);
        Assert.All(timeouts.Writes, timeout => Assert.Equal(FeedStore.SaveTimeoutSeconds, timeout));
        Assert.Equal(120, FeedStore.SaveTimeoutSeconds);
    }
}
