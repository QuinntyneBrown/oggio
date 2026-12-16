using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Configuration;
using Microsoft.EntityFrameworkCore;
using Oggio.Application;
using Oggio.Infrastructure;
using Oggio.Infrastructure.Discovery;
using Oggio.Application.Discovery;
using Oggio.Application.Outings;
using Oggio.Domain;
using MediatR;

if (args.Contains("--score-events"))
{
    Environment.ExitCode = args is ["--score-events"] ? await ScoreCommand.Run() : 2;
    return;
}

if (args.Contains("--recheck-plan") && args[0] != "--families")
{
    Console.Error.WriteLine("Use --recheck-plan with --families.");
    Environment.ExitCode = 2;
    return;
}
if (args.Contains("--inventory") && (args[0] != "--families" || !args.Contains("--all")))
{
    Console.Error.WriteLine("Use --inventory with --families and --all.");
    Environment.ExitCode = 2;
    return;
}
if (args.Contains("--lineup") || args.Contains("--families") || args.Contains("--school-release"))
{
    var families = args[0] == "--families";
    var school = args[0] == "--school-release";
    if (!families && !school && (args is not ["--lineup", _, ..] || args[1].StartsWith("--")))
    {
        Console.Error.WriteLine("Use --lineup followed by a city or postal area.");
        Environment.ExitCode = 2;
        return;
    }
    var local = Host.CreateApplicationBuilder();
    if (families || school) local.Logging.AddConsole(options => options.LogToStandardErrorThreshold = LogLevel.Trace);
    if (!local.Environment.IsDevelopment() || !string.IsNullOrWhiteSpace(local.Configuration.GetConnectionString("Sql")))
        throw new InvalidOperationException("Lineups require local development with SQLite.");
    local.Services.AddOggioData(null, local.Configuration["LocalDatabase"], Registry.Load(includeLocal: true));
    using var app = local.Build();
    await using var scope = app.Services.CreateAsyncScope();
    var services = scope.ServiceProvider;
    if (school)
    {
        Environment.ExitCode = await FamilyReport.School(args[1..], services);
        return;
    }
    if (families)
    {
        Environment.ExitCode = await FamilyReport.Run(args[1..], services);
        return;
    }
    var area = args[1];
    var catalog = services.GetRequiredService<Catalog>();
    LineupProfile? preferences;
    try { preferences = LineupOptions.Parse(args[2..], catalog); }
    catch (ArgumentException error)
    {
        Console.Error.WriteLine(error.Message);
        Environment.ExitCode = 2;
        return;
    }
    var origin = Place.Find(area, catalog);
    if (origin == null)
    {
        Console.Error.WriteLine("Unknown city or postal area.");
        Environment.ExitCode = 2;
        return;
    }
    if (!await services.GetRequiredService<FamilyDb>().Database.CanConnectAsync())
    {
        Console.Error.WriteLine("No local calendar yet. Run ingest first.");
        Environment.ExitCode = 1;
        return;
    }
    var events = await services.GetRequiredService<IListings>().Read(default);
    var results = LiveLineup.Find(origin, events, services.GetRequiredService<ITravel>(), DateTimeOffset.UtcNow, catalog, preferences);
    var profile = preferences ?? catalog.Lineup!;
    Console.WriteLine("{0} · next {1} days · estimated {2} up to {3} minutes · {4}",
        profile.Interests.Length == 0 ? "All interests" : string.Join(", ", profile.Interests),
        profile.Days, profile.Walk ? "walk" : "drive", profile.Minutes, origin.Zone);
    if (results.Length == 0) Console.WriteLine("No matching listings. Run ingest to refresh due sources.");
    foreach (var group in results.GroupBy(x => preferences == null && LiveLineup.Highlight(x.Event)))
    {
        if (preferences == null) Console.WriteLine(group.Key ? "Games, tours and headliners" : "More live events");
        foreach (var result in group)
        {
            var start = TimeZoneInfo.ConvertTimeBySystemTimeZoneId(result.Event.Start, origin.Zone);
            Console.WriteLine("{0:ddd MMM dd HH:mm} | {1} | {2} | ~{3} min | {4}", start, result.Event.Title,
                result.Event.Venue, result.Minutes, result.Event.Url);
        }
    }
    return;
}

