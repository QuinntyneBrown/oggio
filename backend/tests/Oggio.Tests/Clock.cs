namespace Oggio.Tests;

public class Clock(DateTimeOffset now) : TimeProvider
{
    public override DateTimeOffset GetUtcNow() => now;
    public void Advance(TimeSpan duration) => now += duration;
    public void Set(DateTimeOffset instant) => now = instant;
    // Set to let a deadline pass without waiting for it.
    public TimeSpan? Hasten { get; set; }
    public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan due, TimeSpan period) =>
        base.CreateTimer(callback, state, Hasten is { } soon && due > soon ? soon : due, period);
}
