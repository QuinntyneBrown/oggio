using Azure.Monitor.OpenTelemetry.AspNetCore;
using Oggio.Application;
using Oggio.Infrastructure;
using Oggio.Api;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

if (!string.IsNullOrEmpty(builder.Configuration["APPLICATIONINSIGHTS_CONNECTION_STRING"]))
{
    builder.Services.AddOpenTelemetry().UseAzureMonitor(options =>
    {
        options.DisableOfflineStorage = true;
        options.EnableLiveMetrics = false;
    });
}
builder.Services.AddHealthChecks();
builder.Services.AddResponseCompression(options => options.EnableForHttps = true);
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
builder.Services.AddOggioData(builder.Configuration.GetConnectionString("Sql"), builder.Configuration["LocalDatabase"],
    refreshingLocally: builder.Environment.IsDevelopment() && builder.Configuration.GetValue<bool>("LocalCalendarRefresh"));
builder.Services.AddOggioRequests();
var app = builder.Build();
if (app.Environment.IsDevelopment())
{
    await using var scope = app.Services.CreateAsyncScope();
    await scope.ServiceProvider.GetRequiredService<FamilyDb>().Database.MigrateAsync();
    app.MapOpenApi();
}
// Only the read-only discovery payload is large. It reflects no search input and contains no secrets.
app.UseWhen(context => context.Request.Path.StartsWithSegments("/api/discovery"),
    branch => branch.UseResponseCompression());
app.UseExceptionHandler();
app.UseStatusCodePages();
app.Use(async (context, next) =>
{
    if (context.Request.Path.StartsWithSegments("/api")) context.Response.Headers.CacheControl = "no-store";
    try { await next(); }
    catch (KeyNotFoundException) { await Results.Problem(statusCode: 404).ExecuteAsync(context); }
    catch (ArgumentException ex) { await Results.Problem(statusCode: 400, detail: ex.Message).ExecuteAsync(context); }
    catch (UnauthorizedAccessException) { await Results.Problem(statusCode: 401).ExecuteAsync(context); }
    catch (DbUpdateConcurrencyException) { await Results.Problem(statusCode: 409).ExecuteAsync(context); }
});
app.UseStaticFiles();
app.MapFallback("/api/{**path}", () => TypedResults.Problem(statusCode: 404));
app.MapFallbackToFile("index.html");
app.MapHealthChecks("/health");
app.MapControllers();
app.Run();

public partial class Program;
