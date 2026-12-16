using Microsoft.EntityFrameworkCore;
using Oggio.Infrastructure;

namespace Oggio.Api.Accounts;

public sealed partial class AccountStore
{
    /// <summary>How long a retry of the same request is answered as done.</summary>
    public static readonly TimeSpan Retry = TimeSpan.FromHours(24);

    /// <summary>L2-218: the account and everything recorded about it go together, or nothing does.</summary>
    public Task<Erased?> Erase(Guid id, string? key, CancellationToken token) =>
        InTransaction<Erased?>(async ct =>
        {
            var erased = await AccountDeletion.Remove(db, id, ct);
            if (erased == null) return null;
            var deleted = clock.GetUtcNow();
            db.DeletionKeys.Add(DeletionKeyRow.ForAccount(id, deleted));
            if (key != null) db.DeletionKeys.Add(new DeletionKeyRow { KeyHash = key, DeletedAt = deleted });
            await db.SaveChangesAsync(ct);
            return erased;
        }, token);

    /// <summary>True when this key finished a deletion in the last day.</summary>
    public async Task<bool> WasErased(string key, CancellationToken token)
    {
        var done = await db.DeletionKeys.AsNoTracking().SingleOrDefaultAsync(x => x.KeyHash == key, token);
        return done != null && clock.GetUtcNow() - done.DeletedAt < Retry;
    }
}
