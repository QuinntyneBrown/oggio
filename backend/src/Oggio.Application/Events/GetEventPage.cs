using MediatR;

namespace Oggio.Application.Events;

public sealed record GetEventPage(string ShortId) : IRequest<EventPageFile?>;

public sealed class GetEventPageHandler(EventPages pages, IListings listings, IEventDetailStore details, IScores scores, IEventPhotos photos) : IRequestHandler<GetEventPage, EventPageFile?>
{
    public Task<EventPageFile?> Handle(GetEventPage request, CancellationToken token) => pages.Find(request.ShortId, new(listings, details, scores, photos), token);
}
