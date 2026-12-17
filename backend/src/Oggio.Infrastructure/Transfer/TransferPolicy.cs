using Microsoft.EntityFrameworkCore;
using Oggio.Application.Discovery;
using Oggio.Infrastructure.Discovery;
namespace Oggio.Infrastructure.Transfer;

/// <summary>
/// Projects this environment's approved calendars into the table transfers read. Built-in current and
/// former addresses take precedence over managed calendars, as they do in the catalogue.
/// A release runs this only when an input listed in tools/release.mjs changes.
/// </summary>
public static class TransferPolicy
{
    /// <summary>Migrates a local database and records the calendars it approves.</summary>
    public static async Task InitializeLocal(FamilyDb db, CancellationToken token)
    {
        await db.Database.MigrateAsync(token);
        await Sync(db, Registry.Load(includeLocal: true), [], token);
    }

    /// <summary>Records the whole directory. The release and local initialization run this.</summary>
    public static async Task Sync(FamilyDb db, Registry registry, IReadOnlyCollection<string> grants, CancellationToken token)
    {
        var rows = await db.TransferSources.ToDictionaryAsync(r => r.Id, token);
        var managed = await ManagedSources.Read(db, token);
        var wanted = registry.Sources.Select(source => new TransferSourceRow
        {
            Id = FeedStore.Id(source.Url.AbsoluteUri), Url = source.Url.AbsoluteUri, FormerUrl = source.Formerly?.AbsoluteUri,
            Format = source.Format, Active = true, Approved = source.Approved,
            Published = grants.Contains(source.Url.AbsoluteUri)
        }).ToList();
        wanted.AddRange(Managed(managed, wanted));
        wanted.Add(new()
        {
            Id = Domain.Verification.AdminSource, Url = Domain.Verification.AdminSource, Format = "admin",
            Active = true, Approved = true
        });
        foreach (var row in wanted) Put(db, rows, row);
        foreach (var gone in rows.Values.Where(r => wanted.All(w => w.Id != r.Id)).Where(r => r.Active || r.Published))
        {
            gone.Active = gone.Published = false;
            gone.Revision = Guid.NewGuid();
        }
        await db.SaveChangesAsync(token);
    }

    /// <summary>Tracks a managed calendar change, so the caller saves it with the calendar.</summary>
    public static async Task Stage(FamilyDb db, SourceRevision[] revisions, CancellationToken token)
    {
        var rows = await db.TransferSources.ToDictionaryAsync(r => r.Id, token);
        var managed = Managed(revisions.DistinctBy(r => r.Id), rows.Values.Where(r => !r.Managed)).ToArray();
        foreach (var row in managed) Put(db, rows, row);
        // A calendar whose address changed leaves its old row behind.
        foreach (var old in rows.Values.Where(r => r.Managed && r.Active && managed.All(m => m.Id != r.Id)))
        {
            old.Active = false;
            old.Revision = Guid.NewGuid();
        }
    }

    private static IEnumerable<TransferSourceRow> Managed(IEnumerable<SourceRevision> revisions, IEnumerable<TransferSourceRow> builtIn)
    {
        var taken = builtIn.SelectMany(r => new[] { r.Url, r.FormerUrl }).ToHashSet();
        foreach (var revision in revisions)
        {
            if (!Uri.TryCreate(revision.Mapping.Url, UriKind.Absolute, out var url) || taken.Contains(url.AbsoluteUri)) continue;
            yield return new()
            {
                Id = FeedStore.Id(url.AbsoluteUri), Url = url.AbsoluteUri, Format = revision.Mapping.Format is { Length: <= 40 } format ? format : "",
                Active = revision.Enabled, Approved = revision.Approved && revision.Mapping.Ready, Managed = true
            };
        }
    }

    private static void Put(FamilyDb db, Dictionary<string, TransferSourceRow> rows, TransferSourceRow wanted)
    {
        if (!rows.TryGetValue(wanted.Id, out var row))
        {
            wanted.Revision = Guid.NewGuid();
            rows[wanted.Id] = wanted;
            db.TransferSources.Add(wanted);
            return;
        }
        if ((row.Url, row.FormerUrl, row.Format, row.Active, row.Approved, row.Published, row.Managed) ==
            (wanted.Url, wanted.FormerUrl, wanted.Format, wanted.Active, wanted.Approved, wanted.Published, wanted.Managed)) return;
        (row.Url, row.FormerUrl, row.Format, row.Active, row.Approved, row.Published, row.Managed) =
            (wanted.Url, wanted.FormerUrl, wanted.Format, wanted.Active, wanted.Approved, wanted.Published, wanted.Managed);
        row.Revision = Guid.NewGuid();
    }
}
