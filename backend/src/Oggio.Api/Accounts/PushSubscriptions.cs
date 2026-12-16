using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;
using Oggio.Infrastructure;

namespace Oggio.Api.Accounts;

public sealed partial class AccountStore
{
    private const int SubscriptionLimit = 10;

    // Only a session with a household can own a subscription. Check expiry in memory because
    // SQLite cannot order DateTimeOffset values.
    private IQueryable<AccountSessionRow> PushSessions =>
        from s in db.AccountSessions.AsNoTracking()
        join a in db.Accounts on s.AccountId equals a.Id
        where s.EndedAt == null && a.HouseholdId != null
        select s;

    /// <summary>L2-188: a refresh moves the endpoint to this session, even on a shared browser.</summary>
    public Task<bool> SavePush(string session, string endpoint, string p256Dh, string auth, CancellationToken token)
    {
        if (endpoint is not { Length: <= 512 } || !Uri.TryCreate(endpoint, UriKind.Absolute, out var url) ||
            !url.IsWellFormedOriginalString() || url.Scheme != Uri.UriSchemeHttps ||
            url.UserInfo.Length != 0 || url.Fragment.Length != 0 || !ValidKey(p256Dh, 65) || !ValidKey(auth, 16))
            throw new ArgumentException("Invalid push subscription.");

        var id = BrowserSession.Hash(endpoint);
        return InTransaction(async ct =>
        {
            var owner = await PushSessions.SingleOrDefaultAsync(x => x.Id == session, ct);
            var now = clock.GetUtcNow();
            if (owner == null || Expired(owner, now)) return false;
            var row = await db.PushSubscriptions.SingleOrDefaultAsync(x => x.Id == id, ct);
            if (row == null)
                db.PushSubscriptions.Add(new PushSubscriptionRow
                {
                    Id = id, Endpoint = endpoint, SessionId = session, Auth = auth, P256Dh = p256Dh, CreatedAt = now,
                });
            else
            {
                if (row.SessionId != session) row.CreatedAt = now;
                row.SessionId = session;
                row.P256Dh = p256Dh;
                row.Auth = auth;
            }

            var others = await (from p in db.PushSubscriptions
                                join s in db.AccountSessions on p.SessionId equals s.Id
                                where s.AccountId == owner.AccountId && p.Id != id
                                select p).ToListAsync(ct);
            db.PushSubscriptions.RemoveRange(others.OrderByDescending(p => p.CreatedAt)
                .ThenBy(p => p.Id, StringComparer.Ordinal).Skip(SubscriptionLimit - 1));
            await db.SaveChangesAsync(ct);
            return true;
        }, token);
    }

    /// <summary>L2-188: deleted only when it is this account's, and repeatable either way.</summary>
    public Task DeletePush(Guid account, string endpoint, CancellationToken token)
    {
        var id = BrowserSession.Hash(endpoint);
        return db.PushSubscriptions.Where(p => p.Id == id && db.AccountSessions.Any(s => s.Id == p.SessionId && s.AccountId == account))
            .ExecuteDeleteAsync(token);
    }

    private static bool ValidKey(string value, int length)
    {
        if (value?.Length != System.Buffers.Text.Base64Url.GetEncodedLength(length)) return false;
        try
        {
            var bytes = WebEncoders.Base64UrlDecode(value);
            return bytes.Length == length && (length != 65 || bytes[0] == 4) && WebEncoders.Base64UrlEncode(bytes) == value;
        }
        catch (FormatException) { return false; }
    }

    /// <summary>L2-171: a failed deletion must never make a revoked or expired browser eligible.</summary>
    public async Task<IReadOnlyList<PushSubscriptionRow>> ActivePush(Guid account, CancellationToken token)
    {
        var subscriptions = await (from p in db.PushSubscriptions.AsNoTracking()
                                   join s in PushSessions on p.SessionId equals s.Id
                                   where s.AccountId == account
                                   select new { Subscription = p, Session = s }).ToListAsync(token);
        var now = clock.GetUtcNow();
        return subscriptions.Where(x => !Expired(x.Session, now)).Select(x => x.Subscription).ToList();
    }

    private Task RemovePush(string session, CancellationToken token) =>
        db.PushSubscriptions.Where(p => p.SessionId == session).ExecuteDeleteAsync(token);
}
