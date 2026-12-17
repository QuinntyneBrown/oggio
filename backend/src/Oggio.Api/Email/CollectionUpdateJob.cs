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
    /// <summary>The longest an update waits for its turn. One planned at 17:00 never arrives at night.</summary>
    private static readonly TimeSpan Turn = TimeSpan.FromHours(4);
    /// <summary>Waits of 1, 2, 4, 8 and 8 minutes come to 23. One more would pass half an hour.</summary>
    private const int MostTries = 6;
    private static readonly TimeSpan Recording = TimeSpan.FromMinutes(5);
    private static readonly TimeSpan Planning = TimeSpan.FromMinutes(1);
    private DateTimeOffset cleaned, recorded, planned;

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
        var updates = services.GetRequiredService<CollectionUpdates>();
        if (now - recorded >= Recording && await Done(() => updates.Record(token), token)) recorded = now;
        if (now - planned >= Planning && await Done(() => updates.Plan(token), token)) planned = now;

        var due = now.UtcTicks;
        var waiting = await db.CollectionSends.AsNoTracking()
            .Where(x => x.State == ShareState.Sending || x.State == ShareState.Queued && (x.NextAttemptTicks == null || x.NextAttemptTicks <= due))
            // Someone is waiting for a confirmation, so it never queues behind a list.
            .OrderBy(x => x.Kind == CollectionSendRow.Confirm ? 0 : 1).ThenBy(x => x.CreatedTicks).ThenBy(x => x.Id)
            .Select(x => new { x.Id, x.Kind, x.State, x.Attempts }).Take(200).ToListAsync(token);
        if (waiting.Count == 0) return;
        long late = (now - Patience).UtcTicks, missed = (now - Turn).UtcTicks, abandoned = (now - Abandoned).UtcTicks;
        await Finish(db.CollectionSends.Where(x => x.State == ShareState.Queued && (x.CreatedTicks < missed || x.CreatedTicks < late && x.Kind == CollectionSendRow.Confirm) ||
            x.State == ShareState.Sending && x.NextAttemptTicks < abandoned), ShareState.Failed, now, token);
        var slot = false;
        foreach (var send in waiting.Where(x => x.State == ShareState.Queued))
        {
            var allowance = services.GetRequiredService<MailAllowance>();
            if (!slot && !await (send.Kind == CollectionSendRow.Update ? allowance.TryTakeForUpdate(token) : allowance.TryTakeForExport(token))) return;
            // When another worker has this one, its slot serves the next.
            try { slot = !await Attempt(send.Id, send.Attempts, token); }
            catch (Exception ex) when (!token.IsCancellationRequested)
            {
                slot = false;
                logger.LogWarning("Collection email: {Result} ({Kind}).", "error", ex.GetType().Name);
            }
        }
    }

    // Recording or planning that fails is tried again, and what already waits still goes.
    private async Task<bool> Done(Func<Task> work, CancellationToken token)
    {
        try
        {
            await work();
            return true;
        }
        catch (Exception ex) when (!token.IsCancellationRequested)
        {
            logger.LogWarning("Collection updates could not be planned ({Kind}). The next sweep will retry.", ex.GetType().Name);
            return false;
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
        var db = services.GetRequiredService<FamilyDb>();
        var rows = db.CollectionSends.Where(x => x.Id == id);
        long? claimed = clock.GetUtcNow().UtcTicks;
        if (await rows.Where(x => x.State == ShareState.Queued && x.Attempts == tried).ExecuteUpdateAsync(set => set
            .SetProperty(x => x.State, ShareState.Sending).SetProperty(x => x.Attempts, tried + 1)
            .SetProperty(x => x.NextAttemptTicks, claimed), token) != 1) return false;

        var outcome = ShareState.Failed;
        long? read = null;
        try
        {
            if (await Compose(services, id, token) is not { } ready) outcome = ShareState.Skipped;
            else
            {
                await services.GetRequiredService<IMailSender>().Send(ready.Mail, token);
                outcome = ShareState.Sent;
                read = ready.ReadTicks;
            }
        }
        catch (TransientMailException) { outcome = tried + 1 < MostTries ? ShareState.Queued : ShareState.Failed; }
        catch (Exception ex) when (!token.IsCancellationRequested)
        {
            logger.LogWarning("A collection email could not be confirmed ({Kind}).", ex.GetType().Name);
        }

        // What happened is recorded even when the server is stopping.
        var mine = rows.Where(x => x.State == ShareState.Sending);
        var now = clock.GetUtcNow();
        // An event that joined since then waits for the next email.
        if (read != null)
            await db.CollectionSubscriptions.Where(x => rows.Any(send => send.SubscriptionId == x.Id))
                .ExecuteUpdateAsync(set => set.SetProperty(x => x.LastSentTicks, read), CancellationToken.None);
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
    private async Task<(Mail Mail, long? ReadTicks)?> Compose(IServiceProvider services, Guid id, CancellationToken token)
    {
        var db = services.GetRequiredService<FamilyDb>();
        var found = await (from send in db.CollectionSends.AsNoTracking()
                           join subscription in db.CollectionSubscriptions.AsNoTracking() on send.SubscriptionId equals subscription.Id
                           where send.Id == id select new { send.Kind, send.Date, Row = subscription }).SingleOrDefaultAsync(token);
        if (found == null) return null;
        // "Stop all Oggio emails" also covers these (L2-335 criterion 5, L2-338 criterion 5).
        if ((await services.GetRequiredService<ShareStops>().Stopped(Guid.Empty, [found.Row.Email], token)).Count > 0) return null;
        if (found.Kind == CollectionSendRow.Update)
            return await services.GetRequiredService<CollectionUpdates>().Compose(found.Row, found.Date, token);
        return await Confirmation(services, found.Row, token) is { } mail ? (mail, null) : null;
    }

    private async Task<Mail?> Confirmation(IServiceProvider services, CollectionSubscriptionRow row, CancellationToken token)
    {
        if (row.ConfirmedTicks != null || await services.GetRequiredService<CollectionPages>().Live(row.CollectionId,
            services.GetRequiredService<ICollectionStore>(), token) is not { TakesSignups: true } page) return null;
        return CollectionConfirmEmail.Build(row.Email, page.Name, page.Every, CollectionPages.Crop(page.Hero, "email"), page.Hero.Alt,
            config["Email:SiteUrl"] ?? "https://oggio.ca", services.GetRequiredService<CollectionSignups>().Link(row, page.Slug),
            config["Email:PostalAddress"]!.Trim());
    }
}
