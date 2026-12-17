using MediatR;
using Oggio.Domain;

namespace Oggio.Application.Outings;

public sealed class GetTodayHandler(IHouseholds homes, IListings listings, ITravel travel, TimeProvider clock, Catalog catalog,
    IScores scores) : IRequestHandler<GetToday, OutingDay>
{
    public async Task<OutingDay> Handle(GetToday request, CancellationToken token)
    {
        var family = await homes.Require(request.Id, token);
        if (request.IgnoringTodayPlans) family = family with { TodayPlans = [] };
        var events = await listings.Read(token);
        var now = clock.GetUtcNow();
        var mixed = await scores.Mixed(events, token);
        OutingDay Build(Household household) => Schedule.Build(household, events, travel, now, 1, catalog,
            awaitingCalendars: listings.AwaitingCalendars, merged: listings.IsMerged, mixed: mixed)[0];
        var today = Build(family);
        if (FilmCatalogue.Interested(family))
        {
            // A connected feed owns publication even when paused, empty or stale.
            var catalogue = await listings.Films(token);
            var films = catalogue?.For(family, today.Date, now) ?? ReviewedFilms.For(family, today.Date);
            today = today with { Films = films, FilmSearch = catalogue?.Settings.Search ?? (films.Length > 0) };
        }
        // Only blame a full schedule when a recommendation would otherwise have survived.
        if (today.Picks.Length != 0 || today.CheckedCount == 0 || family.TodayPlansOn(today.Date).Length == 0) return today;
        return today with { PlansFilledDay = Build(family with { TodayPlans = [] }).Picks.Length != 0 };
    }
}
