using Azure.Monitor.OpenTelemetry.AspNetCore;
using Oggio.Application;
using Oggio.Infrastructure;
using Oggio.Api;
using Oggio.Api.Accounts;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Infrastructure;
using Microsoft.AspNetCore.ResponseCompression;
using System.Text.RegularExpressions;

var builder = WebApplication.CreateBuilder(args);

if (!string.IsNullOrEmpty(builder.Configuration["APPLICATIONINSIGHTS_CONNECTION_STRING"]))
{
    builder.Services.AddOpenTelemetry().UseAzureMonitor(options =>
    {
        options.DisableOfflineStorage = true;
        options.EnableLiveMetrics = false;
    });
}
// The framework writes about ten lines for each request. Keep its warnings and our own messages.
if (!builder.Environment.IsDevelopment()) builder.Logging.AddFilter("Microsoft.AspNetCore", LogLevel.Warning);
// Hosting's request-start and request-end messages include the full callback URL even in local development.
else builder.Logging.AddFilter("Microsoft.AspNetCore.Hosting.Diagnostics", LogLevel.Warning);
builder.Services.AddHealthChecks();
builder.Services.AddMemoryCache();
builder.Services.TryAddSingleton(TimeProvider.System);
builder.Services.AddSingleton<CreationLimiter>();
builder.Services.AddSingleton<WriteLimiter>();
builder.Services.AddSingleton<ReadLimiter>();
builder.Services.AddSingleton<EventPageLimiter>();
builder.Services.AddSingleton<AppShell>();
builder.Services.AddSingleton<EventDocument>();
builder.Services.AddSingleton<DeliveryLimits>();
builder.Services.AddResponseCompression(options =>
{
    options.EnableForHttps = true;
    // At the default fast settings gzip compresses the repeated event fields better.
    // Static assets use the SDK's precomputed Brotli and gzip variants instead.
    options.Providers.Add<GzipCompressionProvider>();
    options.Providers.Add<BrotliCompressionProvider>();
});
builder.Services.AddProblemDetails();
builder.Services.AddControllers(options => options.SuppressImplicitRequiredAttributeForNonNullableReferenceTypes = true)
    .ConfigureApiBehaviorOptions(options => options.InvalidModelStateResponseFactory = context =>
    {
        // Binding failures carry parser messages; replace them with the same safe text the validation pipeline uses.
        var problem = context.HttpContext.RequestServices.GetRequiredService<ProblemDetailsFactory>()
            .CreateProblemDetails(context.HttpContext, statusCode: 400, detail: "Check your answer.");
        return new ObjectResult(problem) { StatusCode = 400, ContentTypes = { "application/problem+json" } };
    });
builder.Services.AddOpenApi();
builder.Services.AddOggioAdmin(builder.Configuration);
builder.Services.AddOggioAccounts();
var sql = builder.Configuration.GetConnectionString("Sql");
builder.Services.AddOggioData(sql, builder.Configuration["LocalDatabase"],
    Oggio.Application.Discovery.Registry.Load(includeLocal: builder.Environment.IsDevelopment() && string.IsNullOrWhiteSpace(sql)),
    refreshingLocally: builder.Environment.IsDevelopment() && builder.Configuration.GetValue<bool>("LocalRefresh"),
    configuration: builder.Configuration);
builder.Services.AddOggioRequests();
builder.Services.AddSingleton<JobLauncher>();
builder.Services.AddSingleton<IJobLauncher>(services => services.GetRequiredService<JobLauncher>());
builder.Services.AddHostedService(services => services.GetRequiredService<JobLauncher>());
builder.Services.AddHostedService<JobReconciliation>();
if (!builder.Environment.IsEnvironment("Testing"))
{
    builder.Services.AddHostedService<ExpireTodayPlans>();
    builder.Services.AddHostedService<FilmRefresh>();
    builder.Services.AddHostedService(services => services.GetRequiredService<Oggio.Api.Email.MorningEmailJob>());
    builder.Services.AddHostedService(services => services.GetRequiredService<Oggio.Api.Push.PushJob>());
    builder.Services.AddHostedService(services => services.GetRequiredService<Oggio.Api.Email.ExportJob>());
    builder.Services.AddHostedService(services => services.GetRequiredService<Oggio.Api.Share.ShareJob>());
    if (builder.Configuration.GetValue<bool>("Collections:Enabled"))
        builder.Services.AddHostedService(services => services.GetRequiredService<CollectionSchedule>());
    if (builder.Configuration.GetValue<bool>("Collections:Emails"))
        builder.Services.AddHostedService(services => services.GetRequiredService<Oggio.Api.Email.CollectionUpdateJob>());
}
var app = builder.Build();
if (app.Environment.IsDevelopment())
{
    await using var scope = app.Services.CreateAsyncScope();
    var database = scope.ServiceProvider.GetRequiredService<FamilyDb>();
    await database.Database.MigrateAsync();
    // A local database also approves the sources this computer may import.
    if (database.Database.IsSqlite())
        await Oggio.Infrastructure.Transfer.TransferPolicy.Sync(database, Oggio.Application.Discovery.Registry.Load(includeLocal: true), [], default);
    app.MapOpenApi();
}
// The index reflects no search input or credentials.
// The SDK precompresses the family site's scripts, styles and workers.
app.UseWhen(context => HttpMethods.IsGet(context.Request.Method) &&
    (AdminHost.IsAdmin(context.Request) && (!context.Request.Path.StartsWithSegments("/api") ||
        context.Request.Path.StartsWithSegments("/api/admin/jobs")) ||
     context.Request.Path.StartsWithSegments("/api/discovery") ||
     !context.Request.Path.StartsWithSegments("/api") && !Path.HasExtension(context.Request.Path.Value)) ||
    // L2-222: the family's own file, the one POST that answers with a large body.
    context.Request.Path == "/api/account/export/download",
    branch => branch.UseResponseCompression());
