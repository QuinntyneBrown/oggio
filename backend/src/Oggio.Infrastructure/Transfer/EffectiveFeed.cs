using System.Text.Json;
using Oggio.Domain;
using Oggio.Infrastructure.Discovery;
namespace Oggio.Infrastructure.Transfer;

/// <summary>
/// What a row holds for each occurrence: the imported copy where there is one, and the publisher's
/// otherwise. Each block keeps the observation time of its own facts.
/// </summary>
public static class EffectiveFeed
{
    /// <summary>Null when a stored snapshot or import cannot be read.</summary>
    public static ImportedBlock[]? Blocks(FeedRow row)
    {
        ImportedBlock[] imported;
        try { imported = row.Imported == null ? [] : JsonSerializer.Deserialize<ImportedBlock[]>(row.Imported)!; }
        catch (JsonException) { return null; }
        if (imported.Any(block => block?.Listings == null || block.Listings.Any(item => item == null))) return null;
        // A first failed fetch leaves this marker. It holds no listings.
        if (row.Data == "null") return imported;
        if (FeedStore.Decode(row) is not { } snapshot) return null;
        var replaced = imported.SelectMany(block => block.Listings).Select(Verification.Key).ToHashSet();
        var publisher = new ImportedBlock(snapshot.Source, snapshot.CheckedAt, snapshot.GeneratedAt,
            snapshot.Listings.Where(item => !replaced.Contains(Verification.Key(item))).Select(item => Evidence(snapshot, item)).ToArray());
        return [publisher, .. imported];
    }

    // A linked calendar's page attempt and audience expiry travel with the listing they describe.
    private static Listing Evidence(FeedSnapshot snapshot, Listing item)
    {
        if (snapshot.Details is not { } details || !Uri.TryCreate(item.Url, UriKind.Absolute, out var page)) return item;
        var key = details.Key(page);
        if (!details.Attempts.TryGetValue(key, out var attempted)) return item;
        return item with
        {
            DetailCheckedAt = item.DetailCheckedAt ?? (attempted < snapshot.CheckedAt ? attempted : snapshot.CheckedAt),
            AudienceUntil = item.AudienceUntil ?? details.Validators?.GetValueOrDefault(key)?.AudienceUntil
        };
    }
}
