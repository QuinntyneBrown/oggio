namespace Oggio.Api;

/// <summary>
/// L2-091: a write to the API must come from the app's own pages. A foreign <c>Origin</c> or a
/// cross-site <c>Sec-Fetch-Site</c> is refused before anything is read or changed, and each check
/// refuses on its own. A request with neither header (a script, a test, an older browser) is allowed:
/// the browsers that matter send both, and the session cookie is SameSite=Lax. Reads are never refused.
/// The Admin writes keep their additional <c>X-Oggio-Admin</c> check, and the Google return is a GET.
/// </summary>
internal static class CrossSiteGuard
{
    public static void UseCrossSiteGuard(this WebApplication app) =>
        app.Use(async (context, next) =>
        {
            if (context.Request.Path.StartsWithSegments("/api") && Refuses(context.Request))
            {
                await Results.Problem(statusCode: StatusCodes.Status403Forbidden).ExecuteAsync(context);
                return;
            }
            await next();
        });

    internal static bool Refuses(HttpRequest request)
    {
        if (HttpMethods.IsGet(request.Method) || HttpMethods.IsHead(request.Method) || HttpMethods.IsOptions(request.Method))
            return false;
        var site = request.Headers["Sec-Fetch-Site"].ToString();
        if (site.Equals("cross-site", StringComparison.OrdinalIgnoreCase)) return true;
        var origin = request.Headers.Origin;
        if (origin.Count == 0) return false;
        // The TLS ingress hides the scheme from the app, so compare the host and port.
        return origin.Count > 1 || !Uri.TryCreate(origin[0], UriKind.Absolute, out var from) ||
            !string.Equals(new HostString(from.Authority).Value, request.Host.Value, StringComparison.OrdinalIgnoreCase);
    }
}
