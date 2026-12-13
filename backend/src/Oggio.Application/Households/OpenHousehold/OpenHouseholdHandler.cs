using Mediator;
using Oggio.Domain;

namespace Oggio.Application.Households;

public sealed class OpenHouseholdHandler(IHouseholds store, Catalog data) : ICommandHandler<OpenHousehold, Session>
{
    public async ValueTask<Session> Handle(OpenHousehold request, CancellationToken token)
    {
        if (request.Existing is not null && await store.Find(request.Existing, token) is { } found)
            return new(Onboarding.View(found, data), false);
        var family = new Household([]);
        await store.Save(request.Candidate, family, token);
        return new(Onboarding.View(family, data), true);
    }
}
