namespace Oggio.Api.Email;

/// <summary>L2-194: at most 100 emails a minute leave this server, so a fault cannot flood the provider.</summary>
public sealed class MailAllowance(TimeProvider clock)
{
    private sealed class Window(TimeProvider clock, int allowed) : SlidingWindow(clock, allowed, TimeSpan.FromMinutes(1));
    private readonly Window sent = new(clock, 100), exports = new(clock, 20);

    /// <summary>False when this minute is full. The send waits for a later sweep.</summary>
    public bool TryTake() => sent.TrySpend("mail") == null;

    /// <summary>L2-222: exports take at most a fifth of the minute, so picks are never held back by them.</summary>
    public bool TryTakeForExport() => exports.TrySpend("export") == null && TryTake();
}
