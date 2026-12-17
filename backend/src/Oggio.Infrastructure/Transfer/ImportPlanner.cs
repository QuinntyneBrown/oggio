using System.Data.Common;
using System.Security.Cryptography;
using System.Text;
using Oggio.Domain;
using Oggio.Infrastructure.Discovery;
namespace Oggio.Infrastructure.Transfer;

public sealed class ImportCounts
{
    public long Added, Updated, Unchanged, Older, Conflicts, Rejected;
}

/// <summary>One input listing that will not be applied, and why.</summary>
public sealed record ImportNote(string Source, string Path, string Reason, string? Event);

/// <summary>A compared row and the state it must still have when the import commits.</summary>
public sealed record ComparedSource(string Url, string Id, Guid? Revision, string? FormerId, Guid? FormerRevision,
    bool Changed, long Added, long Updated);

public sealed record ImportPlan(ImportCounts Counts, IReadOnlyList<ComparedSource> Sources, string Directory,
    IReadOnlyList<ImportNote> Notes)
{
    public bool CanApply => Counts.Conflicts == 0;
}

/// <summary>Compares staged input with one destination, inside one consistent read. It never writes there.</summary>
public static class ImportPlanner
{
    private const int Noted = 100;

    private sealed record Stored(DateTimeOffset CheckedAt, DateTimeOffset? GeneratedAt, Listing Item);

    /// <summary>Changes whenever any source's approval or grant changes.</summary>
    public static string Fingerprint(IEnumerable<DirectorySource> directory) => Convert.ToHexString(SHA256.HashData(
        Encoding.UTF8.GetBytes(string.Join('\n', directory.OrderBy(s => s.Id, StringComparer.Ordinal).Select(s => $"{s.Id} {s.Revision:N}")))));

    public static ImportPlan Compare(StagedFile input, DbConnection connection, bool production, CancellationToken cancel)
    {
        using var transaction = TransferReader.Snapshot(connection, production);
        var directory = TransferReader.Directory(connection, transaction, production);
        var current = directory.ToDictionary(s => s.Url, StringComparer.Ordinal);
        var former = directory.Where(s => s.FormerUrl != null).ToDictionary(s => s.FormerUrl!, StringComparer.Ordinal);
        var counts = new ImportCounts();
        var notes = new List<ImportNote>();
        var compared = new List<ComparedSource>();
        void Note(string source, string path, string reason, string? occurrence = null)
        {
            if (notes.Count < Noted) notes.Add(new(source, path, reason, occurrence));
        }

        // A file may name a source by its current or former address.
        var groups = input.Sources().GroupBy(url => current.GetValueOrDefault(url) ?? former.GetValueOrDefault(url));
        foreach (var group in groups)
        {
            cancel.ThrowIfCancellationRequested();
            var source = group.Key;
            var refusal = source == null ? "unknown_source" : !source.Active ? "disabled_source" : !source.Approved ? "unapproved_source"
                : production && source.Format.StartsWith("local-", StringComparison.Ordinal) && !source.Published ? "publication_not_granted" : null;
            if (refusal != null)
            {
                // Without a directory entry the unknown addresses group together.
                foreach (var url in group)
                    foreach (var listing in input.Listings([url]))
                    {
                        counts.Rejected++;
                        Note(url, listing.Path, refusal);
                    }
                continue;
            }
            compared.Add(Source(input, connection, transaction, production, source!, group, counts, Note));
        }
        return new(counts, compared, Fingerprint(directory), notes);
    }

