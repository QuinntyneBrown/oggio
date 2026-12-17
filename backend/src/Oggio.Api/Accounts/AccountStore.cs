using System.Data;
using System.Data.Common;
using Microsoft.EntityFrameworkCore;
using Oggio.Application.Households;
using Oggio.Infrastructure;

namespace Oggio.Api.Accounts;

/// <summary>What Google verified about a person. Nothing else is read from its answer (L2-161, L2-165).</summary>
public sealed record GoogleIdentity(string Subject, string Email, string Name, string? Picture);

/// <summary>Do not send any of the new cookies until the whole sign-in has committed.</summary>
public sealed record OpenedAccount(string Next, string Session, string? HouseholdCookie);

/// <summary>A successful match opens an account or issues a choice cookie. A conflict does neither.</summary>
public sealed record AccountMatch(OpenedAccount? Opened, string? Choice = null);

/// <summary>A browser's live session. <c>Renewed</c> asks for the cookie's 30 days to start again.</summary>
public sealed record SignedIn(Guid Account, string Session, string? Household, bool Renewed);

/// <summary>
/// Accounts, their sessions and the short-lived state of a sign-in. Session cookies are stored
/// as SHA-256 hashes, so a copy of the database grants no account access (L2-162).
/// </summary>
public sealed partial class AccountStore(FamilyDb db, TimeProvider clock)
{
    /// <summary>L2-200: a session ends after 30 days without use, and 90 days after sign-in at the latest.</summary>
    public static readonly TimeSpan Idle = TimeSpan.FromDays(30);
    public static readonly TimeSpan Longest = TimeSpan.FromDays(90);
    /// <summary>The last-active time is written at most this often, so a busy page costs one write.</summary>
    public static readonly TimeSpan Renewal = TimeSpan.FromMinutes(5);
    /// <summary>L2-200: an account holds at most ten devices.</summary>
    public const int Devices = 10;
    internal static readonly TimeSpan Attempt = TimeSpan.FromMinutes(10);

    private long Now => clock.GetUtcNow().ToUnixTimeSeconds();

    private static bool Expired(AccountSessionRow session, DateTimeOffset now) =>
        now - session.LastActiveAt >= Idle || now - session.SignedInAt >= Longest;

    /// <summary>Null for an unknown, ended or expired session: the browser is then signed out.</summary>
    public async Task<SignedIn?> Resume(string session, CancellationToken token)
    {
        var found = await (from row in db.AccountSessions
                           join account in db.Accounts on row.AccountId equals account.Id
                           where row.Id == session
                           select new { Session = row, account.HouseholdId }).SingleOrDefaultAsync(token);
        if (found == null || found.Session.EndedAt != null) return null;
        var now = clock.GetUtcNow();
        if (Expired(found.Session, now))
        {
            await End(session, "expired", token);
            return null;
        }
        var renewed = now - found.Session.LastActiveAt >= Renewal;
        if (renewed)
        {
            found.Session.LastActiveAt = now;
            await db.SaveChangesAsync(token);
        }
        return new(found.Session.AccountId, session, found.HouseholdId, renewed);
    }

    /// <summary>Signs a browser in and returns the cookie value. A session it already held is ended.</summary>
    public async Task<string> Issue(Guid account, string device, string? city, string? replaces, CancellationToken token)
    {
        var now = clock.GetUtcNow();
        var raw = AccountCookies.New();
        // L2-162: the replaced cookie may belong to a different Google account on this browser.
        var live = await db.AccountSessions.Where(x => x.EndedAt == null && (x.AccountId == account || x.Id == replaces))
            .ToListAsync(token);
        var kept = live.Where(x => x.Id != replaces).OrderByDescending(x => x.LastActiveAt).Take(Devices - 1).ToHashSet();
        foreach (var old in live.Where(x => !kept.Contains(x)))
        {
            await RemovePush(old.Id, token);
            old.EndedAt = now;
            old.EndReason = "replaced";
        }
        db.AccountSessions.Add(new AccountSessionRow
        {
            Id = BrowserSession.Hash(raw), AccountId = account, Device = device, City = city, SignedInAt = now, LastActiveAt = now,
        });
        await db.SaveChangesAsync(token);
        return raw;
    }

    /// <summary>L2-171: try cleanup even on a repeated sign-out. A failed cleanup must never keep a session live.</summary>
    public async Task<bool> End(string session, string reason, CancellationToken token)
    {
        try
        {
            return await InTransaction(async ct =>
            {
                try { await RemovePush(session, ct); }
                catch (DbException ex) { throw new PushCleanupFailed(ex); }
                return await MarkEnded(session, reason, ct);
            }, token);
        }
        catch (PushCleanupFailed) when (!token.IsCancellationRequested)
        {
            // The transaction has rolled back. A subscription left behind cannot be used
            // once its session ends, even if this browser never retries the request.
            return await MarkEnded(session, reason, token);
        }
    }

    private sealed class PushCleanupFailed(Exception cause) : Exception("Push cleanup failed.", cause);