app.Use(async (context, next) =>
{
    // L2-094, L2-158, L2-176: discard the whole query before any handler or error path runs.
    var account = context.Request.Path.StartsWithSegments("/api/account");
    // Capture the route before the static file fallback rewrites it to /index.html.
    var exportPage = context.Request.Path == "/account/export" || context.Request.Path == "/account/export/";
    // L2-192: an unsubscribe link signs the change, so it stays out of telemetry and caches.
    var unsubscribe = context.Request.Path.StartsWithSegments("/unsubscribe") ||
        context.Request.Path.StartsWithSegments("/api/unsubscribe");
    // L2-198: a device is named from its user agent, which is never recorded itself.
    System.Diagnostics.Activity.Current?.SetTag("user_agent.original", null);
    // L2-335: so does the link that confirms a signup.
    var confirm = Oggio.Api.Email.CollectionSignups.IsConfirm(context.Request.Path);
    if (account || unsubscribe || confirm || context.Request.Path.StartsWithSegments("/auth/google/callback"))
        System.Diagnostics.Activity.Current?.SetTag("url.query", null);
    context.Response.OnStarting(() =>
    {
        // The session determines the answer even when a limiter or the 401 handler answers first.
        if (account || context.Request.Path.StartsWithSegments("/api/share")) context.Response.Headers.AppendCommaSeparatedValues("Vary", "Cookie");
        if (unsubscribe || confirm || exportPage) context.Response.Headers.CacheControl = "no-store";
        if (exportPage || confirm) context.Response.Headers["X-Robots-Tag"] = "noindex";
        BrowserPolicy.Apply(context, app.Environment.IsDevelopment());
        return Task.CompletedTask;
    });
    await next();
});
app.UseExceptionHandler();
app.UseStatusCodePages();
app.Use(async (context, next) =>
{
    if (context.Request.Path.StartsWithSegments("/api"))
        context.Response.Headers.CacheControl = "no-store";
    else if (Program.AngularAsset().IsMatch(context.Request.Path.Value ?? ""))
        context.Response.OnStarting(() =>
        {
            if (context.Response.StatusCode is 200 or 206 or 304)
                context.Response.Headers.CacheControl = "public, max-age=31536000, immutable";
            return Task.CompletedTask;
        });
    try { await next(); }
    catch (KeyNotFoundException) { await Results.Problem(statusCode: 404).ExecuteAsync(context); }
    catch (ArgumentException ex) { await Results.Problem(statusCode: 400, detail: ex.Message).ExecuteAsync(context); }
    catch (UnauthorizedAccessException) { await Results.Problem(statusCode: 401).ExecuteAsync(context); }
    catch (DbUpdateConcurrencyException) { await Results.Problem(statusCode: 409).ExecuteAsync(context); }
    catch (RateLimitedException ex)
    {
        context.Response.Headers.RetryAfter = Math.Max(1, (int)Math.Ceiling(ex.RetryAfter.TotalSeconds)).ToString(System.Globalization.CultureInfo.InvariantCulture);
        await Results.Problem(statusCode: 429, detail: "Too many new households. Try again shortly.").ExecuteAsync(context);
    }
});
app.UseCrossSiteGuard();
app.UseBodyLimit();
// The limits below count per household, so the account session names it first.
app.UseAccountSession();
WriteLimiter.Use(app);
ReadLimiter.Use(app);
EventPageLimiter.Use(app);
DeliveryLimits.Use(app);
app.UseAdminHost();
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();
app.MapStaticAssets();
app.UseStaticFiles(); // Also support a web root supplied after publish.
app.MapFallback("/api/{**path}", () => TypedResults.Problem(statusCode: 404));
var shell = new StaticFileOptions
{
    OnPrepareResponse = file => file.Context.Response.Headers.CacheControl = "no-cache"
};
// Only these two entry routes need the sign-in module on the first paint (L2-168).
app.MapFallbackToFile("/sign-in", "auth.html", shell);
app.MapFallbackToFile("/sign-up", "auth.html", shell);
app.MapFallbackToFile("index.html", shell);
app.MapHealthChecks("/health");
app.MapControllers();
app.Run();

public partial class Program
{
    // Angular fingerprints its own imports, including lazily loaded chunks and workers.
    [GeneratedRegex(@"\A/(?:main|chunk|worker|polyfills|styles|media/[\w-]+)-[a-zA-Z0-9_-]{8}\.(?:js|css|woff2)\z")]
    internal static partial Regex AngularAsset();
}
