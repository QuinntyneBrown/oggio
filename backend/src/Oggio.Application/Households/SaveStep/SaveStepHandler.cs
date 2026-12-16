using MediatR;
using Oggio.Domain;

namespace Oggio.Application.Households;

public sealed class SaveStepHandler(IHouseholds store, Catalog data) : IRequestHandler<SaveStep, Journey>
{
    public async Task<Journey> Handle(SaveStep request, CancellationToken token)
    {
        var current = await store.Require(request.Id, token);
        var changed = Onboarding.Save(current, request.Key, request.Values, data, request.ReturnToHousehold);
        await store.Save(request.Id, changed, token);
        return request.Key is "about" or "location" ? Onboarding.SetupView(changed, data) : Onboarding.View(changed, data);
    }
}
