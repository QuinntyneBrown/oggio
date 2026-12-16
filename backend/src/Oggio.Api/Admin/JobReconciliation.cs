using System.Text.Json;
using Oggio.Infrastructure.Discovery;

namespace Oggio.Api;

// Reconcile independently of Admin requests. A replica returning from scale-to-zero
// catches up from the platform's execution history. No job is started here.
public sealed class JobReconciliation(IServiceScopeFactory scopes, IConfiguration config,
    ILogger<JobReconciliation> log) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (string.IsNullOrEmpty(config["Jobs:Discovery"])) return;
        using var timer = new PeriodicTimer(TimeSpan.FromMinutes(2));
        do
        {
            try
            {
                using var client = await JobLauncher.Client(config, stoppingToken);
                var executions = await client.GetFromJsonAsync<JsonElement>("executions?api-version=2025-01-01", stoppingToken);
                await using var scope = scopes.CreateAsyncScope();
                var history = scope.ServiceProvider.GetRequiredService<JobHistory>();
                var recent = await history.Recent(stoppingToken);
                foreach (var execution in executions.GetProperty("value").EnumerateArray())
                {
                    var properties = execution.GetProperty("properties");
                    if (!properties.TryGetProperty("startTime", out var started) || started.ValueKind != JsonValueKind.String ||
                        !properties.TryGetProperty("status", out var status)) continue;
                    await history.Reconcile(recent, execution.GetProperty("name").GetString()!, status.GetString()!,
                        started.GetDateTimeOffset(), properties.TryGetProperty("endTime", out var end) &&
                        end.ValueKind == JsonValueKind.String ? end.GetDateTimeOffset() : null, stoppingToken);
                }
            }
            catch (Exception error) when (!stoppingToken.IsCancellationRequested)
            {
                log.LogWarning("Discovery execution reconciliation unavailable ({Category})", error.GetType().Name);
            }
        } while (await timer.WaitForNextTickAsync(stoppingToken));
    }
}
