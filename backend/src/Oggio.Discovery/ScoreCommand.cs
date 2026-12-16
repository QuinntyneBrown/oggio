using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Oggio.Application;
using Oggio.Application.Carousels;
using Oggio.Infrastructure;
using Oggio.Infrastructure.Carousels;
using Oggio.Infrastructure.Discovery;
using Oggio.Infrastructure.Scores;

internal static class ScoreCommand
{
    public static async Task<int> Run()
    {
        // Inside the 480-second discovery window of L2-100, leaving time to shut down.
        using var window = new CancellationTokenSource(TimeSpan.FromSeconds(440));
        var builder = Host.CreateApplicationBuilder();
        var settings = builder.Configuration.GetSection("Scoring");
        var sql = builder.Configuration.GetConnectionString("Sql");
        try
        {
            var feeds = settings.GetSection("Feeds").Get<ScoreFeed[]>() ?? [];
            if (!feeds.Any(f => f.Permitted) || !Facts.PublicLink(settings["Endpoint"]) ||
                new Uri(settings["Endpoint"]!) is not { Fragment.Length: 0, Query.Length: 0 } endpoint ||
                string.IsNullOrWhiteSpace(settings["Model"]) || string.IsNullOrWhiteSpace(settings["Key"]))
            {
                Console.Error.WriteLine("Scoring needs licensed feeds, an HTTPS endpoint, a model and credentials.");
                return 2;
            }

            builder.Logging.AddFilter("Microsoft.EntityFrameworkCore", LogLevel.Warning);
            builder.Services.AddOggioData(sql, builder.Configuration["LocalDatabase"]);
            builder.Services.AddScoped<ScoreEvidence>();
            builder.Services.AddScoped<ScoreStore>();
            if (settings.GetValue<int?>("MonthlyCalls") is { } monthly)
                builder.Services.AddSingleton(new ScoreBudget(monthly));
            builder.Services.AddScoped<ScoreRun>();
            builder.Services.AddScoped<ScoreDiscovery>();
            // A separate client keeps the model credential off publisher requests.
            using var http = DataServices.CalendarClient();
            http.MaxResponseContentBufferSize = 64 * 1024;
            builder.Services.AddSingleton(new FactorRater(http, endpoint, settings["Model"]!, settings["Key"]!));
            // Carousel suggestions follow scoring and share its service and monthly budget (L2-147).
            builder.Services.AddSingleton(ChatCarouselModel.Configured(
                builder.Configuration.GetValue<bool>("Carousels:Suggestions"), settings["Endpoint"],
                settings["Model"], settings["Key"], () => http));
            builder.Services.AddScoped<IScores>(provider => provider.GetRequiredService<ScoreStore>());
            builder.Services.AddScoped<IModelBudget>(provider => new ModelBudget(
                provider.GetRequiredService<ScoreStore>(), provider.GetRequiredService<TimeProvider>(),
                provider.GetService<ScoreBudget>()));
            builder.Services.AddScoped<CarouselAdvisor>();
            builder.Services.AddScoped<SuggestionStore>();
            builder.Services.AddScoped<SuggestCarousels>();
            builder.Services.AddScoped<TopUpCarousels>();
            using var host = builder.Build();
            await host.StartAsync();
            var token = host.Services.GetRequiredService<IHostApplicationLifetime>().ApplicationStopping;
            await using var scope = host.Services.CreateAsyncScope();
            var services = scope.ServiceProvider;
            if (string.IsNullOrWhiteSpace(sql))
                await Oggio.Infrastructure.Transfer.TransferPolicy.InitializeLocal(services.GetRequiredService<FamilyDb>(), token);
            await using var audit = host.Services.CreateAsyncScope();
            var history = audit.ServiceProvider.GetRequiredService<JobHistory>();
            var (run, created) = await history.Queue(new JobRun(Guid.NewGuid().ToString("N"), "Scoring",
                "Scheduled", "Licensed feeds", [], null, DateTimeOffset.UtcNow)
            {
                Status = "Running", StartedAt = DateTimeOffset.UtcNow,
                Execution = Environment.GetEnvironmentVariable("CONTAINER_APP_JOB_EXECUTION_NAME"),
                Version = builder.Configuration["OGGIO_COMMIT"] ?? "local"
            }, token);
            if (!created) return 1;
            try
            {
                var result = await services.GetRequiredService<ScoreDiscovery>().Refresh(feeds, token, window.Token);
                Console.WriteLine(JsonSerializer.Serialize(result));
                using var remaining = CancellationTokenSource.CreateLinkedTokenSource(token, window.Token);
                await services.GetRequiredService<SuggestCarousels>().Nightly(remaining.Token);
                await services.GetRequiredService<TopUpCarousels>().Nightly(remaining.Token);
                await history.Change(run.Id, r => r with { EndedAt = DateTimeOffset.UtcNow,
                    Status = window.IsCancellationRequested ? "Timed out" : result.Failed == 0 ? "Completed" :
                        result.Scored > 0 ? "Partial" : "Failed", Scores = result }, token);
                return result.Failed == 0 ? 0 : 1;
            }
            catch
            {
                await history.Change(run.Id, r => r with { EndedAt = DateTimeOffset.UtcNow,
                    Status = window.IsCancellationRequested ? "Timed out" : token.IsCancellationRequested ? "Cancelled" : "Failed" }, default);
                throw;
            }
        }
        catch (Exception error) when (error is HttpRequestException or InvalidDataException or JsonException
            or OperationCanceledException or InvalidOperationException or FormatException)
        {
            Console.Error.WriteLine("Scoring stopped. Check configuration and publisher availability.");
            return 1;
        }
    }
}
