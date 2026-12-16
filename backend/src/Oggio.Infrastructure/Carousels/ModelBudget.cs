using System.Globalization;
using Oggio.Application.Carousels;
using Oggio.Infrastructure.Scores;

namespace Oggio.Infrastructure.Carousels;

// Carousel calls count against the month's scoring allowance and stop when it is reached (L2-149 criterion 6).
public sealed class ModelBudget(ScoreStore store, TimeProvider clock, ScoreBudget? budget = null) : IModelBudget
{
    private string Month => clock.GetUtcNow().ToString("yyyy-MM", CultureInfo.InvariantCulture);

    public async Task<bool> Spent(CancellationToken token) =>
        budget != null && await store.Calls(Month, token) >= budget.MonthlyCalls;

    public Task Record(int calls, CancellationToken token) => store.AddCalls(Month, calls, token);
}
