using System.Data;
using Microsoft.EntityFrameworkCore;
using Oggio.Infrastructure;

namespace Oggio.Api.Accounts;

public static class ExportStatus
{
    public const string Pending = "pending", Ready = "ready", Failed = "failed", Used = "used", Expired = "expired";
}

/// <summary>What a request came to. <c>Wait</c> is set when the day's requests are spent.</summary>
public sealed record ExportRequest(string Status, DateTimeOffset RequestedAt, bool Already = false, TimeSpan? Wait = null);

/// <summary>L2-213: one export at a time and three a day, counted in the database so every replica agrees.</summary>
public sealed class ExportStore(FamilyDb db, TimeProvider clock, IConfiguration config, EmailPreferences email)
{
    public static readonly TimeSpan Valid = TimeSpan.FromDays(7);
    private const int Daily = 3;

    /// <summary>False until the owner turns it on and mail can leave: nothing is offered that cannot arrive.</summary>
    public bool Available => config.GetValue<bool>("Export:Enabled") && email.Available;

    public Task<ExportRequest> Request(Guid account, CancellationToken token) =>
        db.Database.CreateExecutionStrategy().ExecuteAsync(async ct =>
        {
            db.ChangeTracker.Clear();
            await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
            var now = clock.GetUtcNow();
            // A handful of rows at most, without their files.
            var mine = await db.Exports.Where(x => x.AccountId == account)
                .Select(x => new { x.Status, x.RequestedAt, x.ReadyAt }).ToListAsync(ct);
            var open = mine.FirstOrDefault(x => x.Status == ExportStatus.Pending ||
                x.Status == ExportStatus.Ready && now - x.ReadyAt < Valid);
            if (open != null) return new ExportRequest(open.Status, open.RequestedAt, Already: true);
            // A failed export does not count against the day (L2-213 criterion 4).
            var recent = mine.Where(x => x.Status != ExportStatus.Failed && now - x.RequestedAt < TimeSpan.FromDays(1))
                .Select(x => x.RequestedAt).Order().ToList();
            if (recent.Count >= Daily)
                return new ExportRequest(ExportStatus.Failed, now, Wait: recent[^Daily].AddDays(1) - now);
            db.Exports.Add(new ExportRow
            {
                Id = Guid.NewGuid(), AccountId = account, Status = ExportStatus.Pending, RequestedAt = now,
            });
            await db.SaveChangesAsync(ct);
            await transaction.CommitAsync(ct);
            return new ExportRequest(ExportStatus.Pending, now);
        }, token);

    /// <summary>L2-213 criterion 9: what the account read says. A sent file reads as none.</summary>
    public async Task<(string Status, DateTimeOffset? RequestedAt)> Current(Guid account, CancellationToken token)
    {
        var latest = (await db.Exports.AsNoTracking().Where(x => x.AccountId == account)
            .Select(x => new { x.Status, x.RequestedAt }).ToListAsync(token)).MaxBy(x => x.RequestedAt);
        return latest?.Status is ExportStatus.Pending or ExportStatus.Failed
            ? (latest.Status, latest.RequestedAt) : ("none", null);
    }
}
