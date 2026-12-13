using Mediator;
using Oggio.Domain;

namespace Oggio.Application.Commitments;

public sealed class GetPlansHandler(IHouseholds store) : IQueryHandler<GetPlans, Commitment[]>
{
    public async ValueTask<Commitment[]> Handle(GetPlans request, CancellationToken token)
    {
        return (await store.Require(request.Id, token)).Plans;
    }
}
