using Microsoft.Extensions.FileProviders;

namespace Oggio.Api;

internal static class AdminHost
{
    private const string Host = "admin.oggio.ca";

    public static bool IsAdmin(HttpRequest request) =>
        request.Host.Host.Equals(Host, StringComparison.OrdinalIgnoreCase);

    // Route before the SDK's static assets. Both apps have an index.html and
    // can have identically named chunks. Neither web root contains the other.
    public static void UseAdminHost(this WebApplication app)
    {
        app.Use(async (context, next) =>
        {
            var request = context.Request;
            var path = request.Path;
            if (IsAdmin(request) && app.Environment.IsProduction())
            {
                // Azure terminates TLS at the HTTPS-only ingress. Generate the
                // registered Google callback without trusting forwarded headers.
                request.Scheme = Uri.UriSchemeHttps;
                request.Host = new HostString(Host);
            }
            if (path.StartsWithSegments("/api") && !AllowsApi(request, app.Environment.IsDevelopment()))
            {
                await Results.Problem(statusCode: 404).ExecuteAsync(context);
                return;
            }
            await next();
        });

        app.MapWhen(context => IsAdmin(context.Request) &&
            !context.Request.Path.StartsWithSegments("/api") && context.Request.Path != "/health", admin =>
        {
            var root = Path.Combine(AppContext.BaseDirectory, "admin");
            if (Directory.Exists(root))
            {
                var files = new PhysicalFileProvider(root);
                app.Lifetime.ApplicationStopped.Register(files.Dispose);
                admin.Use((context, next) =>
                {
                    if (!Path.HasExtension(context.Request.Path.Value)) context.Request.Path = "/index.html";
                    return next(context);
                });
                admin.UseStaticFiles(new StaticFileOptions
                {
                    FileProvider = files,
                    OnPrepareResponse = file =>
                    {
                        if (file.Context.Request.Path == "/index.html")
                            file.Context.Response.Headers.CacheControl = "no-cache";
                    }
                });
            }
            admin.Run(context => Results.NotFound().ExecuteAsync(context));
        });
    }

    private static bool AllowsApi(HttpRequest request, bool development)
    {
        if (request.Path.StartsWithSegments("/api/admin"))
            return IsAdmin(request) || development && request.Host.Host is "localhost" or "127.0.0.1" or "[::1]";
        if (!IsAdmin(request)) return true;
        return (request.Path.StartsWithSegments("/api/home-pick") || request.Path.StartsWithSegments("/api/films")) &&
            (HttpMethods.IsGet(request.Method) || HttpMethods.IsHead(request.Method));
    }
}
