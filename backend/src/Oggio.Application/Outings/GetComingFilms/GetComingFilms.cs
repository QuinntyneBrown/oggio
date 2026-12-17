using MediatR;
using Oggio.Domain;

namespace Oggio.Application.Outings;

public sealed record GetComingFilms(string Id) : IRequest<ComingFilms>;

public sealed record ComingFilms(Film[] Films);

/// <summary>
/// L2-317: the visitor asked for films by opening the page, so a Films interest is not needed. Ages still apply.
/// </summary>
public sealed class GetComingFilmsHandler(IHouseholds homes, IListings listings, TimeProvider clock)
    : IRequestHandler<GetComingFilms, ComingFilms>
{
    public async Task<ComingFilms> Handle(GetComingFilms request, CancellationToken token)
    {
        var family = await homes.Require(request.Id, token);
        var now = clock.GetUtcNow();
        var zone = TimeZoneInfo.FindSystemTimeZoneById(family.ReadyHome().Zone);
        var day = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(now, zone).DateTime);
        // A connected feed owns publication even when paused, empty or stale, as on Today.
        return new((await listings.Films(token))?.Ahead(family, day, now) ?? ReviewedFilms.Ahead(family, day));
    }
}
