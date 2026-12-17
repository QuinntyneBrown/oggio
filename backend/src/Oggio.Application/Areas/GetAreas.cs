using MediatR;

namespace Oggio.Application.Areas;

public sealed record GetAreas : IRequest<EventFile>;

public sealed class GetAreasHandler(AreaEvents areas, IListings listings) : IRequestHandler<GetAreas, EventFile>
{
    public Task<EventFile> Handle(GetAreas request, CancellationToken token) => areas.Areas(listings, token);
}