// Releases run this once in Azure, with an identity that can change the schema.
if (args is ["--migrate"])
{
    var release = Host.CreateApplicationBuilder();
    var target = release.Configuration.GetConnectionString("Sql");
    if (string.IsNullOrWhiteSpace(target)) throw new InvalidOperationException("Migrations need ConnectionStrings:Sql.");
    release.Services.AddOggioData(target, null);
    using var app = release.Build();
    await using var scope = app.Services.CreateAsyncScope();
    var database = scope.ServiceProvider.GetRequiredService<FamilyDb>().Database;
    var pending = (await database.GetPendingMigrationsAsync()).ToArray();
    await database.MigrateAsync();
    Console.WriteLine("Applied {0} migrations.", pending.Length);
    return;
}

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

var selector = Array.FindIndex(args, a => a.StartsWith("--source", StringComparison.OrdinalIgnoreCase));
string? sourceId = null;
if (selector >= 0)
{
    if (args[selector] != "--source" || selector + 1 >= args.Length || args[selector + 1].StartsWith("--") ||
        args.Skip(selector + 2).Any(a => a.StartsWith("--source", StringComparison.OrdinalIgnoreCase)))
    {
        Console.Error.WriteLine("Use --source once with one or more comma-separated calendar IDs.");
        Environment.ExitCode = 2;
        return;
    }
    sourceId = args[selector + 1];
    args = [..args[..selector], ..args[(selector + 2)..]];
}

var reach = Array.FindIndex(args, a => a.StartsWith("--for-famil", StringComparison.OrdinalIgnoreCase));
string? familyFile = null;
if (reach >= 0)
{
    if (args[reach] != "--for-families" || reach + 1 >= args.Length || string.IsNullOrWhiteSpace(args[reach + 1]) ||
        args[reach + 1].StartsWith("--") || args.Skip(reach + 2).Any(a => a.StartsWith("--for-famil", StringComparison.OrdinalIgnoreCase)))
    {
        Console.Error.WriteLine("Use --for-families once with the TSV path on a calendar command.");
        Environment.ExitCode = 2;
        return;
    }
    familyFile = args[reach + 1];
    args = [..args[..reach], ..args[(reach + 2)..]];
}

var meeting = Array.FindIndex(args, a => a.StartsWith("--origin", StringComparison.OrdinalIgnoreCase));
string? originsFile = null;
if (meeting >= 0)
{
    if (familyFile == null || args[meeting] != "--origins" || meeting + 1 >= args.Length ||
        string.IsNullOrWhiteSpace(args[meeting + 1]) || args[meeting + 1].StartsWith("--") ||
        args.Skip(meeting + 2).Any(a => a.StartsWith("--origin", StringComparison.OrdinalIgnoreCase)))
    {
        Console.Error.WriteLine("Use --origins once with a JSON path and --for-families on a calendar command.");
        Environment.ExitCode = 2;
        return;
    }
    originsFile = args[meeting + 1];
    args = [..args[..meeting], ..args[(meeting + 2)..]];
}

// A scheduled cloud execution always runs once. Local watch passes get fresh HTTP policy and DI scopes.
var ahead = Array.FindIndex(args, a => a.StartsWith("--in-minutes", StringComparison.OrdinalIgnoreCase));
var minutesAhead = 0;
if (ahead >= 0)
{
    if (args[ahead] != "--in-minutes" || ahead + 1 >= args.Length || !args.Contains("--estimate") ||
        !CalendarEstimate.TryMinutes(args[ahead + 1], out minutesAhead) || args.Length != 3)
    {
        Console.Error.WriteLine("Use --in-minutes once with --estimate and 0–527040 whole minutes.");
        Environment.ExitCode = 2;
        return;
    }
    args = [..args[..ahead], ..args[(ahead + 2)..]];
}
var watch = args.Contains("--watch");
var health = args.Contains("--health");
var traffic = args.Contains("--traffic");
var estimate = args.Contains("--estimate");
if (estimate && args is not ["--estimate"])
    throw new ArgumentException("Use --estimate with optional --region, --source, --for-families and --in-minutes.");
