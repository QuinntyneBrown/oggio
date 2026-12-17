using System.Globalization;
using Microsoft.EntityFrameworkCore;
using Oggio.Api.Accounts;
using Oggio.Infrastructure;

namespace Oggio.Api.Share;

/// <summary>What a stop link is about. An empty account means every sender.</summary>
public sealed record ShareStop(string AddressHash, Guid Account);

/// <summary>
/// L2-290: people who want no more share emails. Neither the link nor the row holds an address, only a hash of
/// it under the unsubscribe key. The link has to stand alone, because the address is erased once the email goes.
/// </summary>
public sealed class ShareStops(FamilyDb db, TimeProvider clock, UnsubscribeTokens tokens)
{
    private const string Prefix = "share";
    private static readonly TimeSpan Life = TimeSpan.FromDays(90);

    /// <summary>The hash that a stop keeps in place of an address.</summary>
    internal string Hash(string email) => tokens.Digest("share-stop\n" + email.Trim().ToLowerInvariant());

    /// <summary>Which of these addresses this account may not write to.</summary>
    public async Task<HashSet<string>> Stopped(Guid account, IReadOnlyCollection<string> emails, CancellationToken token)
    {
        var hashes = emails.Distinct().ToDictionary(x => x, Hash);
        var wanted = hashes.Values.Distinct().ToArray();
        var found = await db.ShareStops.AsNoTracking()
            .Where(x => (x.AccountId == account || x.AccountId == Guid.Empty) && wanted.Contains(x.AddressHash))
            .Select(x => x.AddressHash).ToListAsync(token);
        return [.. hashes.Where(x => found.Contains(x.Value)).Select(x => x.Key)];
    }

    public string Link(string email, Guid account)
    {
        var expiry = clock.GetUtcNow().Add(Life).ToUnixTimeSeconds().ToString(CultureInfo.InvariantCulture);
        return tokens.Sign($"{Prefix}.{Hash(email)}.{account:N}.{expiry}");
    }

    public ShareStop? Read(string? link) =>
        tokens.Open(link)?.Split('.') is [Prefix, { Length: 64 } hash, var id, var until] &&
        Guid.TryParseExact(id, "N", out var account) && long.TryParse(until, CultureInfo.InvariantCulture, out var expiry) &&
        expiry > clock.GetUtcNow().ToUnixTimeSeconds() ? new(hash, account) : null;

    /// <summary>Saves the choice. Asking twice is the same as asking once.</summary>
    public async Task Save(ShareStop stop, CancellationToken token)
    {
        // A sender who has gone can write to nobody.
        if (stop.Account != Guid.Empty && !await db.Accounts.AnyAsync(x => x.Id == stop.Account, token)) return;
        if (stop.Account == Guid.Empty) await EndSubscriptions(stop.AddressHash, token);
        var mine = db.ShareStops.Where(x => x.AddressHash == stop.AddressHash && x.AccountId == stop.Account);
        if (await mine.AnyAsync(token)) return;
        var row = new ShareStopRow { AddressHash = stop.AddressHash, AccountId = stop.Account, StoppedAt = clock.GetUtcNow() };
        db.ShareStops.Add(row);
        try { await db.SaveChangesAsync(token); }
        catch (DbUpdateException)
        {
            // Two clicks at once. The other one saved it.
            db.Entry(row).State = EntityState.Detached;
            if (!await mine.AnyAsync(token)) throw;
        }
    }

    /// <summary>L2-338 criterion 5: stopping every Oggio email also ends each collection's emails to that address.</summary>
    private async Task EndSubscriptions(string addressHash, CancellationToken token)
    {
        try { await db.CollectionSubscriptions.Where(x => x.AddressHash == addressHash).ExecuteDeleteAsync(token); }
        // 229: the app has never been granted the table, so it has never stored an address.
        catch (Microsoft.Data.SqlClient.SqlException refused) when (refused.Number == 229) { }
    }
}
