using Microsoft.AspNetCore.WebUtilities;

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
        services.AddScoped<EmailPreferences>();
        services.AddSingleton<UnsubscribeTokens>();
        services.AddScoped<Share.ShareContacts>();
        services.AddScoped<Share.ShareSettings>();
        services.AddScoped<Share.ShareStops>();
        services.AddScoped<Share.ShareEvents>();
        services.AddScoped<Share.ShareQueue>();
        services.AddSingleton<Share.ShareEventIndex>();
        services.AddSingleton<Share.ShareJob>();
        services.AddSingleton<Email.MorningEmailJob>();
        services.AddScoped<Email.MailAllowance>();
        services.AddSingleton<Email.IMailSender, Email.SmtpMailSender>();
        services.AddSingleton<Push.PushJob>();
        services.AddSingleton<ExportSeal>();
        services.AddScoped<ExportStore>();
        services.AddScoped<ExportBuilder>();
        services.AddSingleton<Email.ExportJob>();
        services.AddHttpClient(Push.PushJob.Client, client => client.Timeout = TimeSpan.FromSeconds(10))
            .ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler { AllowAutoRedirect = false });
        services.AddSingleton<DeviceCity>();
        services.AddSingleton<GoogleSignIn>();
        services.AddHostedService<ExpirePendingIdentities>();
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
    /// <summary>The address when it is safe to follow, otherwise null. Nothing is reported for a bad one.</summary>
    public static string? Sanitize(string? address)
    {
        if (address is not { Length: > 0 and <= 256 } || address.Any(char.IsWhiteSpace)) return null;
        // Match the literal path before decoding. No encoded separators, dot segments or auth loops.
        var path = address.Split('?', '#')[0];
        if (!KnownPath(path)) return null;
        for (var i = 0; i < address.Length; i++)
            if (address[i] == '%' && !Uri.IsHexEncoding(address, i)) return null;
        var decoded = System.Net.WebUtility.UrlDecode(address);
        return decoded.Any(c => c is '\\' or '\uFFFD' || char.IsControl(c)) ? null : address;
    }

    private static bool KnownPath(string path) => path.Split('/') switch
    {
        ["", "" or "today" or "ahead" or "plans" or "forecast" or "commitments" or "household" or "account"
            or "explore" or "terms" or "privacy" or "unavailable"] => true,
        ["", "account", "export"] => true,
        ["", "share", "event", var id] => id.Length is 16 or 64 && id.All(char.IsAsciiHexDigit),
        ["", "share", "film", var id] => id.TrimStart('-') is { Length: > 0 and <= 10 } number && id.Length - number.Length <= 1 && number.All(char.IsAsciiDigit),
        ["", "setup", var key] => key == "commitments" || Section(key),
        ["", "household", "edit", var key] => Section(key),
        ["", "household", "edit", "children", var number, "name"] => number is "10" or [>= '1' and <= '9'],
        _ => false,
    };

    private static bool Section(string key) => key is "about" or "partner" or "children" or "faith" or "location" or "driving";

    /// <summary>My Account, Share and the public pages open even before setup is finished.</summary>
    public static bool NeedsSetup(string address) =>
        address.Split('?', '#')[0] is not ("/account" or "/account/export" or "/explore" or "/films" or "/terms" or "/privacy" or "/unavailable")
        && !address.StartsWith("/share/", StringComparison.Ordinal);

    public static string Carry(string page, string? target) =>
        target == null ? page : QueryHelpers.AddQueryString(page, "return", target);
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
