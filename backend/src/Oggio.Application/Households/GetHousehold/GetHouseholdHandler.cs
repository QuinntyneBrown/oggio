using Mediator;
using Oggio.Domain;

namespace Oggio.Application.Households;

public sealed class GetHouseholdHandler(IHouseholds store) : IQueryHandler<GetHousehold, Journey>
{
    public async ValueTask<Journey> Handle(GetHousehold request, CancellationToken token)
    {
        return Onboarding.View(await store.Require(request.Id, token));
    }
}
