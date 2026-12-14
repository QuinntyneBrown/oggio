using MediatR;
using Oggio.Domain;

namespace Oggio.Application.Outings;

public sealed class GetForecastHandler(IHouseholds homes, IListings listings, ITravel travel, TimeProvider clock, Catalog catalog) : IRequestHandler<GetForecast, OutingDay[]>
{
    public async Task<OutingDay[]> Handle(GetForecast request, CancellationToken token)
    {
        if (request.Days is not (7 or 30)) throw new ArgumentException("Choose 7 or 30 days.");
        var family = await homes.Require(request.Id, token);
        var events = await listings.Read(token);
        return Schedule.Build(family, events, travel, clock.GetUtcNow(), request.Days, catalog,
            awaitingCalendars: listings.AwaitingCalendars, merged: listings.IsMerged);
    }
}
