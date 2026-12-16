using MediatR;

namespace Oggio.Application.Commitments;

public sealed class RemoveTodayPlanHandler(IHouseholds store, TimeProvider clock) : IRequestHandler<RemoveTodayPlan>
{
    // Only an ID already removed from this household today qualifies as a repeat.
    public async Task Handle(RemoveTodayPlan request, CancellationToken token)
    {
        var family = await store.Require(request.Id, token);
        var zone = TimeZoneInfo.FindSystemTimeZoneById(family.ReadyHome().Zone);
        var date = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(clock.GetUtcNow(), zone).DateTime);
        var removed = family.RemovedTodayPlans?.Where(x => x.Value == date).ToDictionary() ?? [];
        if (removed.ContainsKey(request.Key)) return;
        var plans = family.TodayPlansOn(date);
        if (!plans.Any(plan => plan.Id == request.Key)) throw new KeyNotFoundException();
        removed[request.Key] = date;
        await store.Save(request.Id, family with
        {
            TodayPlans = [.. plans.Where(plan => plan.Id != request.Key)],
            RemovedTodayPlans = removed
        }, token);
    }
}
