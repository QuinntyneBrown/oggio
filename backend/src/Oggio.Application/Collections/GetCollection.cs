using MediatR;
using Oggio.Application.Events;

namespace Oggio.Application.Collections;

public sealed record GetCollection(string Slug) : IRequest<CollectionAnswer>;

public sealed class GetCollectionHandler(CollectionPages pages, ICollectionStore store, IListings listings, IEventPhotos photos)
    : IRequestHandler<GetCollection, CollectionAnswer>
{
    public Task<CollectionAnswer> Handle(GetCollection request, CancellationToken token) =>
        pages.Find(request.Slug, new(store, listings, photos), token);
}
