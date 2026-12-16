namespace Oggio.Api.Accounts;

/// <summary>L2-164: at most ten sign-in starts per client address in any 60 seconds.</summary>
public sealed class SignInStarts(TimeProvider clock) : SlidingWindow(clock, 10, TimeSpan.FromSeconds(60));

/// <summary>L2-164: at most thirty returns from Google per client address in any 60 seconds.</summary>
public sealed class SignInReturns(TimeProvider clock) : SlidingWindow(clock, 30, TimeSpan.FromSeconds(60));

/// <summary>L2-172: at most thirty sign-outs per client address in any 60 seconds.</summary>
public sealed class SignOuts(TimeProvider clock) : SlidingWindow(clock, 30, TimeSpan.FromSeconds(60));

internal static class AccountServices
{
    /// <summary>The host Google returns to. Its registered address is exact (L2-161).</summary>
    private const string Host = "oggio.ca";

    public static void AddOggioAccounts(this IServiceCollection services)
    {
        services.AddScoped<AccountStore>();
        services.AddSingleton<GoogleSignIn>();
        services.AddSingleton<SignInStarts>();
        services.AddSingleton<SignInReturns>();
        services.AddSingleton<SignOuts>();
        services.AddHttpClient(GoogleSignIn.Client, client => client.Timeout = TimeSpan.FromSeconds(10));
    }

    /// <summary>
    /// The address Google sends the browser back to. Production names the public host itself, because
    /// the ingress hides the scheme and a request can arrive under another host name.
    /// </summary>
    public static string Callback(HttpRequest request, IHostEnvironment environment) =>
        environment.IsProduction() ? $"https://{Host}/auth/google/callback" : $"{request.Scheme}://{request.Host}/auth/google/callback";
}

/// <summary>L2-163: where a visitor goes after signing in. Only a path of this app is accepted.</summary>
internal static class ReturnAddress
{
    private static readonly string[] Routes = ["today", "ahead", "plans", "household", "account", "explore", "setup"];

    /// <summary>The address when it is safe to follow, otherwise null. Nothing is reported for a bad one.</summary>
    public static string? Sanitize(string? address)
    {
        if (address is not { Length: > 0 and <= 256 } || address[0] != '/' || address.StartsWith("//", StringComparison.Ordinal)) return null;
        if (address.Any(c => c == '\\' || char.IsControl(c))) return null;
        var path = address.Split('?', '#')[0];
        if (path == "/") return address;
        var first = path.Split('/', StringSplitOptions.RemoveEmptyEntries).FirstOrDefault();
        return Routes.Contains(first) ? address : null;
    }

    /// <summary>L2-174: My Account opens before setup is finished, so a family can always sign out.</summary>
    public static bool NeedsSetup(string address) => !address.Split('?', '#')[0].StartsWith("/account", StringComparison.Ordinal);
}

/// <summary>
/// L2-198: names a signed-in browser by its family and system, such as "Chrome on Mac". The raw
/// user-agent string is read once and never stored.
/// </summary>
internal static class DeviceName
{
    public static string From(string? agent)
    {
        agent ??= "";
        bool Has(string part) => agent.Contains(part, StringComparison.Ordinal);
        var browser = Has("Edg/") || Has("EdgA/") || Has("EdgiOS/") ? "Edge" :
            Has("OPR/") || Has("Opera") ? "Opera" :
            Has("SamsungBrowser/") ? "Samsung Internet" :
            Has("Brave") ? "Brave" :
            Has("Firefox/") || Has("FxiOS/") ? "Firefox" :
            Has("Chrome/") || Has("CriOS/") ? "Chrome" :
            Has("Safari/") || Has("AppleWebKit/") && (Has("iPhone") || Has("iPad")) ? "Safari" : null;
        var system = Has("iPhone") ? "iPhone" : Has("iPad") ? "iPad" : Has("Android") ? "Android" :
            Has("CrOS") ? "ChromeOS" : Has("Windows") ? "Windows" : Has("Macintosh") || Has("Mac OS X") ? "Mac" :
            Has("Linux") || Has("X11") ? "Linux" : null;
        return (browser, system) switch
        {
            (not null, not null) => $"{browser} on {system}",
            (not null, null) => browser,
            (null, not null) => $"Browser on {system}",
            _ => "Unknown device",
        };
    }
}
