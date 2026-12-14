using Mediator;
using Oggio.Domain;

namespace Oggio.Application.Households;

public sealed class SaveStepHandler(IHouseholds store, Catalog data) : ICommandHandler<SaveStep, Journey>
{
    public async ValueTask<Journey> Handle(SaveStep request, CancellationToken token)
    {
        var current = await store.Require(request.Id, token);
        var changed = Onboarding.Save(current, request.Key, request.Values, data, request.ReturnToHousehold);
        await store.Save(request.Id, changed, token);
        return Onboarding.View(changed, data);
    }
}
