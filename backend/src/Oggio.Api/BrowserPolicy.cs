namespace Oggio.Api;

internal static class BrowserPolicy
{
    // Keep this list aligned with the static calendar entry point. Only the
    // user's explicit area selection enables a request to one of these APIs.
    private const string Calendars =
        "https://query.artsdata.ca https://staging.toronto.togather.foundation https://613cal.ca " +
        "https://data.ottrec.ca https://www.donneesquebec.ca https://data.calgary.ca https://data.edmonton.ca";

    public static void Apply(HttpContext context, bool development)
    {
        var headers = context.Response.Headers;
        var admin = AdminHost.IsAdmin(context.Request);
        if (admin) headers["X-Robots-Tag"] = "noindex, nofollow";
        headers.XContentTypeOptions = "nosniff";
        headers["Referrer-Policy"] = "no-referrer";
        headers["Permissions-Policy"] = (admin ? "geolocation=()" : "geolocation=(self)") + ", camera=(), microphone=()";
        if (!development) headers.StrictTransportSecurity = "max-age=31536000; includeSubDomains";
        if (context.Response.ContentType?.StartsWith("text/html", StringComparison.OrdinalIgnoreCase) == true)
        {
            // Angular uses inline styles for components and a same-origin base for routing.
            // The family site's one image from elsewhere is a signed-in member's Google photo (L2-181).
            headers.ContentSecurityPolicy =
                "default-src 'self'; script-src 'self'; worker-src 'self'; object-src 'none'; frame-ancestors 'none'; " +
                "base-uri 'self'; form-action 'self'; style-src 'self' 'unsafe-inline'; " +
                (admin ? "img-src 'self' data: blob:; connect-src 'self'" :
                    "img-src 'self' data: https://*.googleusercontent.com; connect-src 'self' " + Calendars);
            // MediaPipe compiles the bundled WebAssembly runtime on explicit request.
            if (admin) headers.ContentSecurityPolicy = headers.ContentSecurityPolicy.ToString()
                .Replace("script-src 'self';", "script-src 'self' 'wasm-unsafe-eval';");
        }
        else if (context.Request.Path.Value?.StartsWith("/worker-", StringComparison.Ordinal) == true)
        {
            // Parsing saved pages and searching a loaded calendar require no network.
            headers.ContentSecurityPolicy = "default-src 'none'; script-src 'self'; connect-src 'none'";
        }
    }
}
