using Microsoft.EntityFrameworkCore;
using System.Text.Json;
using Oggio.Application;
using Oggio.Domain;
namespace Oggio.Infrastructure;

public sealed class Households(FamilyDb db) : IHouseholds
{
    public async Task<Household?> Find(string id, CancellationToken token)
    {
        var row = await db.Families.FindAsync([id], token);
        return row == null ? null : JsonSerializer.Deserialize<Household>(row.Data);
    }

    public async Task Save(string id, Household household, CancellationToken token)
    {
        var data = JsonSerializer.Serialize(household);
        var row = db.Families.Local.FindEntry(id)?.Entity;
        if (row == null) db.Add(new FamilyRow { Id = id, Data = data, Version = Guid.NewGuid() });
        else { row.Data = data; row.Version = Guid.NewGuid(); }
        await db.SaveChangesAsync(token);
    }

    public async Task Save(string id, Household household, IReadOnlyDictionary<string, string> moved, CancellationToken token)
    {
        var contacts = await db.ShareContacts.Where(x => x.Member != null &&
            db.Accounts.Any(a => a.Id == x.AccountId && a.HouseholdId == id)).ToListAsync(token);
        foreach (var contact in contacts)
        {
            var place = moved.GetValueOrDefault(contact.Member!);
            if (place == contact.Member) continue;
            db.ShareContacts.Remove(contact);
            // A new row, because two people may have changed places. A page opened before the change then
            // names a contact that is gone, and can't reach the wrong person.
            if (place != null)
                db.ShareContacts.Add(new ShareContactRow
                    { Id = Guid.NewGuid(), AccountId = contact.AccountId, Member = place, Email = contact.Email });
        }
        // One SaveChanges, so the household and the addresses change together or not at all.
        await Save(id, household, token);
    }

    public async Task<bool> Delete(string id, CancellationToken token) =>
        await db.Families.Where(x => x.Id == id).ExecuteDeleteAsync(token) == 1;

    public async Task<int> ExpirePlans(DateTimeOffset now, CancellationToken token)
    {
        var count = 0;
        string? cursor = null;
        while (true)
        {
            var batch = await db.Families.AsNoTracking()
                .Where(row => (cursor == null || string.Compare(row.Id, cursor) > 0) &&
                    (row.Data.Contains("\"TodayPlans\":[{") || row.Data.Contains("\"RemovedTodayPlans\":") ||
                     row.Data.Contains("\"SitterBookings\":[{")))
                .OrderBy(row => row.Id).Take(100).ToListAsync(token);
            if (batch.Count == 0) return count;
            foreach (var row in batch)
            {
                var family = JsonSerializer.Deserialize<Household>(row.Data);
                if (family == null) continue;
                var zone = TimeZoneInfo.FindSystemTimeZoneById(family.Home?.Zone ?? "UTC");
                var date = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(now, zone).DateTime);
                var plans = family.TodayPlansOn(date);
                var removed = family.RemovedTodayPlans?.Where(x => x.Value == date).ToDictionary();
                var bookings = family.ActiveBookings(date);
                if (plans.Length == family.TodayPlans.Length && removed?.Count == family.RemovedTodayPlans?.Count &&
                    bookings.Length == family.SitterBookings.Length) continue;
                var data = JsonSerializer.Serialize(family with
                {
                    TodayPlans = plans, RemovedTodayPlans = removed?.Count > 0 ? removed : null, SitterBookings = bookings
                });
                var version = Guid.NewGuid();
                // A concurrent household edit wins. A later sweep will retry it.
                count += await db.Families.Where(x => x.Id == row.Id && x.Version == row.Version)
                    .ExecuteUpdateAsync(set => set.SetProperty(x => x.Data, data).SetProperty(x => x.Version, version), token);
            }
            cursor = batch[^1].Id;
        }
    }
}
