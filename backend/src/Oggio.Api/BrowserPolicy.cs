namespace Oggio.Api;

internal static class BrowserPolicy
{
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
                "base-uri 'self'; form-action 'self'; connect-src 'self'; style-src 'self' 'unsafe-inline'; " +
                (admin ? "img-src 'self' data: blob:" : "img-src 'self' data: https://*.googleusercontent.com");
            // MediaPipe compiles the bundled WebAssembly runtime on explicit request.
            if (admin) headers.ContentSecurityPolicy = headers.ContentSecurityPolicy.ToString()
                .Replace("script-src 'self';", "script-src 'self' 'wasm-unsafe-eval';");
        }
        else if (context.Request.Path.Value?.StartsWith("/worker-", StringComparison.Ordinal) == true)
        {
            // Searching loaded events requires no network.
            headers.ContentSecurityPolicy = "default-src 'none'; script-src 'self'; connect-src 'none'";
        }
    }
}
