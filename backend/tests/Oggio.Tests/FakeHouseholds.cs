using Oggio.Domain;
using Oggio.Application;
namespace Oggio.Tests;

public class FakeHouseholds : IHouseholds
{
    public Dictionary<string, Household> Families { get; } = [];
    public Task<Household?> Find(string id, CancellationToken token) => Task.FromResult(Families.GetValueOrDefault(id));
    public Task Save(string id, Household household, CancellationToken token) { Families[id] = household; return Task.CompletedTask; }
    public Task<bool> Delete(string id, CancellationToken token) => Task.FromResult(Families.Remove(id));
}
