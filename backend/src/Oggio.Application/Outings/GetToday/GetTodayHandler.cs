using MediatR;
using Oggio.Domain;

namespace Oggio.Application.Outings;

public sealed class GetTodayHandler(IHouseholds homes, IListings listings, ITravel travel, TimeProvider clock, Catalog catalog) : IRequestHandler<GetToday, OutingDay>
{
    public async Task<OutingDay> Handle(GetToday request, CancellationToken token)
    {
        var family = await homes.Require(request.Id, token);
        var events = await listings.Read(token);
        return Schedule.Build(family, events, travel, clock.GetUtcNow(), 1, catalog,
            awaitingCalendars: listings.AwaitingCalendars, merged: listings.IsMerged)[0];
    }
}
