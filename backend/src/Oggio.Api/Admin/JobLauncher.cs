using System.Net.Http.Headers;
using System.Text.Json.Nodes;
using System.Threading.Channels;
using Oggio.Application.Discovery;
using Oggio.Infrastructure.Discovery;

namespace Oggio.Api;

public interface IJobLauncher
{
    bool Start(string id);
}

public sealed class JobLauncher(IServiceScopeFactory scopes, IConfiguration config, IHostEnvironment environment,
    TimeProvider clock, ILogger<JobLauncher> log) : BackgroundService, IJobLauncher
{
    private readonly Channel<string> queue = Channel.CreateBounded<string>(4);
    public bool Start(string id) => queue.Writer.TryWrite(id);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await foreach (var id in queue.Reader.ReadAllAsync(stoppingToken))
        {
            await using var scope = scopes.CreateAsyncScope();
            var services = scope.ServiceProvider;
            var history = services.GetRequiredService<JobHistory>();
            try
            {
                if (environment.IsDevelopment() && string.IsNullOrWhiteSpace(config.GetConnectionString("Sql")))
                {
                    await services.GetRequiredService<DiscoveryWorker>().Execute(
                        services.GetRequiredService<Registry>().Sources, true, id, "Manual", stoppingToken);
                    continue;
                }
                using var client = await Client(config, stoppingToken);
                var job = await client.GetFromJsonAsync<JsonObject>(config["Jobs:Discovery"]+"?api-version=2025-01-01", stoppingToken);
                var template = job!["properties"]!["template"]!;
                var container = template["containers"]!.AsArray().Single()!;
                if (container["name"]!.GetValue<string>() != "discovery") throw new InvalidOperationException();
                container["env"]!.AsArray().Add(new JsonObject { ["name"] = "DiscoveryRunId", ["value"] = id });
                using var response = await client.PostAsJsonAsync("start?api-version=2025-01-01", template, stoppingToken);
                response.EnsureSuccessStatusCode();
                if ((await response.Content.ReadAsStringAsync(stoppingToken)).Trim() is { Length: > 0 } body)
                {
                    var result = JsonNode.Parse(body);
                    if (result?["name"]?.GetValue<string>() is string name)
                        await history.Change(id, r => r with { Execution = name }, stoppingToken);
                }
            }
            catch (Exception error) when (!stoppingToken.IsCancellationRequested)
            {
                log.LogWarning("Discovery launch {Id} failed with {Category}", id, error.GetType().Name);
                try
                {
                    await history.Change(id, r => r.Status != "Queued" ? null :
                        r with { Status = "Failed", Reason = "Could not launch discovery", EndedAt = clock.GetUtcNow() }, stoppingToken);
                }
                catch (Exception) { log.LogWarning("Could not record launch failure for {Id}", id); }
            }
        }
    }

    internal static async Task<HttpClient> Client(IConfiguration config, CancellationToken token)
    {
        var resource = config["Jobs:Discovery"];
        if (resource == null) throw new InvalidOperationException();
        using var identity = new HttpClient(new HttpClientHandler { AllowAutoRedirect = false, UseProxy = false });
        identity.DefaultRequestHeaders.Add("X-IDENTITY-HEADER", config["IDENTITY_HEADER"]!);
        var access = await identity.GetFromJsonAsync<JsonObject>(config["IDENTITY_ENDPOINT"] +
            "?api-version=2019-08-01&resource=https%3A%2F%2Fmanagement.azure.com%2F&client_id=" + config["Jobs:Identity"], token);
        var client = new HttpClient { BaseAddress = new Uri($"https://management.azure.com{resource}/"), Timeout = TimeSpan.FromSeconds(25) };
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", access!["access_token"]!.GetValue<string>());
        return client;
    }
}