    private async Task<bool> MarkEnded(string session, string reason, CancellationToken token)
    {
        var live = db.AccountSessions.Where(x => x.Id == session && x.EndedAt == null);
        var row = await live.AsNoTracking().SingleOrDefaultAsync(token);
        if (row == null) return false;
        var now = clock.GetUtcNow();
        var expired = Expired(row, now);
        var ended = await live.ExecuteUpdateAsync(set => set.SetProperty(x => x.EndedAt, now)
            .SetProperty(x => x.EndReason, expired ? "expired" : reason), token);
        return ended == 1 && !expired;
    }

    /// <summary>How long an ended session's row is kept (L2-200 criterion 6).</summary>
    private static readonly TimeSpan Kept = TimeSpan.FromDays(7);

    /// <summary>Deletes sessions that were ended, or ran out, more than seven days ago.</summary>
    public async Task PurgeSessions(CancellationToken token)
    {
        var now = clock.GetUtcNow();
        // Ten live rows an account at most, so the dates are compared here on every database.
        var rows = await db.AccountSessions.AsNoTracking()
            .Select(x => new { x.Id, x.SignedInAt, x.LastActiveAt, x.EndedAt }).ToListAsync(token);
        var old = rows.Where(x => now - (x.EndedAt ??
                new[] { x.LastActiveAt + Idle, x.SignedInAt + Longest }.Min()) >= Kept)
            .Select(x => x.Id).ToList();
        foreach (var batch in old.Chunk(100))
            await db.AccountSessions.Where(x => batch.Contains(x.Id)).ExecuteDeleteAsync(token);
    }

    public Task<AccountRow?> Find(Guid id, CancellationToken token) =>
        db.Accounts.SingleOrDefaultAsync(x => x.Id == id, token);

    /// <summary>
    /// L2-153: only the Google subject identifies an account. Check a new or changed address and
    /// save it in one transaction so a reassigned email cannot open or duplicate another account.
    /// </summary>
    public Task<AccountMatch> Match(GoogleIdentity person, bool signUp,
        Func<AccountRow, bool, CancellationToken, Task<OpenedAccount>> open, CancellationToken token,
        string? pending = null, string? returnTo = null) =>
        InTransaction(async ct =>
        {
            if (pending != null && await Drop(pending, ct, requireLive: true) != 1)
                return new AccountMatch(null);
            var account = await db.Accounts.SingleOrDefaultAsync(x => x.Subject == person.Subject, ct);
            // The database may compare strings without regard to case. Subjects must match exactly.
            if (account != null && account.Subject != person.Subject) return new AccountMatch(null);
            if (account?.Email != person.Email)
            {
                var address = person.Email.ToUpperInvariant();
                if (await db.Accounts.AnyAsync(x => x.Email.ToUpper() == address && x.Subject != person.Subject, ct))
                    return new AccountMatch(null);
            }
            var created = account == null;
            var now = clock.GetUtcNow();
            if (account == null)
            {
                if (!signUp) return new AccountMatch(null, await Hold(person, returnTo, ct));
                // L2-181: once this subject has an account, no other browser's pending choice
                // may keep a second copy of their profile or restore it after erasure.
                // Recheck the subject in memory for databases with a case-insensitive collation.
                var prior = await db.PendingIdentities.Where(x => x.Subject == person.Subject).ToListAsync(ct);
                db.PendingIdentities.RemoveRange(prior.Where(x => x.Subject == person.Subject));
                account = new AccountRow
                {
                    Id = Guid.NewGuid(), Subject = person.Subject, Email = person.Email, Name = person.Name, CreatedAt = now
                };
                db.Accounts.Add(account);
            }
            account.Email = person.Email;
            account.Name = person.Name;
            account.PictureUrl = person.Picture;
            account.LastSignInAt = now;
            await db.SaveChangesAsync(ct);
            // A creation limit or a failed session write also rolls back the profile.
            return new AccountMatch(await open(account, created, ct));
        }, token);

    private Task<T> InTransaction<T>(Func<CancellationToken, Task<T>> write, CancellationToken token) =>
        db.Database.CreateExecutionStrategy().ExecuteAsync(async ct =>
        {
            // On a retry discard any rows tracked by the rolled-back attempt.
            db.ChangeTracker.Clear();
            await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
            var result = await write(ct);
            await transaction.CommitAsync(ct);
            return result;
        }, token);

    /// <summary>Called inside the same serializable transaction as the attachment.</summary>
    public Task<bool> HasOwner(string household, CancellationToken token) =>
        db.Accounts.AnyAsync(x => x.HouseholdId == household, token);

    /// <summary>L2-160: the household opens wherever this account signs in.</summary>
    public async Task Attach(AccountRow account, string household, CancellationToken token)
    {
        account.HouseholdId = household;
        await db.SaveChangesAsync(token);
    }

    /// <summary>Restart after deletion. Roll back the new household if another browser got there first.</summary>
    public Task<Session> Restart(Guid account, string household, Func<CancellationToken, Task<Session>> create,
        CancellationToken token) => InTransaction(async ct =>
        {
            var session = await create(ct);
            var attached = await db.Accounts.Where(x => x.Id == account && x.HouseholdId == null)
                .ExecuteUpdateAsync(set => set.SetProperty(x => x.HouseholdId, household), ct);
            if (attached != 1) throw new DbUpdateConcurrencyException();
            return session;
        }, token);

