using Azure.Monitor.OpenTelemetry.AspNetCore;
using Oggio.Application.Outings;
using Oggio.Application;
using Oggio.Infrastructure;
using Oggio.Api;
using Microsoft.EntityFrameworkCore;
using Mediator;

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
builder.Services.AddProblemDetails();
builder.Services.AddOpenApi();
builder.Services.AddOggioData(builder.Configuration.GetConnectionString("Sql"), builder.Configuration["LocalDatabase"],
   builder.Environment.IsDevelopment() && builder.Configuration.GetValue<bool>("Samples"));
builder.Services.AddMediator(options =>
{
    options.ServiceLifetime = ServiceLifetime.Scoped;
    options.PipelineBehaviors = [typeof(RequestPipeline<,>)];
});
var app = builder.Build();
if (app.Environment.IsDevelopment())
{
    await using var scope = app.Services.CreateAsyncScope();
    await scope.ServiceProvider.GetRequiredService<FamilyDb>().Database.MigrateAsync();
    app.MapOpenApi();
}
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
app.MapHouseholds();
app.MapPlans();
app.MapGet("/api/forecast", async (string? days, HttpContext context, IMediator bus, CancellationToken token) => TypedResults.Ok(await bus.Send(new GetForecast(context.Require(), int.TryParse(days, out var count) ? count : 0), token)));
app.MapGet("/api/today", async (HttpContext context, IMediator bus, CancellationToken token) => TypedResults.Ok(await bus.Send(new GetToday(context.Require()), token)));
app.Run();

public partial class Program;
