using System.Text.Json;
using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Oggio.Application.Discovery;
using Oggio.Domain;

namespace Oggio.Infrastructure.Discovery;

public record SourceResult(string Source, string Host, DateTimeOffset StartedAt, DateTimeOffset EndedAt,
    string Status, string? Reason, int? Checked, int? Added, int? Updated, int? Unchanged, int? Removed,
    int? Rejected, int? Duplicates, int Requests, long Bytes, DateTimeOffset? NextDue)
{
    public static SourceResult Compare(string id, Source source, DateTimeOffset start, DateTimeOffset end,
        string outcome, FeedSnapshot? before, FeedSnapshot? after, int requests, long bytes,
        int? rejected = null, int? duplicates = null)
    {
        var due = after == null ? null : Next(after);
        var skipped = outcome is "Not due" or "Terms not approved" or "Disabled";
        if (skipped || after == null || outcome == Refresh.Unavailable || ReferenceEquals(after, before))
            return new(id, source.Url.IdnHost, start, end, skipped ? "Skipped" : "Failed",
                outcome == Refresh.Unavailable ? "Publisher unavailable" : outcome,
                null, null, null, null, null, null, null, requests, bytes, due);
        var partial = !Complete(after);
        var current = after.Listings.DistinctBy(Verification.Key).ToArray();
        var comparable = !partial && (before == null || Complete(before));
        var prior = (before?.Listings ?? []).DistinctBy(Verification.Key).ToDictionary(Verification.Key);
        var added = 0;
        var updated = 0;
        foreach (var item in current)
        {
            if (!prior.Remove(Verification.Key(item), out var old)) added++;
            else if (Content(old) != Content(item)) updated++;
        }
        return new(id, source.Url.IdnHost, start, end, partial ? "Partial" : "Completed",
            partial ? "Incomplete detail checks" : null, current.Length, comparable ? added : null,
            comparable ? updated : null, comparable ? current.Length - added - updated : null,
            comparable ? prior.Count : null, rejected, duplicates, requests, bytes, due);
    }

    private static string Content(Listing item) =>
        JsonSerializer.Serialize(item with { VerifiedAt = null, FirstSeen = null });
    private static bool Complete(FeedSnapshot snapshot) =>
        snapshot.Details is not ({ Failed: > 0 } or { Deferred: > 0 } or { MissingAudiences: > 0 });

    // The urgency window can change during a day. Check the boundaries where an
    // appointment or registration enters the window as well as the two intervals.
    private static DateTimeOffset? Next(FeedSnapshot snapshot)
    {
        var first = snapshot.CheckedAt.AddHours(2);
        if (Verification.Due(snapshot, first)) return first;
        return snapshot.Listings.SelectMany(l => new[] { l.Start, l.RegisterBy ?? l.Start })
            .Select(d => d.AddHours(-48).AddTicks(1)).Append(snapshot.AsOf().Add(Verification.MaxAge))
            .Where(d => d > first).Append(snapshot.CheckedAt.AddDays(1)).Min();
    }
}

public record JobRun(string Id, string Job, string Trigger, string Scope, string[] Selected, string? Actor,
    DateTimeOffset QueuedAt)
{
    public string Status { get; init; } = "Queued";
    public DateTimeOffset? StartedAt { get; init; }
    public DateTimeOffset? EndedAt { get; init; }
    public string? Execution { get; init; }
    public string? Platform { get; init; }
    public string? Version { get; init; }
    public Dictionary<string,int>? SourceVersions { get; init; }
    public string? Reason { get; init; }
    public SourceResult[] Results { get; init; } = [];
    public int? Upcoming { get; init; }
    public int? UniqueChecked { get; init; }
    /// <summary>What the run's embedding step did (L2-318). Empty when the host cannot embed, or the step failed.</summary>
    public Oggio.Application.Recommendations.EmbedReport? Embeddings { get; init; }
    public Scores.ScoreSummary? Scores { get; init; }
    public bool Active => Status is "Queued" or "Running";
    public int Failed => Scores?.Failed ?? Results.Count(r => r.Status is "Failed" or "Partial");
    public string Outcome => Failed == 0 ? "Completed" :
        Results.Any(r => r.Status is "Completed" or "Partial") ? "Partial" : "Failed";

    public JobRun Expire(DateTimeOffset now) => !Active ? this :
        StartedAt == null && QueuedAt.AddMinutes(3) < now
            ? this with { Status = "Failed", Reason = "Worker did not start", EndedAt = now }
        : StartedAt?.AddMinutes(8) < now
            ? this with { Status = "Timed out", Reason = "Worker interrupted or exceeded budget", EndedAt = now }
        : this;
}

// Run documents are small and immutable after reconciliation. A separate versioned
// lease is written in the same transaction as the queued run, across all replicas.
public sealed class JobHistory(FamilyDb db, TimeProvider clock)
{
    public async Task<JobRun?> Find(string id, CancellationToken token) =>
        await db.AdminDocuments.AsNoTracking().Where(d => d.Id == "run-" + id).Select(d => d.Data)
            .SingleOrDefaultAsync(token) is { } json ? Decode(json) : null;

