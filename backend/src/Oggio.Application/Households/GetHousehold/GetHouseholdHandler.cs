using MediatR;
using Oggio.Domain;

namespace Oggio.Application.Households;

public sealed class GetHouseholdHandler(IHouseholds store, Catalog data) : IRequestHandler<GetHousehold, Journey>
{
    public async Task<Journey> Handle(GetHousehold request, CancellationToken token)
    {
        return Onboarding.SetupView(await store.Require(request.Id, token), data);
    }
}
