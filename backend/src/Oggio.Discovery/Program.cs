using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Configuration;
using Microsoft.EntityFrameworkCore;
using Oggio.Application;
using Oggio.Infrastructure;
using Oggio.Application.Discovery;
using MediatR;

// --region <name> limits the list or refresh to one registry region, such as Toronto.
var at = Array.IndexOf(args, "--region");
string? region = null;
if (at >= 0)
{
    if (at + 1 >= args.Length || args[at + 1].StartsWith("--"))
        throw new ArgumentException("--region needs a region name. Use --list to see them.");
    region = args[at + 1];
    args = [..args[..at], ..args[(at + 2)..]];
}

// A scheduled cloud execution always runs once. Local watch passes get fresh HTTP policy and DI scopes.
var watch = args.Contains("--watch");
do
{
    var builder = Host.CreateApplicationBuilder(args.Where(a => a != "--watch").ToArray());
    var sql = builder.Configuration.GetConnectionString("Sql");
    var registry = Registry.Load(includeLocal: builder.Environment.IsDevelopment() && string.IsNullOrWhiteSpace(sql));
    var sources = registry.Sources;
    if (region != null)
    {
        sources = sources.Where(s => s.Region.Equals(region, StringComparison.OrdinalIgnoreCase)).ToArray();
        if (sources.Length == 0)
        {
            Console.Error.WriteLine("No sources in region '{0}'. Regions: {1}.", region,
                string.Join(", ", registry.Sources.Select(s => s.Region).Distinct().Order()));
            Environment.ExitCode = 2;
            return;
        }
    }
    if (args.Contains("--list"))
    {
        foreach (var source in sources) Console.WriteLine("{0} {1} {2}", source.Region, source.Format, source.Url.Host);
        return;
    }
    var includeLibraries = builder.Configuration["export-ontario"] != null;
    var output = builder.Configuration["export-ontario"] ?? builder.Configuration["export-toronto"];
    if (output != null)
    {
        if (watch || !string.IsNullOrWhiteSpace(sql) || !Path.IsPathFullyQualified(output) || !Directory.Exists(output))
            throw new ArgumentException("Calendar exports require an existing absolute directory and local SQLite.");
        if (region != null) throw new ArgumentException("Calendar exports always include every region.");
        sources = CalendarExport.Sources(registry);
        if (includeLibraries)
            sources = [..sources, ..PublicLibrary.Approved.SelectMany(library => CalendarExport.Sources(registry, library))];
    }
    if (watch && (!builder.Environment.IsDevelopment() || !string.IsNullOrWhiteSpace(sql)))
        throw new InvalidOperationException("Continuous calendar refresh requires local development with SQLite.");
    builder.Services.AddOggioData(sql, builder.Configuration["LocalDatabase"], registry);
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
        await RefreshCalendars(host.Services, sources, output != null, watch, token);
        if (output != null && Environment.ExitCode == 0)
        {
            await using var scope = host.Services.CreateAsyncScope();
            var store = scope.ServiceProvider.GetRequiredService<IFeedStore>();
            var now = DateTimeOffset.UtcNow;
            var files = new Dictionary<string, CityCalendar>
            {
                ["toronto-v1.json"] = await CalendarExport.Create(registry, store, now, token)
            };
            if (includeLibraries)
            {
                foreach (var library in PublicLibrary.Approved)
                    files[$"calendars/{library.Key}-v1.json"] = await CalendarExport.Create(registry, store, now, token, library);
                Directory.CreateDirectory(Path.Combine(output, "calendars"));
            }
            // Validate the entire set before replacing any existing file.
            foreach (var (name, file) in files)
            {
                var path = Path.Combine(output, name);
                var temp = path + "." + Guid.NewGuid().ToString("N");
                try
                {
                    await File.WriteAllBytesAsync(temp, file.Bytes, token);
                    File.Move(temp, path, overwrite: true);
                }
                finally { File.Delete(temp); }
                Console.WriteLine("Wrote {0} public calendar bytes to {1}.", file.Bytes.Length, name);
            }
        }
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

static async Task RefreshCalendars(IServiceProvider services, Source[] sources, bool exporting, bool watch, CancellationToken token)
{
    var completed = await CalendarPass.Run(sources, services.GetRequiredService<TimeProvider>(), async (source, cancellation) =>
    {
        await using var scope = services.CreateAsyncScope();
        try
        {
            var outcome = await scope.ServiceProvider.GetRequiredService<IMediator>().Send(new Refresh(source), cancellation);
            Console.WriteLine("{0} {1} {2} {3}", source.Region, source.Format, source.Url.Host, outcome);
            if (exporting && outcome == Refresh.Unavailable) Environment.ExitCode = 1;
        }
        catch (Exception error) when (!cancellation.IsCancellationRequested)
        {
            Console.Error.WriteLine("{0} {1} failed with {2}", source.Format, source.Url.Host, error.GetType().Name);
            if (!watch) Environment.ExitCode = 1;
        }
    }, token);
    if (!completed)
    {
        Console.Error.WriteLine("Calendar refresh exceeded its {0}s budget. Unfinished feeds keep their previous data.",
            CalendarPass.Budget.TotalSeconds);
        if (!watch) Environment.ExitCode = 1;
    }
}
