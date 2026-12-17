using Microsoft.EntityFrameworkCore;
using Oggio.Api.Email;
using Oggio.Infrastructure;

namespace Oggio.Api.Share;

/// <summary>
/// L2-288: hands each queued share to the mail provider. A row is claimed before any work, so two replicas never
/// send one email. When a row finishes, for any reason, the name, address and note go in the same update.
/// </summary>
public sealed class ShareJob(IServiceScopeFactory scopes, TimeProvider clock, IConfiguration config, ILogger<ShareJob> logger)
    : BackgroundService
{
    private static readonly TimeSpan Every = TimeSpan.FromSeconds(5);
    /// <summary>How long a temporary refusal is retried, and how long anyone's address can wait.</summary>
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
                logger.LogWarning("The share sweep failed ({Kind}). The next one will retry.", ex.GetType().Name);
            }
        } while (await timer.WaitForNextTickAsync(stoppingToken));
    }

    public async Task Run(CancellationToken token)
    {
        await using var scope = scopes.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<FamilyDb>();
        var now = clock.GetUtcNow();
        var available = scope.ServiceProvider.GetRequiredService<ShareSettings>().Available;
        // While sharing is off this costs the database one look an hour.
        if (now - cleaned >= Housekeeping)
        {
            await GiveUp(db, now, token);
            var old = (now - Kept).UtcTicks;
            await db.Shares.Where(x => x.EndedTicks <= old).ExecuteDeleteAsync(token);
            cleaned = now;
        }
        if (!available) return;

        var due = now.UtcTicks;
        var waiting = await db.Shares.AsNoTracking()
            .Where(x => x.State == ShareState.Sending || x.State == ShareState.Queued && (x.NextAttemptTicks == null || x.NextAttemptTicks <= due))
            .OrderBy(x => x.CreatedTicks).ThenBy(x => x.Position)
            .Select(x => new { x.Id, x.State, x.Attempts }).Take(200).ToListAsync(token);
        if (waiting.Count == 0) return;
        await GiveUp(db, now, token);
        var slot = false;
        foreach (var share in waiting.Where(x => x.State == ShareState.Queued))
        {
            if (!slot && !await scope.ServiceProvider.GetRequiredService<MailAllowance>().TryTakeForExport(token)) return;
            // When another worker has this one, its slot serves the next. Otherwise a race would use up the minute.
            try { slot = !await Attempt(share.Id, share.Attempts, token); }
            catch (Exception ex) when (!token.IsCancellationRequested)
            {
                slot = false;
                logger.LogWarning("Share delivery: {Result} ({Kind}).", "error", ex.GetType().Name);
            }
        }
    }

    /// <summary>Ends whatever waited too long, or was being sent when its worker stopped.</summary>
    private static async Task GiveUp(FamilyDb db, DateTimeOffset now, CancellationToken token)
    {
        long late = (now - Patience).UtcTicks, abandoned = (now - Abandoned).UtcTicks;
        await Finish(db.Shares.Where(x => x.State == ShareState.Queued && x.CreatedTicks < late ||
            x.State == ShareState.Sending && x.NextAttemptTicks < abandoned), ShareState.Failed, now, token);
    }

    private static Task<int> Finish(IQueryable<ShareRow> rows, string state, DateTimeOffset now, CancellationToken token)
    {
        long? ended = now.UtcTicks;
        return rows.ExecuteUpdateAsync(set => set.SetProperty(x => x.State, state).SetProperty(x => x.EndedTicks, ended)
            .SetProperty(x => x.NextAttemptTicks, (long?)null).SetProperty(x => x.Name, (string?)null)
            .SetProperty(x => x.Email, (string?)null).SetProperty(x => x.Note, (string?)null), token);
    }

    /// <returns>False when another worker claimed it first, so nothing was sent.</returns>
    private async Task<bool> Attempt(Guid id, int tried, CancellationToken token)
    {
        // Each email has a scope of its own, so one failure never affects the next.
        await using var scope = scopes.CreateAsyncScope();
        var services = scope.ServiceProvider;
        var db = services.GetRequiredService<FamilyDb>();
        var rows = db.Shares.Where(x => x.Id == id);
        long? claimed = clock.GetUtcNow().UtcTicks;
        if (await rows.Where(x => x.State == ShareState.Queued && x.Attempts == tried).ExecuteUpdateAsync(set => set
            .SetProperty(x => x.State, ShareState.Sending).SetProperty(x => x.Attempts, tried + 1)
            .SetProperty(x => x.NextAttemptTicks, claimed), token) != 1) return false;

        var outcome = ShareState.Failed;
        try
        {
            var mail = await Compose(services, id, token);
            if (mail == null) outcome = ShareState.Skipped;
            else
            {
                await services.GetRequiredService<IMailSender>().Send(mail, token);
                outcome = ShareState.Sent;
            }
        }
        catch (TransientMailException) { outcome = ShareState.Queued; }
        catch (Exception ex) when (!token.IsCancellationRequested)
        {
            logger.LogWarning("Share delivery could not be confirmed ({Kind}).", ex.GetType().Name);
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
        logger.LogInformation("Share delivery: {Result}, attempt {Attempt}.", outcome, tried + 1);
        return true;
    }

    /// <summary>The email as things stand now, or null when it must not go: the event or the sender is gone, or this person stopped.</summary>
    private async Task<Mail?> Compose(IServiceProvider services, Guid id, CancellationToken token)
    {
        var db = services.GetRequiredService<FamilyDb>();
        var row = await db.Shares.AsNoTracking().SingleOrDefaultAsync(x => x.Id == id, token);
        if (row?.Email is not { } to) return null;
        var found = await services.GetRequiredService<ShareEvents>().Find(row.Kind, row.EventId, token);
        if (found.Event is not { } item || await services.GetRequiredService<ShareContacts>().Sender(row.AccountId, token) is not { } sender)
            return null;
        var stops = services.GetRequiredService<ShareStops>();
        // The last thing read before it leaves (L2-290 criterion 3).
        if ((await stops.Stopped(row.AccountId, [to], token)).Count > 0) return null;
        var site = config["Email:SiteUrl"] ?? "https://oggio.ca";
        string Link(Guid account) => $"{site}/unsubscribe?t={stops.Link(to, account)}";
        if (item.Link != null && sender != "A friend")
        {
            var provider = services.GetRequiredService<Microsoft.AspNetCore.DataProtection.IDataProtectionProvider>();
            var signature = EventSender.Sign(provider, item.Link, sender);
            item = item with { Link = item.Link + "?from=" + signature };
        }
        return ShareEmail.Build(to, row.Name ?? "", sender, row.Note, item, site, Link(row.AccountId), Link(Guid.Empty),
            config["Email:PostalAddress"]!.Trim());
    }
}
