using MediatR;

namespace Oggio.Application.Areas;

public sealed record GetAreaEvents(string Area) : IRequest<EventFile?>;

public sealed class GetAreaEventsHandler(AreaEvents areas, IListings listings, IScores scores) : IRequestHandler<GetAreaEvents, EventFile?>
{
    public Task<EventFile?> Handle(GetAreaEvents request, CancellationToken token) =>
        areas.Find(request.Area, listings, scores, token);
}
