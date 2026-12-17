using MediatR;
using Oggio.Application.Events;

namespace Oggio.Application.Recommendations;

public sealed record GetSimilarEvents(string ShortId, int Limit) : IRequest<byte[]?>;

public sealed class GetSimilarEventsHandler(SimilarEvents similar, IListings listings, IEventDetailStore details, IScores scores) : IRequestHandler<GetSimilarEvents, byte[]?>
{
    public Task<byte[]?> Handle(GetSimilarEvents request, CancellationToken token) =>
        similar.Find(request.ShortId, request.Limit, new(listings, details, scores), token);
}
