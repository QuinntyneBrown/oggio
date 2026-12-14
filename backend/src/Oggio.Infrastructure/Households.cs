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

    public async Task<bool> Delete(string id, CancellationToken token) =>
        await db.Families.Where(x => x.Id == id).ExecuteDeleteAsync(token) == 1;
}
