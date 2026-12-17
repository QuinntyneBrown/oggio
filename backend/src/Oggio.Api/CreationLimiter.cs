namespace Oggio.Api;

/// <summary>
/// L2-092: a sliding window count per key, held in memory. A restart or another replica starts fresh,
/// so it limits bursts and is not a quota. Only a spent allowance counts: a refused request adds nothing.
/// </summary>
public abstract class SlidingWindow(TimeProvider clock, int allowed, TimeSpan window)
{
    private readonly Dictionary<string, Queue<DateTimeOffset>> recent = [];

    /// <summary>Null when the key may go ahead (and the allowance is spent), otherwise how long to wait.</summary>
    public TimeSpan? TrySpend(string key)
    {
        lock (recent)
        {
            var now = clock.GetUtcNow();
            foreach (var (name, queue) in recent.ToList())
            {
                while (queue.Count > 0 && now - queue.Peek() >= window) queue.Dequeue();
                if (queue.Count == 0) recent.Remove(name);
            }
            if (!recent.TryGetValue(key, out var times)) recent[key] = times = new();
            if (times.Count >= allowed) return times.Peek() + window - now;
            times.Enqueue(now);
            return null;
        }
    }
}

/// <summary>At most ten new households per client address in any 60 seconds. Reopening spends nothing.</summary>
public sealed class CreationLimiter(TimeProvider clock) : SlidingWindow(clock, Default, TimeSpan.FromSeconds(60))
{
    public const int Default = 10;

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

/// <summary>
/// At most 60 writes per household in any 60 seconds. The count is separate from creation and from
/// reads, and other households are never affected. A refused write changes nothing and spends nothing.
/// </summary>
public sealed class WriteLimiter(TimeProvider clock, int allowed = WriteLimiter.Default) : SlidingWindow(clock, allowed, TimeSpan.FromSeconds(60))
{
    /// <summary>The production allowance. Only a test passes another one.</summary>
    public const int Default = 60;

    public static void Use(WebApplication app) =>
        app.Use(async (context, next) =>
        {
            var request = context.Request;
            var write = HttpMethods.IsPost(request.Method) || HttpMethods.IsPut(request.Method) ||
                HttpMethods.IsPatch(request.Method) || HttpMethods.IsDelete(request.Method);
            // Creating a household has its own limit, and Admin writes are by signed-in people, not households.
            if (write && request.Path.StartsWithSegments("/api") && !request.Path.StartsWithSegments("/api/admin") &&
                !Accounts.AccountSession.SigningOut(request) &&
                !(HttpMethods.IsPost(request.Method) && request.Path == "/api/household") &&
                BrowserSession.Current(context) is { } household &&
                context.RequestServices.GetRequiredService<WriteLimiter>().TrySpend(household) is { } wait)
            {
                await Refuse(context, wait, "Too many changes. Try again in a moment.");
                return;
            }
            await next();
        });

    internal static Task Refuse(HttpContext context, TimeSpan wait, string detail)
    {
        context.Response.Headers.RetryAfter = Math.Max(1, (int)Math.Ceiling(wait.TotalSeconds)).ToString(System.Globalization.CultureInfo.InvariantCulture);
        return Results.Problem(statusCode: StatusCodes.Status429TooManyRequests, detail: detail).ExecuteAsync(context);
    }
}

/// <summary>L2-194: an account's own choices and subscriptions, and guesses at unsubscribe links.</summary>
public sealed class DeliveryLimits(TimeProvider clock)
{
    private sealed class Window(TimeProvider clock, int allowed) : SlidingWindow(clock, allowed, TimeSpan.FromSeconds(60));
    private sealed class Hourly(TimeProvider clock, int allowed) : SlidingWindow(clock, allowed, TimeSpan.FromHours(1));
    private readonly Window choices = new(clock, 30), subscriptions = new(clock, 10), links = new(clock, 20);
    private readonly Window exports = new(clock, 10), downloadAddresses = new(clock, 30), closingAddresses = new(clock, 30);
    // L2-220: an account is closed once, so a sixth attempt in an hour is not a family retrying.
    private readonly Hourly closings = new(clock, 5);
    // L2-291: an account may share with no household, so the household limits never see it.
    private readonly Window sharing = new(clock, 60);
    // L2-207: listing and ending devices.
    private readonly Window lists = new(clock, 60), endings = new(clock, 10), endingAddresses = new(clock, 30);

