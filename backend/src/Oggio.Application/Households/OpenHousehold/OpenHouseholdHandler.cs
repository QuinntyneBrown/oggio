using MediatR;
using Oggio.Domain;

namespace Oggio.Application.Households;

public sealed class OpenHouseholdHandler(IHouseholds store, Catalog data) : IRequestHandler<OpenHousehold, Session>
{
    public async Task<Session> Handle(OpenHousehold request, CancellationToken token)
    {
        if (request.Existing is not null)
            return new(Onboarding.SetupView(await store.Require(request.Existing, token), data), false);
        if (request.Spend?.Invoke() is { } wait) throw new RateLimitedException(wait);
        var family = new Household([]);
        await store.Save(request.Candidate, family, token);
        return new(Onboarding.SetupView(family, data), true);
    }
}