    private JobRun Decode(string json) => JsonSerializer.Deserialize<JobRun>(json)!.Expire(clock.GetUtcNow());

    public async Task Reconcile(JobRun[] recent, string execution, string platform, DateTimeOffset started,
        DateTimeOffset? ended, CancellationToken token)
    {
        if (started < clock.GetUtcNow().AddDays(-90)) return;
        var known = recent.FirstOrDefault(r => r.Execution == execution);
        var terminal = platform is "Failed" or "Stopped" or "Succeeded" or "Cancelled";
        if (known == null)
        {
            if (!terminal || started.AddMinutes(3) > clock.GetUtcNow()) return;
            var id = Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(execution)))[..32];
            if (await Find(id, token) != null) return;
            var missed = new JobRun(id, "Discovery", "Scheduled", "All", [], null, started)
            {
                Status = "Failed", Execution = execution, Platform = platform, EndedAt = ended,
                Reason = "No ingestion record from the worker"
            };
            db.Add(new AdminDocument { Id = "run-" + id, Data = JsonSerializer.Serialize(missed), Version = Guid.NewGuid() });
            await db.SaveChangesAsync(token);
        }
        else if (known.Platform != platform)
        {
            await Change(known.Id, r => r with
            {
                Platform = platform,
                Status = terminal && r.Active ? platform is "Cancelled" or "Stopped" ? "Cancelled" :
                    ended - started >= TimeSpan.FromMinutes(8) ? "Timed out" : "Failed" : r.Status,
                Reason = terminal && r.Active ? "Execution ended without a worker result" : r.Reason,
                EndedAt = terminal && r.Active ? ended : r.EndedAt
            }, token);
        }
    }

    public async Task Cleanup(CancellationToken token)
    {
        var cutoff = clock.GetUtcNow().AddDays(-90);
        if (db.Database.IsSqlServer())
        {
            await db.Database.ExecuteSqlRawAsync("IF OBJECT_ID('dbo.CleanDiscoveryHistory') IS NOT NULL EXEC dbo.CleanDiscoveryHistory", token);
            return;
        }
        var stale = (await db.AdminDocuments.AsNoTracking().Where(d => d.Id.StartsWith("run-"))
            .Select(d => d.Data).ToListAsync(token)).Select(Decode).Where(r => r.QueuedAt < cutoff)
            .SelectMany(r => new[] { "events-" + r.Id, "run-" + r.Id }).ToArray();
        if (stale.Length > 0) await db.AdminDocuments.Where(d => stale.Contains(d.Id)).ExecuteDeleteAsync(token);
    }

    public async Task<JobRun[]> Recent(CancellationToken token)
    {
        var since = clock.GetUtcNow().AddDays(-90);
        var query = db.AdminDocuments.AsNoTracking().Where(d => d.Id.StartsWith("run-")).Select(d => d.Data);
        // As in FeedStore, avoid quadratic SqlClient reads of large nvarchar(max) values.
        token.ThrowIfCancellationRequested();
        var rows = db.Database.IsSqlServer() ? query.ToList() : await query.ToListAsync(token);
        return rows.Select(Decode).Where(r => r.QueuedAt >= since).OrderByDescending(r => r.QueuedAt).ToArray();
    }

    public async Task<(JobRun Run, bool Created)> Queue(JobRun run, CancellationToken token)
    {
        if (await Find(run.Id, token) is { } replay) return (replay, false);
        var key = "lease-" + run.Job;
        var lease = await db.AdminDocuments.FindAsync([key], token);
        if (lease != null && await Find(lease.Data, token) is { Active: true } active) return (active, false);
        if (lease == null)
        {
            lease = new() { Id = key, Data = run.Id };
            db.Add(lease);
        }
        lease.Data = run.Id;
        lease.Version = Guid.NewGuid();
        db.Add(new AdminDocument { Id = "run-" + run.Id, Data = JsonSerializer.Serialize(run), Version = Guid.NewGuid() });
        try { await db.SaveChangesAsync(token); }
        catch (DbUpdateException)
        {
            db.ChangeTracker.Clear();
            var winner = await db.AdminDocuments.AsNoTracking().SingleOrDefaultAsync(d => d.Id == key, token);
            if (winner != null && await Find(winner.Data, token) is { } conflict) return (conflict, false);
            throw;
        }
        return (run, true);
    }

    public async Task<JobRun?> Change(string id, Func<JobRun, JobRun?> update, CancellationToken token)
    {
        for (var i = 0; ; i++)
        {
            var row = await db.AdminDocuments.SingleAsync(d => d.Id == "run-" + id, token);
            var changed = update(Decode(row.Data));
            if (changed == null) return null;
            row.Data = JsonSerializer.Serialize(changed);
            row.Version = Guid.NewGuid();
            try { await db.SaveChangesAsync(token); return changed; }
            catch (DbUpdateConcurrencyException) when (i < 5) { db.Entry(row).State = EntityState.Detached; }
        }
    }
}