    public Task<bool> HouseholdExists(string id, CancellationToken token) =>
        db.Families.AnyAsync(x => x.Id == id, token);

    /// <summary>The household a lent cookie opens, or null when the cookie is unknown.</summary>
    public async Task<string?> Key(string id, CancellationToken token) =>
        (await db.HouseholdKeys.AsNoTracking().SingleOrDefaultAsync(x => x.Id == id, token))?.HouseholdId;

    /// <summary>
    /// L2-160: gives a browser that signed in its own cookie for the account's household, so signing
    /// out there does not lock the family out.
    /// </summary>
    public async Task<string> Lend(string household, CancellationToken token)
    {
        var raw = AccountCookies.NewKey();
        db.HouseholdKeys.Add(new HouseholdKeyRow { Id = BrowserSession.Hash(raw), HouseholdId = household });
        await db.SaveChangesAsync(token);
        return raw;
    }

    /// <summary>L2-160: after a household is deleted its account stays, with none, and no lent cookie opens it.</summary>
    public Task Forget(string household, Func<CancellationToken, Task> erase, CancellationToken token) =>
        db.Database.CreateExecutionStrategy().ExecuteInTransactionAsync(async ct =>
        {
            // The request-scoped household repository shares this context and transaction.
            await erase(ct);
            var sessions = from s in db.AccountSessions
                           join a in db.Accounts on s.AccountId equals a.Id
                           where a.HouseholdId == household
                           select s.Id;
            await db.PushSubscriptions.Where(p => sessions.Contains(p.SessionId)).ExecuteDeleteAsync(ct);
            // L2-291: the family's addresses go with it. Other people stay with the account.
            await db.ShareContacts.Where(c => c.Member != null &&
                db.Accounts.Any(a => a.Id == c.AccountId && a.HouseholdId == household)).ExecuteDeleteAsync(ct);
            await db.Accounts.Where(x => x.HouseholdId == household)
                .ExecuteUpdateAsync(set => set.SetProperty(x => x.HouseholdId, (string?)null), ct);
            await db.HouseholdKeys.Where(x => x.HouseholdId == household).ExecuteDeleteAsync(ct);
        }, async ct => !await db.Families.AnyAsync(x => x.Id == household, ct), token);

    /// <summary>Starts an attempt and clears the ones that ran out of time.</summary>
    public async Task Begin(string state, string browser, string nonce, string verifier, bool signUp, string? returnTo,
        CancellationToken token)
    {
        var now = Now;
        await db.AuthAttempts.Where(x => x.Expires <= now).ExecuteDeleteAsync(token);
        await db.PendingIdentities.Where(x => x.Expires <= now).ExecuteDeleteAsync(token);
        db.AuthAttempts.Add(new AuthAttemptRow
        {
            Id = state, Browser = browser, Nonce = nonce, Verifier = verifier, SignUp = signUp, ReturnTo = returnTo,
            Expires = now + (long)Attempt.TotalSeconds,
        });
        await db.SaveChangesAsync(token);
    }

    /// <summary>L2-161: the attempt for this state and browser, exactly once and within ten minutes.</summary>
    public async Task<AuthAttemptRow?> Take(string state, string browser, CancellationToken token)
    {
        var matches = db.AuthAttempts.Where(x => x.Id == state && x.Browser == browser && !x.Used);
        var attempt = await matches.AsNoTracking().SingleOrDefaultAsync(token);
        // Only the callback that deletes the matching row can use the verifier, even on a race or cancellation.
        if (attempt == null || await matches.ExecuteDeleteAsync(token) != 1) return null;
        return attempt.Expires > Now ? attempt : null;
    }

    /// <summary>L2-157: keeps a verified identity with no account for ten minutes, on the server only.</summary>
    private async Task<string> Hold(GoogleIdentity person, string? returnTo, CancellationToken token)
    {
        var choice = AccountCookies.New();
        db.PendingIdentities.Add(new PendingIdentityRow
        {
            Id = BrowserSession.Hash(choice), Subject = person.Subject, Email = person.Email, Name = person.Name,
            PictureUrl = person.Picture, ReturnTo = returnTo, Expires = Now + (long)Attempt.TotalSeconds,
        });
        await db.SaveChangesAsync(token);
        return choice;
    }

    public async Task<(PendingIdentityRow Identity, long RemainingMs)?> Held(string browser, CancellationToken token)
    {
        var held = await db.PendingIdentities.AsNoTracking().SingleOrDefaultAsync(x => x.Id == browser, token);
        if (held == null) return null;
        var remaining = held.Expires * 1000 - clock.GetUtcNow().ToUnixTimeMilliseconds();
        if (remaining > 0) return (held, remaining);
        await Drop(browser, token);
        return null;
    }

    public Task<int> Drop(string browser, CancellationToken token, bool requireLive = false)
    {
        var now = Now;
        return db.PendingIdentities.Where(x => x.Id == browser && (!requireLive || x.Expires > now)).ExecuteDeleteAsync(token);
    }
}
