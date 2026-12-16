using Microsoft.EntityFrameworkCore;
using Oggio.Infrastructure;

namespace Oggio.Api.Accounts;

/// <summary>What Google verified about a person. Nothing else is read from its answer (L2-161, L2-165).</summary>
public sealed record GoogleIdentity(string Subject, string Email, string Name, string? Picture);

/// <summary>A browser's live session. <c>Renewed</c> asks for the cookie's 30 days to start again.</summary>
public sealed record SignedIn(Guid Account, string Session, string? Household, bool Renewed);

/// <summary>
/// Accounts, their sessions and the short-lived state of a sign-in. Every secret is stored as its
/// SHA-256, so a copy of the database opens nothing (L2-162).
/// </summary>
public sealed class AccountStore(FamilyDb db, TimeProvider clock)
{
    /// <summary>L2-200: a session ends after 30 days without use, and 90 days after sign-in at the latest.</summary>
    public static readonly TimeSpan Idle = TimeSpan.FromDays(30);
    public static readonly TimeSpan Longest = TimeSpan.FromDays(90);
    /// <summary>The last-active time is written at most this often, so a busy page costs one write.</summary>
    public static readonly TimeSpan Renewal = TimeSpan.FromMinutes(5);
    /// <summary>L2-200: an account holds at most ten devices.</summary>
    public const int Devices = 10;
    private static readonly TimeSpan Attempt = TimeSpan.FromMinutes(10);

    private long Now => clock.GetUtcNow().ToUnixTimeSeconds();

    /// <summary>Null for an unknown, ended or expired session: the browser is then signed out.</summary>
    public async Task<SignedIn?> Resume(string session, CancellationToken token)
    {
        var found = await (from row in db.AccountSessions
                           join account in db.Accounts on row.AccountId equals account.Id
                           where row.Id == session
                           select new { Session = row, account.HouseholdId }).SingleOrDefaultAsync(token);
        if (found == null || found.Session.EndedAt != null) return null;
        var now = clock.GetUtcNow();
        if (now - found.Session.LastActiveAt >= Idle || now - found.Session.SignedInAt >= Longest)
        {
            found.Session.EndedAt = now;
            found.Session.EndReason = "expired";
            await db.SaveChangesAsync(token);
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
    public async Task<string> Issue(Guid account, string device, string? replaces, CancellationToken token)
    {
        var now = clock.GetUtcNow();
        var raw = AccountCookies.New();
        var live = await db.AccountSessions.Where(x => x.AccountId == account && x.EndedAt == null).ToListAsync(token);
        var kept = live.Where(x => x.Id != replaces).OrderByDescending(x => x.LastActiveAt).Take(Devices - 1).ToHashSet();
        foreach (var old in live.Where(x => !kept.Contains(x)))
        {
            old.EndedAt = now;
            old.EndReason = "replaced";
        }
        db.AccountSessions.Add(new AccountSessionRow
        {
            Id = BrowserSession.Hash(raw), AccountId = account, Device = device, SignedInAt = now, LastActiveAt = now,
        });
        await db.SaveChangesAsync(token);
        return raw;
    }

    /// <summary>Ends a session at once. Ending one that is unknown or already over changes nothing.</summary>
    /// <summary>Ends a session that is still open. False when there was none to end.</summary>
    public async Task<bool> End(string session, string reason, CancellationToken token)
    {
        var now = clock.GetUtcNow();
        return await db.AccountSessions.Where(x => x.Id == session && x.EndedAt == null).ExecuteUpdateAsync(set =>
            set.SetProperty(x => x.EndedAt, now).SetProperty(x => x.EndReason, reason), token) > 0;
    }

    public Task<AccountRow?> Find(Guid id, CancellationToken token) =>
        db.Accounts.SingleOrDefaultAsync(x => x.Id == id, token);

    public Task<AccountRow?> Find(string subject, CancellationToken token) =>
        db.Accounts.SingleOrDefaultAsync(x => x.Subject == subject, token);

    /// <summary>L2-153: a new person gets one account. A second sign-up for the same person finds it.</summary>
    public async Task<AccountRow> SignUp(GoogleIdentity person, CancellationToken token)
    {
        var now = clock.GetUtcNow();
        var account = new AccountRow
        {
            Id = Guid.NewGuid(), Subject = person.Subject, Email = person.Email, Name = person.Name,
            PictureUrl = person.Picture, CreatedAt = now, LastSignInAt = now,
        };
        db.Accounts.Add(account);
        try
        {
            await db.SaveChangesAsync(token);
            return account;
        }
        catch (DbUpdateException)
        {
            // Two sign-ups for one person raced. The unique subject kept one account.
            db.Entry(account).State = EntityState.Detached;
            return await Find(person.Subject, token) ?? throw new InvalidOperationException("The account could not be saved.");
        }
    }

    /// <summary>L2-154: each sign-in takes the name, email and photo Google reports now.</summary>
    public async Task Refresh(AccountRow account, GoogleIdentity person, CancellationToken token)
    {
        account.Email = person.Email;
        account.Name = person.Name;
        account.PictureUrl = person.Picture;
        account.LastSignInAt = clock.GetUtcNow();
        await db.SaveChangesAsync(token);
    }

    /// <summary>L2-160: the household opens wherever this account signs in.</summary>
    public async Task Attach(AccountRow account, string household, CancellationToken token)
    {
        account.HouseholdId = household;
        await db.SaveChangesAsync(token);
    }

    public Task Attach(Guid account, string household, CancellationToken token) =>
        db.Accounts.Where(x => x.Id == account).ExecuteUpdateAsync(set => set.SetProperty(x => x.HouseholdId, household), token);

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
            await db.Accounts.Where(x => x.HouseholdId == household)
                .ExecuteUpdateAsync(set => set.SetProperty(x => x.HouseholdId, (string?)null), ct);
            await db.HouseholdKeys.Where(x => x.HouseholdId == household).ExecuteDeleteAsync(ct);
        }, async ct => !await db.Families.AnyAsync(x => x.Id == household, ct), token);

