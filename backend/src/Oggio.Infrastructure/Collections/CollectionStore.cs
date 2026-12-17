using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Oggio.Application.Collections;

namespace Oggio.Infrastructure.Collections;

/// <summary>Every collection, in one admin document. The document appears with the first save.</summary>
public sealed class CollectionStore(FamilyDb db) : ICollectionStore
{
    public const string Id = "collections";

    public async Task<Guid?> Revision(CancellationToken token) =>
        await db.AdminDocuments.AsNoTracking().Where(doc => doc.Id == Id).Select(doc => (Guid?)doc.Version).SingleOrDefaultAsync(token);

    public async Task<CollectionBook> Read(CancellationToken token) =>
        JsonSerializer.Deserialize<CollectionBook>((await db.AdminDocuments.AsNoTracking().SingleAsync(doc => doc.Id == Id, token)).Data)!;

    public Task<byte[]?> Photo(Guid id, CancellationToken token) =>
        db.AdminPhotos.AsNoTracking().Where(photo => photo.Id == id).Select(photo => photo.Bytes).SingleOrDefaultAsync(token);
}
