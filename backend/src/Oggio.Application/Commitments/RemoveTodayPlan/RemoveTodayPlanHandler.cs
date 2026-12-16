using MediatR;

namespace Oggio.Application.Commitments;

public sealed class RemoveTodayPlanHandler(IHouseholds store) : IRequestHandler<RemoveTodayPlan>
{
    // Removing twice succeeds. An ID from another household matches nothing here and reveals nothing.
    public async Task Handle(RemoveTodayPlan request, CancellationToken token)
    {
        var family = await store.Require(request.Id, token);
        var kept = family.TodayPlans.Where(plan => plan.Id != request.Key).ToArray();
        if (kept.Length != family.TodayPlans.Length)
            await store.Save(request.Id, family with { TodayPlans = kept }, token);
    }
}