if (health && args is not ["--health"])
    throw new ArgumentException("Use --health alone or with --region or --source.");
do
{
    var builder = Host.CreateApplicationBuilder(args.Where(a => a is not ("--watch" or "--health" or "--traffic" or "--estimate")).ToArray());
    var sql = builder.Configuration.GetConnectionString("Sql");
    if (estimate)
    {
        if (!builder.Environment.IsDevelopment() || !string.IsNullOrWhiteSpace(sql))
            throw new InvalidOperationException("Estimates require local development with SQLite.");
        builder.Logging.AddConsole(options => options.LogToStandardErrorThreshold = LogLevel.Trace);
    }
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
    if (familyFile != null)
    {
        if (!builder.Environment.IsDevelopment() || !string.IsNullOrWhiteSpace(sql))
            throw new InvalidOperationException("Family calendar selection requires local development with SQLite.");
        try
        {
            using var origins = originsFile == null ? null : File.OpenRead(originsFile);
            var queries = FamilyQuery.Read(File.ReadLines(familyFile), LocalData.Load(), origins);
            sources = CalendarReach.Select(sources, queries);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or ArgumentException)
        {
            Console.Error.WriteLine(error is ArgumentException ? error.Message : "Cannot read the family or origins file.");
            Environment.ExitCode = 2;
            return;
        }
    }
    if (sourceId != null)
    {
        if (CalendarEstimate.Select(sources, sourceId) is not { } selected)
        {
            Console.Error.WriteLine("Each ID must match a different approved calendar in this selection. See --estimate.");
            Environment.ExitCode = 2;
            return;
        }
        sources = selected;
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
        if (region != null || sourceId != null || familyFile != null)
            throw new ArgumentException("Calendar exports always include every region.");
        sources = CalendarExport.Sources(registry);
        if (includeLibraries)
            sources = [..sources, ..PublicLibrary.Approved.SelectMany(library => CalendarExport.Sources(registry, library))];
    }
    if (watch && (!builder.Environment.IsDevelopment() || !string.IsNullOrWhiteSpace(sql)))
        throw new InvalidOperationException("Continuous calendar refresh requires local development with SQLite.");
    builder.Services.AddOggioData(sql, builder.Configuration["LocalDatabase"], registry);
    if (OperatingSystem.IsMacOS() && builder.Environment.IsDevelopment() && string.IsNullOrWhiteSpace(sql) &&
        Environment.GetEnvironmentVariable("OGGIO_LOCAL_NODE") is { } node && Path.IsPathFullyQualified(node) &&
        Path.GetFileName(node) == "node")
        builder.Services.AddSingleton(_ => LocalHttps.Client(node));
    builder.Services.AddOggioRequests();
    using var host = builder.Build();
    if (estimate)
    {
        // Do not create, migrate or refresh a calendar to inspect its cost.
        await using var scope = host.Services.CreateAsyncScope();
        var services = scope.ServiceProvider;
        var db = services.GetRequiredService<FamilyDb>();
        var file = db.Database.GetDbConnection().DataSource;
        IFeedStore? store = File.Exists(file) ? services.GetRequiredService<IFeedStore>() : null;
        var plan = await CalendarEstimate.Read(sources, store, services.GetRequiredService<Catalog>(),
            services.GetRequiredService<TimeProvider>().GetUtcNow().AddMinutes(minutesAhead), default);
        Console.WriteLine(System.Text.Json.JsonSerializer.Serialize(plan, System.Text.Json.JsonSerializerOptions.Web));
        return;
    }
    await host.StartAsync();
    var token = host.Services.GetRequiredService<IHostApplicationLifetime>().ApplicationStopping;
    try
    {
        if (string.IsNullOrWhiteSpace(sql))
        {
            await using var scope = host.Services.CreateAsyncScope();
            await scope.ServiceProvider.GetRequiredService<FamilyDb>().Database.MigrateAsync(token);
        }
        if (health)
        {
            await ReportHealth(host.Services, sources, true, token);
            return;
        }
        await RefreshCalendars(host.Services, sources, output != null, watch, traffic, token);
        try { await ReportHealth(host.Services, sources, false, token); }
        catch (Exception error) when (watch && !token.IsCancellationRequested)
        {
            Console.Error.WriteLine("Could not read source health: {0}", error.GetType().Name);
        }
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

static async Task RefreshCalendars(IServiceProvider services, Source[] sources, bool exporting, bool watch, bool traffic, CancellationToken token)
{
    var directories = new LocationDirectories();
    var completed = await CalendarPass.Run(sources, services.GetRequiredService<TimeProvider>(), async (source, cancellation) =>
    {
        await using var scope = services.CreateAsyncScope();
        string? failure = null;
        try
        {
            var outcome = await scope.ServiceProvider.GetRequiredService<IMediator>()
                .Send(new Refresh(source) { Directories = directories }, cancellation);
            Console.WriteLine("{0} {1} {2} {3}", source.Region, source.Format, source.Url.Host, outcome);
            if (exporting && outcome == Refresh.Unavailable) Environment.ExitCode = 1;
            if (outcome == Refresh.Unavailable) failure = "unavailable";
        }
        catch (Exception error) when (!cancellation.IsCancellationRequested)
        {
            Console.Error.WriteLine("{0} {1} failed with {2}", source.Format, source.Url.Host, error.GetType().Name);
            failure = error.GetType().Name;
            if (!watch) Environment.ExitCode = 1;
        }
        if (failure != null)
        {
            // Never retry a pending snapshot write on the failed context.
            await using var audit = services.CreateAsyncScope();
            try
            {
                await audit.ServiceProvider.GetRequiredService<CalendarMonitor>().Failure(source, failure, cancellation);
            }
            catch (Exception error) when (!cancellation.IsCancellationRequested)
            {
                Console.Error.WriteLine("Could not record source health for {0}: {1}", source.Url.Host, error.GetType().Name);
                if (!watch) Environment.ExitCode = 1;
            }
        }
    }, token);
    if (services.GetRequiredService<IFetcher>() is PoliteFetcher publisher)
    {
        Console.WriteLine("Calendar traffic {0}", System.Text.Json.JsonSerializer.Serialize(publisher.Totals));
        if (traffic)
            Console.WriteLine("Calendar publishers {0}", System.Text.Json.JsonSerializer.Serialize(publisher.ByHost));
    }
    if (!completed)
    {
        Console.Error.WriteLine("Calendar refresh exceeded its {0}s budget. Unfinished feeds keep their previous data.",
            CalendarPass.Budget.TotalSeconds);
        if (!watch) Environment.ExitCode = 1;
    }
}

static async Task ReportHealth(IServiceProvider services, Source[] sources, bool all, CancellationToken token)
{
    await using var scope = services.CreateAsyncScope();
    var monitor = scope.ServiceProvider.GetRequiredService<CalendarMonitor>();
    var now = services.GetRequiredService<TimeProvider>().GetUtcNow();
    foreach (var source in sources.Where(s => s.Approved))
    {
        var report = await monitor.Read(source, token);
        var status = report?.Status(now) ?? "unobserved";
        if (!all && status == "ok") continue;
        var id = CalendarEstimate.Id(source);
        Console.WriteLine("Health {0} {1} {2} {3} {4} attempt={5:u} asOf={6:u} failures={7} lastError={8} upcoming={9} 7d={10} 30d={11} classified={12} venues={13} categories={14} lastStart={15:u} failedDetails={16} deferred={17} uncertainHours={18} missingAudiences={19} earlierAudiences={20} olderRecords={21}",
            source.Region, source.Format, source.Url.Host, id, status, report?.Attempt, report?.AsOf, report?.Failures,
            report?.Failure, report?.Upcoming, report?.NextWeek, report?.NextMonth, report?.Classified, report?.Venues,
            report?.Categories, report?.LastStart, report?.FailedDetails, report?.DeferredDetails, report?.UncertainHours,
            report?.MissingAudiences, report?.EarlierAudiences, report?.OlderRecords);
        if (all && status != "ok") Environment.ExitCode = 1;
    }
}
