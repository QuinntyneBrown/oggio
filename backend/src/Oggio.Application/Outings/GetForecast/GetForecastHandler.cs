using MediatR;
using Oggio.Domain;

namespace Oggio.Application.Outings;

public sealed class GetForecastHandler(IHouseholds homes, IListings listings, ITravel travel, TimeProvider clock, Catalog catalog,
    IScores scores) : IRequestHandler<GetForecast, OutingDay[]>
{
    public async Task<OutingDay[]> Handle(GetForecast request, CancellationToken token)
    {
        if (request.Days is not (7 or 30)) throw new ArgumentException("Choose 7 or 30 days.");
        // Ahead and its search look past today's one-off plans (L2-241).
        var family = await homes.Require(request.Id, token) with { TodayPlans = [] };
        var events = await listings.Read(token);
        return Schedule.Build(family, events, travel, clock.GetUtcNow(), request.Days, catalog,
            awaitingCalendars: listings.AwaitingCalendars, merged: listings.IsMerged,
            mixed: await scores.Mixed(events, token));
    }
}
