using Microsoft.EntityFrameworkCore;
using Oggio.Api.Share;
using Oggio.Application.Collections;
using Oggio.Infrastructure;

namespace Oggio.Api.Email;

/// <summary>
/// Hands each queued collection email to the mail provider, as <see cref="ShareJob"/> does (L2-337 criterion 4). A row is
/// claimed before any work, so two replicas never send one email, and one that may have been delivered is never sent again.
/// </summary>
public sealed class CollectionUpdateJob(IServiceScopeFactory scopes, TimeProvider clock, IConfiguration config, ILogger<CollectionUpdateJob> logger)
    : BackgroundService
{
    private static readonly TimeSpan Every = TimeSpan.FromSeconds(5);
    /// <summary>How long a temporary refusal is retried.</summary>
    private static readonly TimeSpan Patience = TimeSpan.FromMinutes(30);
    /// <summary>A claim this old belongs to a worker that stopped. The sender gives up after twenty seconds.</summary>
    private static readonly TimeSpan Abandoned = TimeSpan.FromMinutes(5);
    private static readonly TimeSpan Kept = TimeSpan.FromDays(30);
    private static readonly TimeSpan Housekeeping = TimeSpan.FromHours(1);
    private DateTimeOffset cleaned;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(Every, clock);
        do
        {
            try { await Run(stoppingToken); }
            catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
            {
                logger.LogWarning("The collection email sweep failed ({Kind}). The next one will retry.", ex.GetType().Name);
            }
        } while (await timer.WaitForNextTickAsync(stoppingToken));
    }

    public async Task Run(CancellationToken token)
    {
        await using var scope = scopes.CreateAsyncScope();
        var services = scope.ServiceProvider;
        // The tables may not be readable before emails are switched on.
        if (!services.GetRequiredService<CollectionMail>().Ready) return;
        var db = services.GetRequiredService<FamilyDb>();
        var now = clock.GetUtcNow();
        if (now - cleaned >= Housekeeping)
        {
            var old = (now - Kept).UtcTicks;
            await db.CollectionSends.Where(x => x.EndedTicks <= old).ExecuteDeleteAsync(token);
            await services.GetRequiredService<CollectionSignups>().Sweep(token);
            cleaned = now;
        }

        var due = now.UtcTicks;
        var waiting = await db.CollectionSends.AsNoTracking()
            .Where(x => x.State == ShareState.Sending || x.State == ShareState.Queued && (x.NextAttemptTicks == null || x.NextAttemptTicks <= due))
            .OrderBy(x => x.CreatedTicks).ThenBy(x => x.Id).Select(x => new { x.Id, x.State, x.Attempts }).Take(200).ToListAsync(token);
        if (waiting.Count == 0) return;
        long late = (now - Patience).UtcTicks, abandoned = (now - Abandoned).UtcTicks;
        await Finish(db.CollectionSends.Where(x => x.State == ShareState.Queued && x.CreatedTicks < late ||
            x.State == ShareState.Sending && x.NextAttemptTicks < abandoned), ShareState.Failed, now, token);
        var slot = false;
        foreach (var send in waiting.Where(x => x.State == ShareState.Queued))
        {
            if (!slot && !await services.GetRequiredService<MailAllowance>().TryTakeForExport(token)) return;
            // When another worker has this one, its slot serves the next.
            try { slot = !await Attempt(send.Id, send.Attempts, token); }
            catch (Exception ex) when (!token.IsCancellationRequested)
            {
                slot = false;
                logger.LogWarning("Collection email: {Result} ({Kind}).", "error", ex.GetType().Name);
            }
        }
    }

    private static Task<int> Finish(IQueryable<CollectionSendRow> rows, string state, DateTimeOffset now, CancellationToken token)
    {
        long? ended = now.UtcTicks;
        return rows.ExecuteUpdateAsync(set => set.SetProperty(x => x.State, state).SetProperty(x => x.EndedTicks, ended)
            .SetProperty(x => x.NextAttemptTicks, (long?)null), token);
    }

    /// <returns>False when another worker claimed it first, so nothing was sent.</returns>
    private async Task<bool> Attempt(Guid id, int tried, CancellationToken token)
    {
        // Each email has a scope of its own, so one failure never affects the next.
        await using var scope = scopes.CreateAsyncScope();
        var services = scope.ServiceProvider;
        var rows = services.GetRequiredService<FamilyDb>().CollectionSends.Where(x => x.Id == id);
        long? claimed = clock.GetUtcNow().UtcTicks;
        if (await rows.Where(x => x.State == ShareState.Queued && x.Attempts == tried).ExecuteUpdateAsync(set => set
            .SetProperty(x => x.State, ShareState.Sending).SetProperty(x => x.Attempts, tried + 1)
            .SetProperty(x => x.NextAttemptTicks, claimed), token) != 1) return false;

        var outcome = ShareState.Failed;
        try
        {
            if (await Compose(services, id, token) is not { } mail) outcome = ShareState.Skipped;
            else
            {
                await services.GetRequiredService<IMailSender>().Send(mail, token);
                outcome = ShareState.Sent;
            }
        }
        catch (TransientMailException) { outcome = ShareState.Queued; }
        catch (Exception ex) when (!token.IsCancellationRequested)
        {
            logger.LogWarning("A collection email could not be confirmed ({Kind}).", ex.GetType().Name);
        }

        // What happened is recorded even when the server is stopping.
        var mine = rows.Where(x => x.State == ShareState.Sending);
        var now = clock.GetUtcNow();
        if (outcome == ShareState.Queued)
        {
            // One, two, four, then eight minutes apart.
            long? next = (now + TimeSpan.FromMinutes(Math.Min(8, 1 << Math.Min(tried, 3)))).UtcTicks;
            await mine.ExecuteUpdateAsync(set => set.SetProperty(x => x.State, ShareState.Queued)
                .SetProperty(x => x.NextAttemptTicks, next), CancellationToken.None);
        }
        else await Finish(mine, outcome, now, CancellationToken.None);
        logger.LogInformation("Collection email: {Result}, attempt {Attempt}.", outcome, tried + 1);
        return true;
    }

    /// <summary>The email as things stand now, or null when it must not go.</summary>
    private async Task<Mail?> Compose(IServiceProvider services, Guid id, CancellationToken token)
    {
        var db = services.GetRequiredService<FamilyDb>();
        var row = await (from send in db.CollectionSends.AsNoTracking()
                         join subscription in db.CollectionSubscriptions.AsNoTracking() on send.SubscriptionId equals subscription.Id
                         where send.Id == id && send.Kind == CollectionSendRow.Confirm && subscription.ConfirmedTicks == null
                         select subscription).SingleOrDefaultAsync(token);
        if (row == null || await services.GetRequiredService<CollectionPages>().Live(row.CollectionId,
            services.GetRequiredService<ICollectionStore>(), token) is not { TakesSignups: true } page) return null;
        // The last thing read before it leaves (L2-335 criterion 5).
        if ((await services.GetRequiredService<ShareStops>().Stopped(Guid.Empty, [row.Email], token)).Count > 0) return null;
        return CollectionConfirmEmail.Build(row.Email, page.Name, page.Every, CollectionPages.Crop(page.Hero, "email"), page.Hero.Alt,
            config["Email:SiteUrl"] ?? "https://oggio.ca", services.GetRequiredService<CollectionSignups>().Link(row, page.Slug),
            config["Email:PostalAddress"]!.Trim());
    }
}
