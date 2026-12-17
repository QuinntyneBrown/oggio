using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Configuration;
using Microsoft.EntityFrameworkCore;
using Oggio.Application;
using Oggio.Infrastructure;
using Oggio.Infrastructure.Discovery;
using Oggio.Infrastructure.Transfer;
using Oggio.Application.Discovery;
using Oggio.Application.Outings;
using Oggio.Domain;
using MediatR;

if (args.Contains("--replay-deletions"))
{
    if (args is not ["--replay-deletions"] ||
        string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("ConnectionStrings__Sql")))
    {
        Console.Error.WriteLine("Use --replay-deletions alone with ConnectionStrings__Sql set for oggio.");
        Environment.ExitCode = 2;
        return;
    }
    try
    {
        var count = await DeletionRecovery.RestoreCopy(Environment.GetEnvironmentVariable("ConnectionStrings__Sql")!, default);
        Console.WriteLine("Removed {0} accounts from oggio-restored.", count);
    }
    catch (Exception ex)
    {
        Console.Error.WriteLine("Recovery failed ({0}). Keep the restored database offline.", ex.GetType().Name);
        Environment.ExitCode = 1;
    }
    return;
}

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
        Console.Error.WriteLine("No local events yet. Run ingest first.");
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
    // Publication grants are reviewed in this file and take effect with the release.
    var grants = System.Text.Json.JsonSerializer.Deserialize<string[]>(
        File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "publication-grants.json")))!;
    await TransferPolicy.Sync(scope.ServiceProvider.GetRequiredService<FamilyDb>(), Registry.Load(includeLocal: true), grants, default);
    Console.WriteLine("Applied {0} migrations.", pending.Length);
    return;
}

