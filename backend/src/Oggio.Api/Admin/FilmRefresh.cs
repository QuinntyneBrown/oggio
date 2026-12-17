using Microsoft.EntityFrameworkCore;

namespace Oggio.Api;

internal sealed class FilmRefresh(IServiceScopeFactory scopes, ILogger<FilmRefresh> log) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromMinutes(15));
        do
        {
            try
            {
                await using var scope = scopes.CreateAsyncScope();
                var feed = scope.ServiceProvider.GetRequiredService<FilmFeed>();
                if (!await feed.Refresh(null, true, stoppingToken))
                    log.LogWarning("TMDB refresh failed. Retaining the previous catalogue.");
            }
            catch (DbUpdateConcurrencyException) { /* Another replica or an operator won the write. */ }
            catch (Exception) when (!stoppingToken.IsCancellationRequested)
            {
                log.LogWarning("Film catalogue unavailable. Will retry on the next check.");
            }
        } while (await timer.WaitForNextTickAsync(stoppingToken));
    }
}
