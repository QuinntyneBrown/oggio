using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Configuration;
using Microsoft.EntityFrameworkCore;
using Oggio.Application;
using Oggio.Infrastructure;
using Oggio.Application.Discovery;
using MediatR;

using var file = File.OpenRead(Path.Combine(AppContext.BaseDirectory, "sources.json"));
var sources = Registry.Read(file).Sources;
if (args.Contains("--list"))
{
    foreach (var source in sources) Console.WriteLine("{0} {1} {2}", source.Region, source.Format, source.Url.Host);
    return;
}

// A scheduled cloud execution always runs once. Only ./start opts into a local SQLite loop.
// Each pass gets fresh HTTP policy, DI scopes and host cancellation, just like a separate invocation.
var watch = args.Contains("--watch");
do
{
    var builder = Host.CreateApplicationBuilder(args.Where(a => a != "--watch").ToArray());
    var sql = builder.Configuration.GetConnectionString("Sql");
    if (watch && (!builder.Environment.IsDevelopment() || !string.IsNullOrWhiteSpace(sql)))
        throw new InvalidOperationException("Continuous calendar refresh requires local development with SQLite.");
    builder.Services.AddOggioData(sql, builder.Configuration["LocalDatabase"]);
    builder.Services.AddOggioRequests();
    using var host = builder.Build();
    await host.StartAsync();
    var token = host.Services.GetRequiredService<IHostApplicationLifetime>().ApplicationStopping;
    try
    {
        if (string.IsNullOrWhiteSpace(sql))
        {
            await using var scope = host.Services.CreateAsyncScope();
            await scope.ServiceProvider.GetRequiredService<FamilyDb>().Database.MigrateAsync(token);
        }
        await RefreshCalendars(host.Services, token);
        if (!watch) break;
        Console.WriteLine("Next local calendar check in two hours.");
        await Task.Delay(TimeSpan.FromHours(2), token);
    }
    catch (OperationCanceledException) when (token.IsCancellationRequested)
    {
        break;
    }
    finally
    {
        await host.StopAsync();
    }
} while (watch);

async Task RefreshCalendars(IServiceProvider services, CancellationToken token)
{
    // Only unrelated publishers run concurrently. One queue per host also covers paginated calendars.
    var options = new ParallelOptions { MaxDegreeOfParallelism = 4, CancellationToken = token };
    await Parallel.ForEachAsync(sources.GroupBy(s => s.Url.Host), options, async (group, cancellation) =>
    {
        foreach (var source in group)
        {
            await using var scope = services.CreateAsyncScope();
            try
            {
                var outcome = await scope.ServiceProvider.GetRequiredService<IMediator>().Send(new Refresh(source), cancellation);
                Console.WriteLine("{0} {1} {2} {3}", source.Region, source.Format, source.Url.Host, outcome);
            }
            catch (Exception error) when (!cancellation.IsCancellationRequested)
            {
                Console.Error.WriteLine("{0} {1} failed with {2}", source.Format, source.Url.Host, error.GetType().Name);
                if (!watch) Environment.ExitCode = 1;
            }
        }
    });
}
