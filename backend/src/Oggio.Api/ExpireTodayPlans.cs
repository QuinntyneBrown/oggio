using Oggio.Infrastructure;

namespace Oggio.Api;

internal sealed class ExpireTodayPlans(IServiceScopeFactory scopes, TimeProvider clock,
    ILogger<ExpireTodayPlans> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromHours(4), clock);
        do
        {
            try
            {
                await using var scope = scopes.CreateAsyncScope();
                var db = scope.ServiceProvider.GetRequiredService<FamilyDb>();
                await new Households(db).ExpirePlans(clock.GetUtcNow(), stoppingToken);
            }
            catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
            {
                logger.LogWarning("Could not expire today plans ({Kind}). The next sweep will retry.", ex.GetType().Name);
            }
        } while (await timer.WaitForNextTickAsync(stoppingToken));
    }
}
