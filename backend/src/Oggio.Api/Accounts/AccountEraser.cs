using Microsoft.EntityFrameworkCore;
using Oggio.Infrastructure;

namespace Oggio.Api.Accounts;

/// <summary>What went, for the audit line: counts and nothing that names anyone.</summary>
public sealed record Erased(int Sessions, int Subscriptions, int Plans, bool Household, string? HouseholdId);

public sealed partial class AccountStore
{
    /// <summary>How long a retry of the same request is answered as done.</summary>
    public static readonly TimeSpan Retry = TimeSpan.FromHours(24);

    /// <summary>L2-218: the account and everything recorded about it go together, or nothing does.</summary>
    public Task<Erased?> Erase(Guid id, string? key, CancellationToken token) =>
        InTransaction<Erased?>(async ct =>
        {
            var account = await db.Accounts.AsNoTracking().SingleOrDefaultAsync(x => x.Id == id, ct);
            if (account == null) return null;
            var household = account.HouseholdId;
            var family = household == null ? null
                : await db.Families.AsNoTracking().SingleOrDefaultAsync(x => x.Id == household, ct);
            var sessions = db.AccountSessions.Where(x => x.AccountId == id);
            var subscriptions = await db.PushSubscriptions
                .Where(p => sessions.Any(s => s.Id == p.SessionId)).ExecuteDeleteAsync(ct);
            var ended = await sessions.ExecuteDeleteAsync(ct);
            await db.EmailSends.Where(x => x.AccountId == id).ExecuteDeleteAsync(ct);
            await db.PushSends.Where(x => x.AccountId == id).ExecuteDeleteAsync(ct);
            await db.Exports.Where(x => x.AccountId == id).ExecuteDeleteAsync(ct);
            await db.PendingIdentities.Where(x => x.Subject == account.Subject).ExecuteDeleteAsync(ct);
            await db.Accounts.Where(x => x.Id == id).ExecuteDeleteAsync(ct);
            if (household != null)
            {
                await db.HouseholdKeys.Where(x => x.HouseholdId == household).ExecuteDeleteAsync(ct);
                await db.Families.Where(x => x.Id == household).ExecuteDeleteAsync(ct);
            }
            var deleted = clock.GetUtcNow();
            db.DeletionKeys.Add(DeletionKeyRow.ForAccount(id, deleted));
            if (key != null) db.DeletionKeys.Add(new DeletionKeyRow { KeyHash = key, DeletedAt = deleted });
            await db.SaveChangesAsync(ct);
            var plans = family == null ? 0
                : System.Text.Json.JsonSerializer.Deserialize<Oggio.Domain.Household>(family.Data)?.Plans.Length ?? 0;
            return new Erased(ended, subscriptions, plans, family != null, household);
        }, token);

    /// <summary>True when this key finished a deletion in the last day.</summary>
    public async Task<bool> WasErased(string key, CancellationToken token)
    {
        var done = await db.DeletionKeys.AsNoTracking().SingleOrDefaultAsync(x => x.KeyHash == key, token);
        return done != null && clock.GetUtcNow() - done.DeletedAt < Retry;
    }
}