    private static ComparedSource Source(StagedFile input, DbConnection connection, DbTransaction transaction, bool production,
        DirectorySource source, IEnumerable<string> addresses, ImportCounts counts, Action<string, string, string, string?> note)
    {
        var id = FeedStore.Id(source.Url);
        var formerId = source.FormerUrl == null ? null : FeedStore.Id(source.FormerUrl);
        var row = TransferReader.Row(connection, transaction, production, id);
        var old = formerId == null ? null : TransferReader.Row(connection, transaction, production, formerId);
        var (publisher, imported) = Effective(row, old);

        // The newest imported copy of an occurrence shadows its publisher copy.
        var stored = new Dictionary<(string, DateTimeOffset, string), Stored>();
        if (publisher != null)
            foreach (var item in publisher.Listings)
                stored[Verification.Key(item)] = new(publisher.CheckedAt, publisher.GeneratedAt, item);
        var kept = new Dictionary<(string, DateTimeOffset, string), Stored>();
        foreach (var block in imported.OrderBy(b => b.CheckedAt))
            foreach (var item in block.Listings)
                stored[Verification.Key(item)] = kept[Verification.Key(item)] = new(block.CheckedAt, block.GeneratedAt, item);

        long added = 0, updated = 0;
        foreach (var group in input.Listings(addresses).GroupBy(x => Verification.Key(x.Item)))
        {
            var existing = stored.GetValueOrDefault(group.Key);
            // The destination owns its public address. Carry it into the comparison,
            // accepted details and the imported copy that shadows the publisher.
            var copies = group.Select(x => x with
                { Item = x.Item with { OriginalOccurrence = existing?.Item.OriginalOccurrence } })
                .Select(x => (Copy: x, Facts: ListingFacts.Of(x.Item, x.GeneratedAt))).ToList();
            var existingFacts = existing == null ? null : ListingFacts.Of(existing.Item, existing.GeneratedAt);
            var newest = copies.Max(x => x.Copy.CheckedAt);
            if (existing?.CheckedAt > newest) newest = existing.CheckedAt;
            var tied = copies.Where(x => x.Copy.CheckedAt == newest).ToList();
            var storedIsNewest = existing?.CheckedAt == newest;
            var winners = tied.Select(x => x.Facts).Concat(storedIsNewest ? [existingFacts!] : []).Distinct().ToList();

            if (winners.Count > 1)
            {
                // Equally recent facts that disagree have no winner. Older copies cannot settle it.
                var reason = storedIsNewest && tied.Any(x => x.Facts != existingFacts) ? "conflict with the stored copy" : "conflict";
                foreach (var (copy, _) in tied)
                {
                    counts.Conflicts++;
                    note(source.Url, copy.Path, reason, Verification.EventId(copy.Item));
                }
                counts.Older += copies.Count - tied.Count;
                continue;
            }
            var winner = winners[0];
            // The earliest position in the file stands for equal winners.
            var change = winner == existingFacts ? default : tied.FirstOrDefault().Copy;
            foreach (var (copy, facts) in copies)
            {
                if (copy == change) continue;
                if (facts == winner) counts.Unchanged++;
                else counts.Older++;
            }
            foreach (var copy in tied) input.AcceptDetails(copy.Copy);
            if (change == null) continue;
            if (existing == null) { added++; counts.Added++; }
            else { updated++; counts.Updated++; }
            kept[group.Key] = new(change.CheckedAt, change.GeneratedAt, change.Item);
        }

        var changed = added + updated > 0;
        if (changed)
            input.Plan(source.Url, kept.Values.GroupBy(x => (x.CheckedAt, x.GeneratedAt)).OrderBy(g => g.Key.CheckedAt)
                .Select(g => new ImportedBlock(source.Url, g.Key.CheckedAt, g.Key.GeneratedAt, g.Select(x => x.Item).ToArray())).ToArray());
        return new(source.Url, id, row?.Revision, formerId, old?.Revision, changed, added, updated);
    }

    // The current publisher snapshot when there is one, otherwise the former address's, and both addresses' imports.
    private static (ImportedBlock? Publisher, ImportedBlock[] Imported) Effective(FeedRow? row, FeedRow? former)
    {
        ImportedBlock? publisher = null;
        var imported = new List<ImportedBlock>();
        foreach (var candidate in new[] { row, former })
        {
            if (candidate == null) continue;
            imported.AddRange(EffectiveFeed.Imported(candidate) ?? throw new InvalidDataException("A stored import is unreadable."));
            if (candidate.Data != "null")
                publisher ??= EffectiveFeed.Publisher(candidate) ?? throw new InvalidDataException("A stored snapshot is unreadable.");
        }
        return (publisher, [.. imported]);
    }
}
