namespace Oggio.Api.Email;

/// <summary>L2-194: at most 100 emails a minute leave this server, so a fault cannot flood the provider.</summary>
public sealed class MailAllowance(TimeProvider clock)
{
    private sealed class Window(TimeProvider clock) : SlidingWindow(clock, 100, TimeSpan.FromMinutes(1));
    private readonly Window sent = new(clock);

    /// <summary>False when this minute is full. The send waits for a later sweep.</summary>
    public bool TryTake() => sent.TrySpend("mail") == null;
}
