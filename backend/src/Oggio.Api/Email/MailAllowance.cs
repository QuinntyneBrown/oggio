using Microsoft.EntityFrameworkCore;
using Oggio.Infrastructure;

namespace Oggio.Api.Email;

/// <summary>L2-194, L2-222: rolling one-minute budgets shared across workers and restarts.</summary>
public sealed class MailAllowance(FamilyDb db, TimeProvider clock)
{
    public Task<bool> TryTake(CancellationToken token = default) => Reserve(100, token);

    // Exports and shares can only use the first 20 slots. Picks use the other 80 first.
    public Task<bool> TryTakeForExport(CancellationToken token = default) => Reserve(20, token);

    /// <summary>
    /// Collection updates share those 20 but leave five of them, so a long list never holds up an export, a share or a
    /// confirmation. 1,200 emails take 80 minutes (L2-337 criterion 5).
    /// </summary>
    public Task<bool> TryTakeForUpdate(CancellationToken token = default) => Reserve(15, token);

    private async Task<bool> Reserve(int limit, CancellationToken token)
    {
        while (true)
        {
            var now = clock.GetUtcNow().UtcTicks;
            var cutoff = now - TimeSpan.TicksPerMinute;
            var available = db.MailSlots.Where(x => x.Id <= limit && x.UsedAtTicks <= cutoff);
            var id = await available.OrderByDescending(x => x.Id).Select(x => (int?)x.Id).FirstOrDefaultAsync(token);
            if (id is null) return false;
            // The same predicate guards the write. If another worker got there
            // first, look again. No transaction stays open while sending mail.
            if (await available.Where(x => x.Id == id)
                .ExecuteUpdateAsync(set => set.SetProperty(x => x.UsedAtTicks, now), token) == 1) return true;
        }
    }
}
