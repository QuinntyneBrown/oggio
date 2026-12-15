namespace Oggio.Api;

/// <summary>
/// L2-092: at most ten new households per client address in any 60 seconds. The count is in memory,
/// so a restart or another replica starts fresh; it limits bursts and is not a quota. Only a creation
/// spends an allowance. A refused request spends nothing and creates nothing.
/// </summary>
public sealed class CreationLimiter(TimeProvider clock)
{
    public const int Allowed = 10;
    public static readonly TimeSpan Window = TimeSpan.FromSeconds(60);
    private readonly Dictionary<string, Queue<DateTimeOffset>> recent = [];

    /// <summary>Null when the client may create now (and the allowance is spent), otherwise how long to wait.</summary>
    public TimeSpan? TrySpend(string address)
    {
        lock (recent)
        {
            var now = clock.GetUtcNow();
            foreach (var (key, queue) in recent.ToList())
            {
                while (queue.Count > 0 && now - queue.Peek() >= Window) queue.Dequeue();
                if (queue.Count == 0) recent.Remove(key);
            }
            if (!recent.TryGetValue(address, out var times)) recent[address] = times = new();
            if (times.Count >= Allowed) return times.Peek() + Window - now;
            times.Enqueue(now);
            return null;
        }
    }

    /// <summary>
    /// The address the ingress saw. The platform appends it to X-Forwarded-For, so the last entry is
    /// the one a caller cannot choose; the connection address is used when there is no proxy.
    /// </summary>
    public static string Address(HttpContext context)
    {
        var forwarded = context.Request.Headers["X-Forwarded-For"].ToString().Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
        return forwarded.Length > 0 ? forwarded[^1] : context.Connection.RemoteIpAddress?.ToString() ?? "unknown";
    }
}
