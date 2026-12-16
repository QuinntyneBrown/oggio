using Microsoft.EntityFrameworkCore;
using Oggio.Infrastructure;

namespace Oggio.Api.Accounts;

/// <summary>L2-157: a closed browser may never send its discard request.</summary>
internal sealed class ExpirePendingIdentities(IServiceScopeFactory scopes, GoogleSignIn google, TimeProvider clock,
    ILogger<ExpirePendingIdentities> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested && google.Configured)
        {
            TimeSpan delay;
            try
            {
                await using var scope = scopes.CreateAsyncScope();
                var db = scope.ServiceProvider.GetRequiredService<FamilyDb>();
                var now = clock.GetUtcNow().ToUnixTimeSeconds();
                await db.PendingIdentities.Where(x => x.Expires <= now).ExecuteDeleteAsync(stoppingToken);
                await scope.ServiceProvider.GetRequiredService<AccountStore>().PurgeSessions(stoppingToken);
                // Any new choice will last ten minutes. Wake sooner for choices already waiting.
                var first = await db.PendingIdentities.MinAsync(x => (long?)x.Expires, stoppingToken);
                var deadline = first ?? now + (long)AccountStore.Attempt.TotalSeconds;
                delay = DateTimeOffset.FromUnixTimeSeconds(deadline) - clock.GetUtcNow();
            }
            catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
            {
                logger.LogWarning("Could not discard expired sign-up choices ({Kind}). Will retry.", ex.GetType().Name);
                delay = TimeSpan.FromSeconds(10);
            }
            if (delay > TimeSpan.Zero) await Task.Delay(delay, clock, stoppingToken);
        }
    }
}
