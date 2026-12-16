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

    private static bool Handheld(string device) => device.EndsWith(" on iPhone", StringComparison.Ordinal) ||
        device.EndsWith(" on iPad", StringComparison.Ordinal) || device.EndsWith(" on Android", StringComparison.Ordinal);
}
