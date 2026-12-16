using System.Data;
using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Oggio.Application;
using Oggio.Infrastructure;

namespace Oggio.Api.Accounts;

// L2-213.8. Correlate each stage only within this process, without retaining an account identifier.
internal static class ExportAudit
{
    private static readonly byte[] Salt = RandomNumberGenerator.GetBytes(32);

    internal static string Actor(Guid account) =>
        Convert.ToHexString(HMACSHA256.HashData(Salt, account.ToByteArray()))[..16];
}

public static class ExportStatus
{
    public const string Pending = "pending", Ready = "ready", Failed = "failed", Used = "used", Expired = "expired";
}

/// <summary>What a request came to. <c>Wait</c> is set when the day's requests are spent.</summary>
public sealed record ExportRequest(string Status, DateTimeOffset RequestedAt, bool Already = false, TimeSpan? Wait = null);

/// <summary>L2-213: one export at a time and three a day, counted in the database so every replica agrees.</summary>
public sealed class ExportStore(FamilyDb db, TimeProvider clock, IConfiguration config, EmailPreferences email, ExportSeal seal,
    IHouseholds households)
{
    /// <summary>L2-215: a time the family reads is given in its own zone, as the file's name is.</summary>
    private async Task<DateTimeOffset> AtHome(Guid account, DateTimeOffset at, CancellationToken token)
    {
        var key = await db.Accounts.Where(x => x.Id == account).Select(x => x.HouseholdId).SingleOrDefaultAsync(token);
        var family = key == null ? null : await households.Find(key, token);
        return TimeZoneInfo.ConvertTime(at, TimeZoneInfo.FindSystemTimeZoneById(family?.Home?.Zone ?? "America/Toronto"));
    }

    public static readonly TimeSpan Valid = TimeSpan.FromDays(7);
    private const int Daily = 3;

    /// <summary>False until the owner turns it on and mail can leave: nothing is offered that cannot arrive.</summary>
    public bool Available => config.GetValue<bool>("Export:Enabled") && email.Available && seal.Ready;

    public async Task<ExportRequest> Request(Guid account, CancellationToken token)
    {
        var asked = await Queue(account, token);
        return asked with { RequestedAt = await AtHome(account, asked.RequestedAt, token) };
    }

    private Task<ExportRequest> Queue(Guid account, CancellationToken token) =>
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

    /// <summary>How long one download holds a link, so a second press cannot take the same file.</summary>
    private static readonly TimeSpan Lease = TimeSpan.FromMinutes(2);

    /// <summary>The account's own ready export behind a link, or null for every other link (L2-214).</summary>
    public async Task<ExportRow?> Find(Guid account, string? link, CancellationToken token)
    {
        if (link is not { Length: 43 }) return null;
        var hash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(link)));
        var found = await db.Exports.AsNoTracking().SingleOrDefaultAsync(x => x.TokenHash == hash, token);
        return found?.AccountId == account && found.Status == ExportStatus.Ready &&
            clock.GetUtcNow() - found.ReadyAt < Valid ? found : null;
    }

    /// <summary>True for the one request that may send this file now.</summary>
    public async Task<bool> Claim(ExportRow export, CancellationToken token)
    {
        var now = clock.GetUtcNow();
        var held = export.NextAttemptAt;
        if (held > now) return false;
        DateTimeOffset? until = now + Lease;
        return await db.Exports.Where(x => x.Id == export.Id && x.Status == ExportStatus.Ready && x.NextAttemptAt == held)
            .ExecuteUpdateAsync(set => set.SetProperty(x => x.NextAttemptAt, until), token) == 1;
    }

    /// <summary>The transfer was cut short: the link still works (L2-214 criterion 8).</summary>
    public Task Release(Guid export) =>
        db.Exports.Where(x => x.Id == export && x.Status == ExportStatus.Ready).ExecuteUpdateAsync(
            set => set.SetProperty(x => x.NextAttemptAt, (DateTimeOffset?)null), CancellationToken.None);

    /// <summary>L2-213 criterion 7: the last byte has left, so the file and the link go at once.</summary>
    public Task Use(Guid export)
    {
        DateTimeOffset? now = clock.GetUtcNow();
        return db.Exports.Where(x => x.Id == export && x.Status == ExportStatus.Ready).ExecuteUpdateAsync(set => set
            .SetProperty(x => x.Status, ExportStatus.Used).SetProperty(x => x.EndedAt, now)
            .SetProperty(x => x.File, (byte[]?)null).SetProperty(x => x.TokenHash, (string?)null), CancellationToken.None);
    }

    /// <summary>L2-213 criterion 9: what the account read says. A sent file reads as none.</summary>
    public async Task<(string Status, DateTimeOffset? RequestedAt)> Current(Guid account, CancellationToken token)
    {
        var latest = (await db.Exports.AsNoTracking().Where(x => x.AccountId == account)
            .Select(x => new { x.Status, x.RequestedAt }).ToListAsync(token)).MaxBy(x => x.RequestedAt);
        return latest?.Status is ExportStatus.Pending or ExportStatus.Failed
            ? (latest.Status, await AtHome(account, latest.RequestedAt, token)) : ("none", null);
    }
}