    // L2-341 criterion 6: an address may be anyone's, so one caller cannot type many.
    private readonly Window signups = new(clock, 10);
    // L2-337 criterion 7: a test email of a collection goes to the admin who asks for it.
    private readonly Hourly tests = new(clock, 5);
    /// <summary>Null when this admin may have another test email, otherwise how long to wait.</summary>
    internal TimeSpan? TestEmail(string admin) => tests.TrySpend(admin);

    public static void Use(WebApplication app) =>
        app.Use(async (context, next) =>
        {
            var request = context.Request;
            var limits = context.RequestServices.GetRequiredService<DeliveryLimits>();
            var account = Accounts.AccountSession.Current(context)?.Account.ToString();
            (SlidingWindow? Window, string? Key) spent =
                request.Path.StartsWithSegments("/unsubscribe") && HttpMethods.IsPost(request.Method) ||
                request.Path.StartsWithSegments("/api/unsubscribe") ||
                request.Path.StartsWithSegments("/api/collections") && Email.CollectionSignups.IsConfirm(request.Path)
                    ? (limits.links, CreationLimiter.Address(context))
                : request.Path.StartsWithSegments("/api/collections") && HttpMethods.IsPost(request.Method)
                    ? (limits.signups, CreationLimiter.Address(context))
                : request.Path.StartsWithSegments("/api/account/preferences") && HttpMethods.IsPatch(request.Method)
                    ? (limits.choices, account)
                : request.Path.StartsWithSegments("/api/account/push-subscription") ? (limits.subscriptions, account)
                : request.Path.StartsWithSegments("/api/share") ? (limits.sharing, account)
                : request.Path.StartsWithSegments("/api/account/export") ? (limits.exports, account)
                : request.Path == "/api/account" && HttpMethods.IsDelete(request.Method) ? (limits.closings, account)
                : request.Path.StartsWithSegments("/api/account/sessions")
                    ? (HttpMethods.IsGet(request.Method) ? limits.lists : limits.endings, account)
                : (null, null);
            if (request.Path.StartsWithSegments("/api/account/sessions/revoke-others") &&
                limits.endingAddresses.TrySpend(CreationLimiter.Address(context)) is { } pause)
            {
                await WriteLimiter.Refuse(context, pause, "Too many requests. Try again in a moment.");
                return;
            }
            var busy = request.Path == "/api/account/export/download" ? limits.downloadAddresses
                : request.Path == "/api/account" && HttpMethods.IsDelete(request.Method) ? limits.closingAddresses : null;
            if (busy?.TrySpend(CreationLimiter.Address(context)) is { } hold)
            {
                await WriteLimiter.Refuse(context, hold, "Too many requests. Try again in a moment.");
                return;
            }
            if (spent is ({ } window, { } key) && window.TrySpend(key) is { } wait)
            {
                await WriteLimiter.Refuse(context, wait, "Too many requests. Try again in a moment.");
                return;
            }
            await next();
        });
}

/// <summary>
/// At most 120 household reads in any 60 seconds, counted apart from writes. Only a read that carries a
/// household cookie counts, so the public pages, Admin and other households are unaffected.
/// </summary>
public sealed class ReadLimiter(TimeProvider clock, int allowed = ReadLimiter.Default) : SlidingWindow(clock, allowed, TimeSpan.FromSeconds(60))
{
    /// <summary>The production allowance. Only a test passes another one.</summary>
    public const int Default = 120;

    public static void Use(WebApplication app) =>
        app.Use(async (context, next) =>
        {
            var request = context.Request;
            if ((HttpMethods.IsGet(request.Method) || HttpMethods.IsHead(request.Method)) &&
                request.Path.StartsWithSegments("/api") && !request.Path.StartsWithSegments("/api/admin") &&
                BrowserSession.Current(context) is { } household &&
                context.RequestServices.GetRequiredService<ReadLimiter>().TrySpend(household) is { } wait)
            {
                await WriteLimiter.Refuse(context, wait, "Too many requests. Try again in a moment.");
                return;
            }
            await next();
        });
}
