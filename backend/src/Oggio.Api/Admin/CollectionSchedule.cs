namespace Oggio.Api;

/// <summary>Publishes each scheduled collection within a minute of its time, whether or not anyone is signed in (L2-330 criterion 7).</summary>
public sealed class CollectionSchedule(IServiceScopeFactory scopes, TimeProvider clock, ILogger<CollectionSchedule> logger) : BackgroundService
{
    private static readonly TimeSpan Every = TimeSpan.FromSeconds(30);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(Every, clock);
        do
        {
            try { await Run(stoppingToken); }
            catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
            {
                logger.LogWarning("Could not publish scheduled collections ({Kind}). The next check will retry.", ex.GetType().Name);
            }
        } while (await timer.WaitForNextTickAsync(stoppingToken));
    }

    public async Task Run(CancellationToken token)
    {
        await using var scope = scopes.CreateAsyncScope();
        var published = await scope.ServiceProvider.GetRequiredService<AdminCollections>().PublishDue(token);
        if (published > 0) logger.LogInformation("Published {Count} scheduled collections.", published);
    }
}
