using Oggio.Domain;
namespace Oggio.Application;

public interface IHouseholds
{
    Task<Household?> Find(string id, CancellationToken token);
    async Task<Household> Require(string id, CancellationToken token) => await Find(id, token) ?? throw new UnauthorizedAccessException();
    Task Save(string id, Household household, CancellationToken token);
    Task<bool> Delete(string id, CancellationToken token);
}
