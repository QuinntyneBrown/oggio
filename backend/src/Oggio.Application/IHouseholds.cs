using Oggio.Domain;
namespace Oggio.Application;

public interface IHouseholds
{
    Task<Household?> Find(string id, CancellationToken token);
    async Task<Household> Require(string id, CancellationToken token) => await Find(id, token) ?? throw new UnauthorizedAccessException();
    Task Save(string id, Household household, CancellationToken token);
    /// <summary>
    /// Saves an edit to who is at home. <paramref name="moved"/> maps the place each person had to the one
    /// they have now, so what is kept about someone follows them or goes with them (L2-286).
    /// </summary>
    Task Save(string id, Household household, IReadOnlyDictionary<string, string> moved, CancellationToken token) =>
        Save(id, household, token);
    Task<bool> Delete(string id, CancellationToken token);
}
