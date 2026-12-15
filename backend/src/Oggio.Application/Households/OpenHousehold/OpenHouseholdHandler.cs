using MediatR;
using Oggio.Domain;

namespace Oggio.Application.Households;

public sealed class OpenHouseholdHandler(IHouseholds store, Catalog data) : IRequestHandler<OpenHousehold, Session>
{
    public async Task<Session> Handle(OpenHousehold request, CancellationToken token)
    {
        if (request.Existing is not null && await store.Find(request.Existing, token) is { } found)
            return new(Onboarding.View(found, data), false);
        if (request.Spend?.Invoke() is { } wait) throw new RateLimitedException(wait);
        var family = new Household([]);
        await store.Save(request.Candidate, family, token);
        return new(Onboarding.View(family, data), true);
    }
}
