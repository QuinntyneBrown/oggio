// Acceptance Test
// Traces to: L2-100
// Description: Verify the refresh pass cancels at 440 seconds, works on at most four hosts at once, keeps each host sequential and starts no feed after a stall or shutdown.
using Oggio.Application.Discovery;

namespace Oggio.Tests;

public class CalendarPassTests
{
    private sealed class PassClock : TimeProvider
    {
        private Action? expire;
        public TimeSpan Due { get; private set; }

        public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period)
        {
            Due = dueTime;
            expire = () => callback(state);
            return base.CreateTimer(callback, state, Timeout.InfiniteTimeSpan, Timeout.InfiniteTimeSpan);
        }

        public void Expire() => expire!();
    }

    [Fact]
    public async Task Refreshes_all_sources_with_at_most_four_active_hosts_and_never_overlaps_a_host()
    {
        var sources = Registry.Load().Sources;
        var longest = sources.GroupBy(s => s.Url.Host).MaxBy(g => g.Count())!.Key;
        var busy = new HashSet<string>();
        var visited = new List<Source>();
        var ready = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var completed = await CalendarPass.Run(sources, TimeProvider.System, async (source, cancellation) =>
        {
            lock (busy)
            {
                Assert.True(busy.Add(source.Url.Host));
                Assert.InRange(busy.Count, 1, 4);
                visited.Add(source);
                if (busy.Count == 4) ready.TrySetResult();
            }
            await ready.Task.WaitAsync(TimeSpan.FromSeconds(5), cancellation);
            await Task.Yield();
            lock (busy) Assert.True(busy.Remove(source.Url.Host));
        }, CancellationToken.None);

        Assert.True(completed);
        Assert.Contains(longest, visited.Take(4).Select(s => s.Url.Host));
        Assert.Equal(sources.Length, visited.Count);
        foreach (var group in sources.GroupBy(s => s.Url.Host))
            Assert.Equal(group, visited.Where(s => s.Url.Host == group.Key));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Cancels_a_stalled_publisher_without_starting_its_next_feed(bool shutdown)
    {
        var clock = new PassClock();
        using var stopping = new CancellationTokenSource();
        var first = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var sources = Registry.Load().Sources.GroupBy(s => s.Url.Host).First(g => g.Count() > 1);
        var calls = 0;
        var pass = CalendarPass.Run(sources, clock, async (_, cancellation) =>
        {
            Interlocked.Increment(ref calls);
            first.TrySetResult();
            await Task.Delay(Timeout.InfiniteTimeSpan, cancellation);
        }, stopping.Token);
        await first.Task.WaitAsync(TimeSpan.FromSeconds(5));
        Assert.Equal(TimeSpan.FromSeconds(440), clock.Due);
        if (shutdown)
        {
            stopping.Cancel();
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => pass.WaitAsync(TimeSpan.FromSeconds(5)));
        }
        else
        {
            clock.Expire();
            Assert.False(await pass.WaitAsync(TimeSpan.FromSeconds(5)));
        }
        Assert.Equal(1, calls);
    }

    [Fact]
    public async Task GivesTheFirstFourSlotsToLargerPageBudgetsEvenWithOneFeedPerHost()
    {
        static Source Feed(string name) => new("Here", "rss", new("https://" + name + ".example.org/events"),
            "UTC", true, "https://example.org/terms", []);
        Source[] small = [Feed("single"), Feed("pair"), Feed("pair") with { Url = new("https://pair.example.org/main") },
            Feed("offline") with { Approved = false, DetailPath = "/detail/" }];
        Source[] large = [
            Feed("series") with { Format = "local-program", DetailPath = "/events/" },
            Feed("paging") with { Format = "local-schema" },
            Feed("sports") with { Format = "local-venue", AccompaniedTeamGames = new("https://sports.example.org/teams") },
            Feed("cards") with { Format = "local-venue", DetailPath = "/tickets/" }
        ];
        var first = new List<Source>();
        var ready = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        Assert.True(await CalendarPass.Run(small.Concat(large), TimeProvider.System, async (source, token) =>
        {
            lock (first)
            {
                if (first.Count < 4) first.Add(source);
                if (first.Count == 4) ready.TrySetResult();
            }
            await ready.Task.WaitAsync(TimeSpan.FromSeconds(5), token);
        }, default));
        Assert.Equal(large.OrderBy(s => s.Url.Host), first.OrderBy(s => s.Url.Host));
    }
}
