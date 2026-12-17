using Microsoft.EntityFrameworkCore;

namespace Oggio.Infrastructure;

/// <summary>What went, for the audit line: counts and nothing that names anyone.</summary>
public sealed record Erased(int Sessions, int Subscriptions, int Plans, bool Household, string? HouseholdId);

/// <summary>Use the same erasure path for a live request and an offline restore.</summary>
public static class AccountDeletion
{
    public static async Task<Erased?> Remove(FamilyDb db, Guid id, CancellationToken ct)
    {
        if (db.Database.CurrentTransaction == null) throw new InvalidOperationException("Erasure requires a transaction.");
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
        await db.ShareContacts.Where(x => x.AccountId == id).ExecuteDeleteAsync(ct);
        await db.Shares.Where(x => x.AccountId == id).ExecuteDeleteAsync(ct);
        // Only this sender's stops. A stop for every sender names no account and stays (L2-290).
        await db.ShareStops.Where(x => x.AccountId == id).ExecuteDeleteAsync(ct);
        await db.PendingIdentities.Where(x => x.Subject == account.Subject).ExecuteDeleteAsync(ct);
        await db.Accounts.Where(x => x.Id == id).ExecuteDeleteAsync(ct);
        if (household != null)
        {
            await db.HouseholdKeys.Where(x => x.HouseholdId == household).ExecuteDeleteAsync(ct);
            await db.Families.Where(x => x.Id == household).ExecuteDeleteAsync(ct);
        }
        var home = family == null ? null : System.Text.Json.JsonSerializer.Deserialize<Oggio.Domain.Household>(family.Data);
        var plans = home == null ? 0 : home.Plans.Length + home.TodayPlans.Length;
        return new Erased(ended, subscriptions, plans, family != null, household);
    }
}
