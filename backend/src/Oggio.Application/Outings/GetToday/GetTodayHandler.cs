using Mediator;
using Oggio.Domain;

namespace Oggio.Application.Outings;

public sealed class GetTodayHandler(IHouseholds homes, IListings listings, ITravel travel, TimeProvider clock, Catalog catalog) : IQueryHandler<GetToday, OutingDay>
{
    public async ValueTask<OutingDay> Handle(GetToday request, CancellationToken token)
    {
        var family = await homes.Require(request.Id, token);
        var events = await listings.Read(token);
        return Schedule.Build(family, events, travel, clock.GetUtcNow(), 1, catalog)[0];
    }
}