    /// <summary>Starts an attempt and clears the ones that ran out of time.</summary>
    public async Task Begin(string state, string browser, string nonce, string verifier, bool signUp, string? returnTo,
        CancellationToken token)
    {
        var now = Now;
        await db.AuthAttempts.Where(x => x.Expires < now).ExecuteDeleteAsync(token);
        await db.PendingIdentities.Where(x => x.Expires < now).ExecuteDeleteAsync(token);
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
        var now = Now;
        var taken = await db.AuthAttempts.Where(x => x.Id == state && x.Browser == browser && !x.Used && x.Expires >= now)
            .ExecuteUpdateAsync(set => set.SetProperty(x => x.Used, true), token);
        return taken == 1 ? await db.AuthAttempts.AsNoTracking().SingleAsync(x => x.Id == state, token) : null;
    }

    /// <summary>L2-157: keeps a verified identity with no account for ten minutes, on the server only.</summary>
    public async Task Hold(string browser, GoogleIdentity person, string? returnTo, CancellationToken token)
    {
        await Drop(browser, token);
        db.PendingIdentities.Add(new PendingIdentityRow
        {
            Id = browser, Subject = person.Subject, Email = person.Email, Name = person.Name,
            PictureUrl = person.Picture, ReturnTo = returnTo, Expires = Now + (long)Attempt.TotalSeconds,
        });
        await db.SaveChangesAsync(token);
    }

    public async Task<PendingIdentityRow?> Held(string browser, CancellationToken token)
    {
        var now = Now;
        return await db.PendingIdentities.AsNoTracking().SingleOrDefaultAsync(x => x.Id == browser && x.Expires >= now, token);
    }

    public Task Drop(string browser, CancellationToken token) =>
        db.PendingIdentities.Where(x => x.Id == browser).ExecuteDeleteAsync(token);
}
