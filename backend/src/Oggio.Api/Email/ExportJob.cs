using System.Buffers.Text;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;
using Oggio.Api.Accounts;
using Oggio.Infrastructure;

namespace Oggio.Api.Email;

/// <summary>
/// L2-213: builds the file of each pending export, keeps it encrypted and emails one link to it. The attempt
/// is claimed before any work, so two replicas never do it at once and a crash still retries.
/// </summary>
public sealed class ExportJob(IServiceScopeFactory scopes, TimeProvider clock, IConfiguration config,
    ILogger<ExportJob> logger) : BackgroundService
{
    public const string Purpose = "Oggio.Export";
    private const int Attempts = 3;
    /// <summary>The wait after the first and the second attempt: all three are within 45 minutes.</summary>
    private static readonly TimeSpan[] Waits = [TimeSpan.FromMinutes(5), TimeSpan.FromMinutes(15), TimeSpan.FromMinutes(15)];
    private static readonly TimeSpan Kept = TimeSpan.FromDays(30);
    // L2-213 criterion 8: the log names an account only by a hash that means nothing outside this server.
    private static readonly byte[] Salt = RandomNumberGenerator.GetBytes(32);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromMinutes(1), clock);
        do
        {
            try { await Run(stoppingToken); }
            catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
            {
                logger.LogWarning("The export sweep failed ({Kind}). The next one will retry.", ex.GetType().Name);
            }
        } while (await timer.WaitForNextTickAsync(stoppingToken));
    }

    public async Task Run(CancellationToken token)
    {
        await using var scope = scopes.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<FamilyDb>();
        await Clean(db, token);
        if (!scope.ServiceProvider.GetRequiredService<ExportStore>().Available) return;
        var now = clock.GetUtcNow();
        var pending = await db.Exports.AsNoTracking().Where(x => x.Status == ExportStatus.Pending)
            .Select(x => new { x.Id, x.AccountId, x.RequestedAt, x.Attempts, x.NextAttemptAt }).ToListAsync(token);
        foreach (var export in pending.Where(x => x.NextAttemptAt == null || x.NextAttemptAt <= now)
                     .OrderBy(x => x.RequestedAt))
        {
            if (export.Attempts >= Attempts) await Fail(db, export.Id, token);
            else if (scope.ServiceProvider.GetRequiredService<MailAllowance>().TryTake())
                await Attempt(export.Id, export.AccountId, export.RequestedAt, export.Attempts, token);
            else return;
        }
    }

    /// <summary>L2-213 criterion 7: a file and its token go after seven days, and the row thirty days later.</summary>
    private async Task Clean(FamilyDb db, CancellationToken token)
    {
        var now = clock.GetUtcNow();
        // L2-218 criterion 6: the record of a deletion's key lasts a day.
        var keys = await db.DeletionKeys.AsNoTracking().ToListAsync(token);
        foreach (var old in keys.Where(x => now - x.DeletedAt >= AccountStore.Retry))
            await db.DeletionKeys.Where(x => x.KeyHash == old.KeyHash).ExecuteDeleteAsync(token);
        var rows = await db.Exports.AsNoTracking().Where(x => x.Status != ExportStatus.Pending)
            .Select(x => new { x.Id, x.Status, x.RequestedAt, x.ReadyAt, x.EndedAt }).ToListAsync(token);
        foreach (var row in rows)
        {
            if (row.Status == ExportStatus.Ready)
            {
                if (now - row.ReadyAt >= ExportStore.Valid)
                    await db.Exports.Where(x => x.Id == row.Id).ExecuteUpdateAsync(set => set
                        .SetProperty(x => x.Status, ExportStatus.Expired).SetProperty(x => x.EndedAt, now)
                        .SetProperty(x => x.File, (byte[]?)null).SetProperty(x => x.TokenHash, (string?)null), token);
            }
            else if (now - (row.EndedAt ?? row.RequestedAt) >= Kept)
                await db.Exports.Where(x => x.Id == row.Id).ExecuteDeleteAsync(token);
        }
    }

    private Task Fail(FamilyDb db, Guid id, CancellationToken token)
    {
        var now = clock.GetUtcNow();
        return db.Exports.Where(x => x.Id == id && x.Status == ExportStatus.Pending)
            .ExecuteUpdateAsync(set => set.SetProperty(x => x.Status, ExportStatus.Failed).SetProperty(x => x.EndedAt, now)
                .SetProperty(x => x.File, (byte[]?)null).SetProperty(x => x.TokenHash, (string?)null), token);
    }

    private async Task Attempt(Guid id, Guid account, DateTimeOffset requestedAt, int tried, CancellationToken token)
    {
        // Each export has a scope of its own, so one failure never affects the next.
        await using var scope = scopes.CreateAsyncScope();
        var services = scope.ServiceProvider;
        var db = services.GetRequiredService<FamilyDb>();
        DateTimeOffset? next = clock.GetUtcNow() + Waits[tried];
        var claimed = await db.Exports.Where(x => x.Id == id && x.Status == ExportStatus.Pending && x.Attempts == tried)
            .ExecuteUpdateAsync(set => set.SetProperty(x => x.Attempts, tried + 1).SetProperty(x => x.NextAttemptAt, next), token);
        if (claimed != 1) return;
        var actor = Convert.ToHexString(HMACSHA256.HashData(Salt, account.ToByteArray()))[..16];
        try
        {
            var (name, content) = await services.GetRequiredService<ExportBuilder>().Build(account, requestedAt, token);
            var sealedFile = services.GetRequiredService<IDataProtectionProvider>().CreateProtector(Purpose).Protect(content);
            var link = Base64Url.EncodeToString(RandomNumberGenerator.GetBytes(32));
            var hash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(link)));
            // Stored before the email leaves, so the link it carries always has a file behind it.
            await db.Exports.Where(x => x.Id == id).ExecuteUpdateAsync(set => set.SetProperty(x => x.File, sealedFile)
                .SetProperty(x => x.FileName, name).SetProperty(x => x.Size, content.Length)
                .SetProperty(x => x.TokenHash, hash), token);
            var to = await db.Accounts.AsNoTracking().SingleAsync(x => x.Id == account, token);
            var mail = ExportEmail.Build(to.Email, to.Name.Split(' ')[0], config["Email:SiteUrl"] ?? "https://oggio.ca", link);
            await services.GetRequiredService<IMailSender>().Send(mail, token);
            DateTimeOffset? ready = clock.GetUtcNow();
            await db.Exports.Where(x => x.Id == id && x.Status == ExportStatus.Pending)
                .ExecuteUpdateAsync(set => set.SetProperty(x => x.Status, ExportStatus.Ready).SetProperty(x => x.ReadyAt, ready)
                    .SetProperty(x => x.NextAttemptAt, (DateTimeOffset?)null),
                    CancellationToken.None);
            logger.LogInformation("Export sent: account {Account}, {Size} bytes.", actor, content.Length);
        }
        catch (Exception ex) when (!token.IsCancellationRequested)
        {
            logger.LogWarning("An export attempt failed: account {Account}, attempt {Attempt} ({Kind}).",
                actor, tried + 1, ex.GetType().Name);
            if (tried + 1 >= Attempts) await Fail(db, id, token);
        }
    }
}
