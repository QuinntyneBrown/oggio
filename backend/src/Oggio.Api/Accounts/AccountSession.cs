using System.Security.Cryptography;

namespace Oggio.Api.Accounts;

/// <summary>The cookies of optional family accounts (L2-161, L2-162). Each value is 256 random bits.</summary>
internal static class AccountCookies
{
    public const string Session = "__Host-oggio-session";
    /// <summary>Binds a browser to its sign-in attempt for ten minutes.</summary>
    public const string Attempt = "__Host-oggio-auth";

    /// <summary>
    /// Tells the app's scripts that this browser may be signed in, so an anonymous household never
    /// asks who is signed in (L2-180). It is no secret: the session cookie alone signs a browser in.
    /// </summary>
    public const string SignedIn = "__Host-oggio-account";

    public static CookieOptions SessionOptions => Options(AccountStore.Idle);
    public static CookieOptions SignedInOptions => Options(AccountStore.Idle, script: true);
    public static CookieOptions AttemptOptions => Options(TimeSpan.FromMinutes(10));
    /// <summary>Clears a cookie with the attributes it was set with.</summary>
    public static CookieOptions Expired => Options(TimeSpan.Zero);
    public static CookieOptions SignedInExpired => Options(TimeSpan.Zero, script: true);

    private static CookieOptions Options(TimeSpan age, bool script = false) =>
        new() { HttpOnly = !script, Secure = true, SameSite = SameSiteMode.Lax, Path = "/", MaxAge = age };

    /// <summary>Signs this browser in for 30 days from now.</summary>
    public static void Append(HttpResponse response, string session)
    {
        response.Cookies.Append(Session, session, SessionOptions);
        response.Cookies.Append(SignedIn, "1", SignedInOptions);
    }

    public static string New() => Convert.ToHexString(RandomNumberGenerator.GetBytes(32));

    /// <summary>
    /// A household cookie lent to a browser that signed in. Lower case tells it apart from the cookie
    /// that names a household row, so only a lent cookie costs a lookup.
    /// </summary>
    public static string NewKey()
    {
        while (true)
        {
            var raw = Convert.ToHexStringLower(RandomNumberGenerator.GetBytes(32));
            if (IsKey(raw)) return raw;
        }
    }

    public static bool IsKey(string raw) => raw.All(char.IsAsciiHexDigitLower) && raw.Any(char.IsAsciiLetter);

    /// <summary>The stored form of a cookie this browser sent, or null when it sent none.</summary>
    public static string? Read(HttpContext context, string name) =>
        context.Request.Cookies[name] is { Length: 64 } raw ? BrowserSession.Hash(raw) : null;
}

/// <summary>
/// Works out, once per API request, who is signed in and which household the request opens.
/// L2-160: a signed-in account's household wins over the browser's own; without one, the browser's
/// cookie opens its household as before.
/// </summary>
internal static class AccountSession
{
    private const string Item = "oggio.account";

    public static SignedIn? Current(HttpContext context) => context.Items[Item] as SignedIn;

    // L2-177: signing out needs the session hash alone, even when the profile or household cannot be read.
    public static bool SigningOut(HttpRequest request) => HttpMethods.IsPost(request.Method) &&
        (request.Path == "/api/auth/sign-out" || request.Path == "/api/auth/sign-out/");

    public static void UseAccountSession(this WebApplication app) =>
        app.Use(async (context, next) =>
        {
            var path = context.Request.Path;
            // With accounts switched off no cookie of theirs is honoured and their tables are never read.
            // Public event and sender responses cannot renew a session or carry Set-Cookie.
            var publicEvent = path.StartsWithSegments("/api/event-pages") &&
                !path.Value!.TrimEnd('/').EndsWith("/member", StringComparison.OrdinalIgnoreCase);
            if (!publicEvent && path.StartsWithSegments("/api") && !path.StartsWithSegments("/api/admin") && !SigningOut(context.Request) &&
                context.RequestServices.GetRequiredService<GoogleSignIn>().Configured)
            {
                var signedIn = await Resume(context);
                if (signedIn != null) context.Items[Item] = signedIn;
                // An account whose household was deleted has no household. A separate anonymous
                // cookie on this browser is for use only after sign-out.
                context.Items[BrowserSession.Item] = signedIn == null ? await Household(context) : signedIn.Household;
            }
            await next();
        });

    private static async Task<SignedIn?> Resume(HttpContext context)
    {
        if (AccountCookies.Read(context, AccountCookies.Session) is not { } session) return null;
        var store = context.RequestServices.GetRequiredService<AccountStore>();
        var signedIn = await store.Resume(session, context.RequestAborted);
        if (signedIn == null && await store.EndedElsewhere(session, context.RequestAborted))
            context.Response.Cookies.Append(AccountCookies.Session, "", AccountCookies.Expired);
        // L2-200: using a session renews its 30 days.
        if (signedIn?.Renewed == true) AccountCookies.Append(context.Response, context.Request.Cookies[AccountCookies.Session]!);
        return signedIn;
    }

    /// <summary>The household this browser's own cookie opens, with no account involved.</summary>
    public static async Task<string?> Household(HttpContext context)
    {
        if (context.Request.Cookies[BrowserSession.Cookie] is not { Length: 64 } raw) return null;
        if (!AccountCookies.IsKey(raw)) return BrowserSession.Hash(raw);
        return await context.RequestServices.GetRequiredService<AccountStore>().Key(BrowserSession.Hash(raw), context.RequestAborted);
    }
}
