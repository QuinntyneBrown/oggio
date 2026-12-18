using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Oggio.Infrastructure;

namespace Oggio.Api;

/// <summary>L2-384 criterion 2 and 8: the collection the team chose to lead the Collections page, kept as an admin document.</summary>
public static class FeaturedCollection
{
    private const string Document = "collections-featured";
    private sealed record Saved(string? Slug);

    public static async Task<string?> Slug(FamilyDb db, CancellationToken token)
    {
        var saved = await db.AdminDocuments.AsNoTracking().SingleOrDefaultAsync(x => x.Id == Document, token);
        return saved is null ? null : JsonSerializer.Deserialize<Saved>(saved.Data)?.Slug;
    }

    public static async Task Save(FamilyDb db, string? slug, CancellationToken token)
    {
        var data = JsonSerializer.Serialize(new Saved(slug));
        var saved = await db.AdminDocuments.SingleOrDefaultAsync(x => x.Id == Document, token);
        if (saved is null) db.AdminDocuments.Add(new() { Id = Document, Data = data, Version = Guid.NewGuid() });
        else
        {
            saved.Data = data;
            saved.Version = Guid.NewGuid();
        }
        await db.SaveChangesAsync(token);
    }
}
