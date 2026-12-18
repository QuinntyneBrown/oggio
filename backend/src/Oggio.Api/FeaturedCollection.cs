using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Oggio.Infrastructure;

namespace Oggio.Api;

/// <summary>L2-384 criterion 2 and 8: the collection the team chose to lead the Collections page, kept as an admin document.</summary>
public static class FeaturedCollection
{
    private const string Document = "collections-featured";
    private sealed record Saved(string? Slug, string[]? Order = null);

    private static async Task<Saved?> Load(FamilyDb db, CancellationToken token)
    {
        var saved = await db.AdminDocuments.AsNoTracking().SingleOrDefaultAsync(x => x.Id == Document, token);
        return saved is null ? null : JsonSerializer.Deserialize<Saved>(saved.Data);
    }

    public static async Task<string?> Slug(FamilyDb db, CancellationToken token) => (await Load(db, token))?.Slug;

    /// <summary>L2-384 criterion 8: the order the team gave the others after the lead. A collection not named follows, newest first.</summary>
    public static async Task<string[]> Order(FamilyDb db, CancellationToken token) => (await Load(db, token))?.Order ?? [];

    /// <summary>Saves the lead, and the order when one is given; with none given the order already saved stays.</summary>
    public static async Task Save(FamilyDb db, string? slug, CancellationToken token, string[]? order = null)
    {
        order ??= await Order(db, token);
        var data = JsonSerializer.Serialize(new Saved(slug, order));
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