// L2-318: setup runs this once to embed every stored event, so the vector engine has them all from its first answer.
if (args.Contains("--embed-events"))
{
    if (args is not ["--embed-events"])
    {
        Console.Error.WriteLine("Use --embed-events alone.");
        Environment.ExitCode = 2;
        return;
    }
    var embedding = Host.CreateApplicationBuilder();
    if (string.IsNullOrWhiteSpace(embedding.Configuration["Embeddings:Endpoint"]))
    {
        Console.Error.WriteLine("Set Embeddings__Endpoint to the Azure OpenAI account first.");
        Environment.ExitCode = 2;
        return;
    }
    embedding.Services.AddOggioData(embedding.Configuration.GetConnectionString("Sql"), embedding.Configuration["LocalDatabase"],
        configuration: embedding.Configuration);
    using var app = embedding.Build();
    await using var scope = app.Services.CreateAsyncScope();
    var report = await scope.ServiceProvider.GetRequiredService<Oggio.Application.Recommendations.EventEmbedder>().Run(default);
    Console.WriteLine("Embeddings {0}", System.Text.Json.JsonSerializer.Serialize(report));
    // A failed batch is tried again by the next scheduled run, but setup should say so.
    Environment.ExitCode = report.Failed == 0 ? 0 : 1;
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
        Console.Error.WriteLine("Use --source once with one or more comma-separated source IDs.");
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
        Console.Error.WriteLine("Use --for-families once with the TSV path on a command that reads sources.");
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
        Console.Error.WriteLine("Use --origins once with a JSON path and --for-families on a command that reads sources.");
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
        !RefreshEstimate.TryMinutes(args[ahead + 1], out minutesAhead) || args.Length != 3)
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
            throw new InvalidOperationException("Selecting sources for families requires local development with SQLite.");
        try
        {
            using var origins = originsFile == null ? null : File.OpenRead(originsFile);
            var queries = FamilyQuery.Read(File.ReadLines(familyFile), LocalData.Load(), origins);
            sources = SourceReach.Select(sources, queries);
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
        if (RefreshEstimate.Select(sources, sourceId) is not { } selected)
        {
            Console.Error.WriteLine("Each ID must match a different approved source in this selection. See --estimate.");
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
    if (watch && (!builder.Environment.IsDevelopment() || !string.IsNullOrWhiteSpace(sql)))
        throw new InvalidOperationException("Continuous refresh requires local development with SQLite.");
    builder.Services.AddOggioData(sql, builder.Configuration["LocalDatabase"], registry, configuration: builder.Configuration);
    if (OperatingSystem.IsMacOS() && builder.Environment.IsDevelopment() && string.IsNullOrWhiteSpace(sql) &&
        Environment.GetEnvironmentVariable("OGGIO_LOCAL_NODE") is { } node && Path.IsPathFullyQualified(node) &&
        Path.GetFileName(node) == "node")
        builder.Services.AddSingleton(_ => LocalHttps.Client(node));
    builder.Services.AddOggioRequests();
    using var host = builder.Build();
    if (estimate)
    {
        // Do not create, migrate or refresh the database to estimate a refresh.
        await using var scope = host.Services.CreateAsyncScope();
        var services = scope.ServiceProvider;
        var db = services.GetRequiredService<FamilyDb>();
        var file = db.Database.GetDbConnection().DataSource;
        IFeedStore? store = File.Exists(file) ? services.GetRequiredService<IFeedStore>() : null;
        var plan = await RefreshEstimate.Read(sources, store, services.GetRequiredService<Catalog>(),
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
            await TransferPolicy.InitializeLocal(scope.ServiceProvider.GetRequiredService<FamilyDb>(), token);
        }
        if (health)
        {
            await ReportHealth(host.Services, sources, true, token);
            return;
        }
        var run = await host.Services.GetRequiredService<DiscoveryWorker>().Execute(sources,
            region == null && sourceId == null && familyFile == null,
            builder.Configuration["DiscoveryRunId"], watch || sql != null ? "Scheduled" : "CLI", token);
        if (run == null && watch)
        {
            // Stopping Oggio on Windows ends this job at once, so its run counts as active for up to eight
            // minutes. Another checkout may share the database too. Quitting would end every later refresh.
            Console.WriteLine("Another refresh is running or was cut off. Trying again in a minute.");
            await Task.Delay(TimeSpan.FromMinutes(1), token);
            continue;
        }
        if (run == null)
        {
            Console.Error.WriteLine("Discovery already running or request no longer eligible.");
            Environment.ExitCode = 1;
            return;
        }
        if (!watch && (run.Status is "Timed out" or "Cancelled" || run.Results.Any(r =>
            r.Status == "Failed" && r.Reason != "Publisher unavailable"))) Environment.ExitCode = 1;
        if (host.Services.GetRequiredService<IFetcher>() is PoliteFetcher publisher)
        {
            Console.WriteLine("Source traffic {0}", System.Text.Json.JsonSerializer.Serialize(publisher.Totals));
            if (traffic) Console.WriteLine("Source publishers {0}", System.Text.Json.JsonSerializer.Serialize(publisher.ByHost));
        }
        try { await ReportHealth(host.Services, sources, false, token); }
        catch (Exception error) when (watch && !token.IsCancellationRequested)
        {
            Console.Error.WriteLine("Could not read source health: {0}", error.GetType().Name);
        }
        if (!watch) break;
        Console.WriteLine("Next local source check in two hours.");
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

static async Task ReportHealth(IServiceProvider services, Source[] sources, bool all, CancellationToken token)
{
    await using var scope = services.CreateAsyncScope();
    var monitor = scope.ServiceProvider.GetRequiredService<SourceMonitor>();
    var now = services.GetRequiredService<TimeProvider>().GetUtcNow();
    foreach (var source in sources.Where(s => s.Approved))
    {
        var report = await monitor.Read(source, token);
        var status = report?.Status(now) ?? "unobserved";
        if (!all && status == "ok") continue;
        var id = RefreshEstimate.Id(source);
        Console.WriteLine("Health {0} {1} {2} {3} {4} attempt={5:u} asOf={6:u} failures={7} lastError={8} upcoming={9} 7d={10} 30d={11} classified={12} venues={13} categories={14} lastStart={15:u} failedDetails={16} deferred={17} uncertainHours={18} missingAudiences={19} earlierAudiences={20} olderRecords={21}",
            source.Region, source.Format, source.Url.Host, id, status, report?.Attempt, report?.AsOf, report?.Failures,
            report?.Failure, report?.Upcoming, report?.NextWeek, report?.NextMonth, report?.Classified, report?.Venues,
            report?.Categories, report?.LastStart, report?.FailedDetails, report?.DeferredDetails, report?.UncertainHours,
            report?.MissingAudiences, report?.EarlierAudiences, report?.OlderRecords);
        if (all && status != "ok") Environment.ExitCode = 1;
    }
}
