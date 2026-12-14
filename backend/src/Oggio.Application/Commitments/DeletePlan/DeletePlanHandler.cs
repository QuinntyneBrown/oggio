using MediatR;
using Oggio.Domain;

namespace Oggio.Application.Commitments;

public sealed class DeletePlanHandler(IHouseholds store) : IRequestHandler<DeletePlan>
{
    public async Task Handle(DeletePlan request, CancellationToken token)
    {
        var family = await store.Require(request.Id, token);
        var plans = family.Plans.Where(x => x.Id != request.Key).ToArray();
        if (plans.Length == family.Plans.Length) throw new KeyNotFoundException();
        await store.Save(request.Id, family with { Plans = plans }, token);
    }
}
