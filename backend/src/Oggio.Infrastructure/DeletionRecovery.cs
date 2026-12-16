using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace Oggio.Infrastructure;

/// <summary>L2-218.7. Run offline before promoting a point-in-time copy. Never write to the source.</summary>
public static class DeletionRecovery
{
    public const string Destination = "oggio-restored";

    public static async Task<int> Replay(FamilyDb source, FamilyDb target, DateTimeOffset now, CancellationToken token)
    {
        if (source.Database.GetConnectionString() == target.Database.GetConnectionString())
            throw new InvalidOperationException("Recovery needs an independent source.");
        var markers = await source.DeletionKeys.AsNoTracking()
            .Where(x => x.KeyHash.StartsWith(DeletionKeyRow.AccountPrefix)).ToListAsync(token);
        await using var transaction = await target.Database.BeginTransactionAsync(token);
        var removed = 0;
        foreach (var marker in markers)
        {
            if (now - marker.DeletedAt >= DeletionKeyRow.Retention) continue;
            var id = Guid.ParseExact(marker.KeyHash[DeletionKeyRow.AccountPrefix.Length..], "N");
            if (await AccountDeletion.Remove(target, id, token) != null) removed++;
            // A later restore needs the original deletion time even if this snapshot predated sign-up.
            if (!await target.DeletionKeys.AnyAsync(x => x.KeyHash == marker.KeyHash, token))
                target.DeletionKeys.Add(marker);
        }
        // Do not promote a snapshot containing an account that disappeared without a
        // retained marker (for example, a deletion predating this recovery protocol).
        var active = await source.Accounts.Select(x => x.Id).ToHashSetAsync(token);
        var restored = await target.Accounts.Select(x => x.Id).ToListAsync(token);
        if (restored.Any(id => !active.Contains(id)))
            throw new InvalidOperationException("The source cannot account for every restored account.");
        await target.SaveChangesAsync(token);
        await transaction.CommitAsync(token);
        return removed;
    }

    public static async Task<int> RestoreCopy(string connection, CancellationToken token)
    {
        var sql = new SqlConnectionStringBuilder(connection);
        if (!sql.InitialCatalog.Equals("oggio", StringComparison.OrdinalIgnoreCase) ||
            string.IsNullOrWhiteSpace(sql.DataSource) || sql.AttachDBFilename.Length != 0)
            throw new InvalidOperationException("Expected the original oggio database.");
        await using var source = Open(sql.ConnectionString);
        sql.InitialCatalog = Destination;
        await using var target = Open(sql.ConnectionString);
        // Do not create or migrate a database here. A missing schema or source aborts the operation.
        return await Replay(source, target, DateTimeOffset.UtcNow, token);

        static FamilyDb Open(string sql) => new(new DbContextOptionsBuilder<FamilyDb>().UseSqlServer(sql).Options);
    }
}
