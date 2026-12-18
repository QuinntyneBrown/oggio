// Acceptance Test
// Traces to: L2-054, L2-058, L2-282
// Description: A release that asks a publisher for something different keeps the saved events until the next refresh, and they still expire for picks.
using Microsoft.EntityFrameworkCore;
using Oggio.Application;
using Oggio.Application.Discovery;
using Oggio.Domain;
using Oggio.Infrastructure;
using Oggio.Infrastructure.Discovery;

namespace Oggio.Tests;

public sealed class SourceAddressTests : IAsyncLifetime
{
    private static readonly DateTimeOffset Now = new(2026, 7, 10, 20, 0, 0, TimeSpan.Zero);
    private static readonly Source Feed = new("Toronto", "ical", new("https://example.org/feed"), "America/Toronto", true,
        "https://example.org/terms", []);
    private static readonly Registry Old = new([Feed]);
    // The new release asks the same publisher for more columns, so the address changes.
    private static readonly Registry New = new([Feed with { Url = new(Feed.Url.AbsoluteUri + "?fields=more"), Formerly = Feed.Url }]);
    private readonly Clock clock = new(Now);
    private readonly string file = Path.Combine(Path.GetTempPath(), $"oggio-address-{Guid.NewGuid():N}.db");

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

    private FamilyDb Database() => new(new DbContextOptionsBuilder<FamilyDb>()
        .UseSqlite($"Data Source={file};Pooling=False").AddInterceptors(TestDatabase.NoDiskSync).Options);

    private async Task Save(Registry registry, string title)
    {
        var start = Now.AddDays(5);
        await using var db = Database();
        using var index = new PublicEventIndex(clock, registry);
        await new FeedStore(db, index).Put(new(registry.Sources[0].Url.AbsoluteUri, clock.GetUtcNow(), null, null,
            [new(title, start, start.AddHours(1), "Hall", 43.6, -79.4, "https://example.org/event", 0, 6, 12, [], Now)]), default);
    }

    private async Task<(string[] Picks, KnownEvent[] Upcoming)> Read(PublicEventIndex index)
    {
        await using var db = Database();
        IListings store = new FeedStore(db, index);
        return ([.. (await store.Read(default)).Select(item => item.Title)], await store.Upcoming(default));
    }

    [Fact]
    public async Task ANewAddressServesTheSavedEventsUntilTheNextRefresh()
    {
        await Save(Old, "Saved by the old release");
        using var before = new PublicEventIndex(clock, Old);
        using var after = new PublicEventIndex(clock, New);
        async Task Shows(PublicEventIndex index, string title)
        {
            var (picks, upcoming) = await Read(index);
            Assert.Equal([title], picks);
            Assert.Equal([title], upcoming.Select(known => known.Item.Title));
        }
        await Shows(after, "Saved by the old release");

        clock.Advance(TimeSpan.FromMinutes(5));
        await Save(New, "Refreshed by the new release");
        await Shows(after, "Refreshed by the new release");
        // A rollback still finds its own events.
        await Shows(before, "Saved by the old release");
    }

    [Fact]
    public async Task EventsSavedAtTheFormerAddressStayForPicksHoweverOld()
    {
        await Save(Old, "Read long ago");
        clock.Advance(Verification.MaxAge);
        using var after = new PublicEventIndex(clock, New);
        var (picks, upcoming) = await Read(after);
        Assert.Equal(["Read long ago"], picks);
        Assert.Equal(Now, Assert.Single(upcoming).CheckedAt);
    }

    [Theory]
    [InlineData("https://example.org/feed?v=1", true)]
    [InlineData("https://example.org/other?v=1", false)]
    [InlineData("https://elsewhere.org/feed?v=1", false)]
    [InlineData("https://example.org/feed?v=2", false)]
    [InlineData("https://example.org/feed?v=3", false)]
    public void AFormerAddressIsAnEarlierRequestToTheSameSource(string former, bool allowed)
    {
        // One source moved from the former address to v=2. Another is at v=3.
        var json = $$"""
            { "Sources": [
              { "Region": "Toronto", "Format": "rss", "Url": "https://example.org/feed?v=2", "Formerly": "{{former}}",
                "Zone": "America/Toronto", "Approved": true, "Terms": "https://example.org/terms", "Venues": {} },
              { "Region": "Toronto", "Format": "rss", "Url": "https://example.org/feed?v=3",
                "Zone": "America/Toronto", "Approved": true, "Terms": "https://example.org/terms", "Venues": {} } ] }
            """;
        Registry Read() => Registry.Read(new MemoryStream(System.Text.Encoding.UTF8.GetBytes(json)));
        if (allowed) Assert.Equal(new Uri(former), Read().Sources[0].Formerly);
        else Assert.Throws<InvalidDataException>(Read);
    }
}
