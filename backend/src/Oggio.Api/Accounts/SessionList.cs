using Microsoft.EntityFrameworkCore;

namespace Oggio.Api.Accounts;

/// <summary>L2-201: what a family would recognise a device by, and nothing else.</summary>
public sealed record Device(string Name, string Kind, string? Place, DateTimeOffset LastActiveAt, bool Current);

public sealed partial class AccountStore
{
    /// <summary>The account's live sessions: this one first, then by activity and the later sign-in.</summary>
    public async Task<Device[]> Sessions(Guid account, string current, CancellationToken token)
    {
        var rows = await db.AccountSessions.AsNoTracking()
            .Where(x => x.AccountId == account && x.EndedAt == null).ToListAsync(token);
        var now = clock.GetUtcNow();
        return [.. rows.Where(x => !Expired(x, now))
            .OrderByDescending(x => x.Id == current).ThenByDescending(x => x.LastActiveAt).ThenByDescending(x => x.SignedInAt)
            .Select(x => new Device(x.Device, Handheld(x.Device) ? "phone" : "computer", x.City, x.LastActiveAt, x.Id == current))];
    }

    /// <summary>L2-212 criterion 6: the signed-in devices as the export names them.</summary>
    public async Task<object[]> ExportedDevices(Guid account, CancellationToken token)
    {
        var rows = await db.AccountSessions.AsNoTracking()
            .Where(x => x.AccountId == account && x.EndedAt == null).ToListAsync(token);
        var now = clock.GetUtcNow();
        return [.. rows.Where(x => !Expired(x, now)).OrderByDescending(x => x.LastActiveAt).Select(x => new
        {
            name = x.Device, kind = Handheld(x.Device) ? "phone" : "computer", city = x.City,
            signedInAt = x.SignedInAt, lastActiveAt = x.LastActiveAt,
        })];
    }

    public const string SignedOutElsewhere = "signed out by another device";

    /// <summary>
    /// L2-204: every other live session of the account ends, with its push subscription, or none does.
    /// </summary>
    public Task<int> RevokeOthers(Guid account, string current, CancellationToken token) =>
        InTransaction(async ct =>
        {
            var now = clock.GetUtcNow();
            var others = (await db.AccountSessions.AsNoTracking()
                    .Where(x => x.AccountId == account && x.Id != current && x.EndedAt == null).ToListAsync(ct))
                .Where(x => !Expired(x, now)).Select(x => x.Id).ToArray();
            if (others.Length == 0) return 0;
            await db.PushSubscriptions.Where(x => others.Contains(x.SessionId)).ExecuteDeleteAsync(ct);
            return await db.AccountSessions.Where(x => others.Contains(x.Id) && x.EndedAt == null)
                .ExecuteUpdateAsync(set => set.SetProperty(x => x.EndedAt, now)
                    .SetProperty(x => x.EndReason, SignedOutElsewhere), ct);
        }, token);

    /// <summary>L2-205: this session was ended from another device, so its browser drops the cookie.</summary>
    public Task<bool> EndedElsewhere(string session, CancellationToken token) =>
        db.AccountSessions.AnyAsync(x => x.Id == session && x.EndReason == SignedOutElsewhere, token);

    private static bool Handheld(string device) => device.EndsWith(" on iPhone", StringComparison.Ordinal) ||
        device.EndsWith(" on iPad", StringComparison.Ordinal) || device.EndsWith(" on Android", StringComparison.Ordinal);
}
