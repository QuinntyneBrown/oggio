using MediatR;
using Oggio.Domain;

namespace Oggio.Application.Commitments;

public sealed class GetTodayPlansHandler(IHouseholds store, TimeProvider clock) : IRequestHandler<GetTodayPlans, TodayPlan[]>
{
    // Today is the household's own date, so yesterday's plans are gone at its midnight.
    public async Task<TodayPlan[]> Handle(GetTodayPlans request, CancellationToken token)
    {
        var family = await store.Require(request.Id, token);
        if (family.Home is not { } home) return [];
        var zone = TimeZoneInfo.FindSystemTimeZoneById(home.Zone);
        var date = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(clock.GetUtcNow(), zone).DateTime);
        return [.. family.TodayPlansOn(date).OrderBy(plan => plan.Start)];
    }
}
