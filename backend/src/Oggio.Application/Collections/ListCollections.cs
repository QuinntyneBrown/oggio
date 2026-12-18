using MediatR;
using Oggio.Application.Events;

namespace Oggio.Application.Collections;

public sealed record ListCollections : IRequest<CollectionTile[]>;

public sealed class ListCollectionsHandler(CollectionPages pages, ICollectionStore store, IListings listings, IEventPhotos photos, IScores scores,
    ICollectionMail mail, IEventTags tags)
    : IRequestHandler<ListCollections, CollectionTile[]>
{
    public Task<CollectionTile[]> Handle(ListCollections request, CancellationToken token) =>
        pages.Listing(new(store, new(listings, photos, scores, tags), mail), token);
}
