using MediatR;
using Oggio.Domain;

namespace Oggio.Application.Commitments;

public sealed class GetPlansHandler(IHouseholds store) : IRequestHandler<GetPlans, Commitment[]>
{
    public async Task<Commitment[]> Handle(GetPlans request, CancellationToken token)
    {
        return (await store.Require(request.Id, token)).Plans;
    }
}
