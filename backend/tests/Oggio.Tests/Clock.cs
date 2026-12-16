namespace Oggio.Tests;

public class Clock(DateTimeOffset now) : TimeProvider
{
    public override DateTimeOffset GetUtcNow() => now;
    public void Advance(TimeSpan duration) => now += duration;
    public void Set(DateTimeOffset instant) => now = instant;
}
