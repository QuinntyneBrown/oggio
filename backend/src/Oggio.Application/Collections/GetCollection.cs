using MediatR;
using Oggio.Application.Events;

namespace Oggio.Application.Collections;

public sealed record GetCollection(string Slug) : IRequest<CollectionAnswer>;

public sealed class GetCollectionHandler(CollectionPages pages, ICollectionStore store, IListings listings, IEventPhotos photos, IScores scores,
    ICollectionMail mail, IEventTags tags)
    : IRequestHandler<GetCollection, CollectionAnswer>
{
    public Task<CollectionAnswer> Handle(GetCollection request, CancellationToken token) =>
        pages.Find(request.Slug, new(store, new(listings, photos, scores, tags), mail), token);
}
