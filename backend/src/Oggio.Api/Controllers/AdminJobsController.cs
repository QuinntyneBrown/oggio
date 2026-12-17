using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Oggio.Application.Discovery;
using Oggio.Infrastructure;
using Oggio.Infrastructure.Discovery;
using Oggio.Infrastructure.Transfer;

namespace Oggio.Api.Controllers;

[ApiController, Authorize, AdminWrites, Route("api/admin/jobs")]
public sealed class AdminJobsController(AdminDirectory directory, FamilyDb db, Registry registry, JobHistory history,
    IJobLauncher launcher, SourceReader reader, IConfiguration config, IHostEnvironment environment,
    TimeProvider clock, PublicEventIndex index) : ControllerBase
{
    private static readonly Lazy<Registry> All = new(() => Registry.Load(true));
    private bool Owner => directory.Me.Role == "Owner";

    [HttpGet]
    public async Task<IActionResult> Dashboard([FromServices] FilmFeed films, CancellationToken token)
    {
        var now = clock.GetUtcNow();
        var runs = await history.Recent(token);
        var entries = await DiscoveryEntry.Load(db, registry.Sources, true, token);
        var health = await db.Feeds.AsNoTracking().Select(f => new { f.Id, f.Health }).ToDictionaryAsync(
            f => f.Id, f => SourceMonitor.Decode(f.Health), token);
        var latest = runs.SelectMany(r => r.Results.Select(s => (run: r.Id, item: s))).ToLookup(x => x.item.Source);
        var sources = entries.Select(entry =>
        {
            var s = entry.Source;
            var managed = entry.Revision;
            var report = health.GetValueOrDefault(FeedStore.Id(s.Url.AbsoluteUri));
            var recent = latest[entry.Id];
            var good = recent.FirstOrDefault(x => x.item.Status == "Completed");
            // How its reads went (L2-354): a skipped source was not read.
            var reads = recent.Select(x => x.item).Where(x => x.Status != "Skipped").ToArray();
            var last = reads.FirstOrDefault();
            var month = reads.Where(x => x.StartedAt >= now.AddDays(-30)).ToArray();
            var nextDue = recent.FirstOrDefault().item?.NextDue;
            var skip = !s.Approved ? managed is { Approved: true } ? "Disabled" : "Terms pending" :
                nextDue > now ? "Not due" : null;
            var status = !s.Approved ? managed is { Approved: true } ? "Paused" : "Awaiting approval" :
                report?.Failures > 0 ? "Failed" : report?.Status(now) switch
                {
                    "ok" => "Healthy", "empty" => "Empty", "stale" => "Stale", null => "Never run",
                    "missing" => "Failed", _ => "Degraded"
                };
            return new
            {
                entry.Id, name = managed?.Mapping.Name is { Length: > 0 } name ? name : s.Url.IdnHost,
                host = s.Url.IdnHost, url = s.Url.GetLeftPart(UriPartial.Path), s.Region, s.Format, s.Zone, s.Credit,
                terms = s.Terms.Split('?')[0], status, skip, enabled = s.Approved,
                approved = managed?.Approved ?? s.Approved, managed = managed != null,
                lastAttempt = report?.Attempt, lastSuccess = report?.AsOf, nextDue,
                result = last?.Status, last?.Added, last?.Updated, last?.Rejected,
                seconds = last == null ? null : (int?)(last.EndedAt - last.StartedAt).TotalSeconds,
                health = month.Length == 0 ? null : (int?)(100 * month.Count(x => x.Status != "Failed") / month.Length),
                lastGoodRun = good.run, failures = report?.Failures ?? 0, reason = report?.Failure,
                upcoming7d = report?.AsOf == null ? null : (int?)report.NextWeek,
                upcoming30d = report?.AsOf == null ? null : (int?)report.NextMonth,
                upcoming = report?.AsOf == null ? null : (int?)report.Upcoming
            };
        }).ToArray();
        // What each source format supplied on each of the last 14 days, for the chart (L2-353).
        var formats = entries.ToLookup(e => e.Id, e => e.Source.Format);
        var read = runs.Where(r => r.Job == "Discovery" && r.QueuedAt.UtcDateTime.Date > now.UtcDateTime.Date.AddDays(-14))
            .SelectMany(r => r.Results.Where(x => x.Checked != null).Select(x =>
                (day: r.QueuedAt.UtcDateTime.ToString("yyyy-MM-dd"), format: formats[x.Source].FirstOrDefault(), x.Checked)))
            .GroupBy(x => (x.day, x.format))
            .Select(g => new { g.Key.day, g.Key.format, count = g.Sum(x => x.Checked) });
        return Ok(new
        {
            environment = environment.EnvironmentName, now, sources, read,
            trends = latest.ToDictionary(g => g.Key,
                g => g.Where(x => x.item.Checked != null).Take(7).Reverse().Select(x => x.item.Checked)), filmStatus = await films.Status(token),
            unavailable = All.Value.Sources.ExceptBy(registry.Sources.Select(s => s.Url), s => s.Url)
                .Select(s => new { id = RefreshEstimate.Id(s), host = s.Url.IdnHost, s.Region, s.Format }),
            schedule = config["Jobs:Schedule"], scoring = config["Jobs:Scoring"],
            runs = runs.Select(r => new
            {
                r.Id, r.Job, r.Trigger, r.Scope, r.StartedAt, r.QueuedAt, r.EndedAt, r.Status, r.Failed, r.Upcoming,
                r.UniqueChecked, total = r.Selected.Length, progress = r.Results.Length,
                @checked = r.Scores?.Scored ?? Total(r, x => x.Checked), added = r.Scores?.New ?? Total(r, x => x.Added),
                updated = Total(r, x => x.Updated)
            })
        });
    }

    private static int? Total(JobRun run, Func<SourceResult, int?> metric)
    {
        var rows = run.Results.Where(r => r.Checked != null).ToArray();
        return rows.Length == 0 || rows.Any(r => metric(r) == null) ? null : rows.Sum(metric);
    }

    [HttpGet("attempts")]
    public async Task<IActionResult> Attempts(CancellationToken token) =>
        Ok((await history.Recent(token)).SelectMany(r => r.Results.Select(result => new { run = r.Id, result })));

    [HttpGet("runs/{id:length(32)}")]
    public async Task<IActionResult> Detail(string id, CancellationToken token) =>
        await history.Find(id, token) is { } run ? Ok(run) : NotFound();

    public record StartRequest(Guid RequestId, bool All, string[]? Sources, string[]? Reviewed = null);

    [HttpPost("runs")]
    public async Task<IActionResult> Start(StartRequest request, CancellationToken token)
    {
        if (!Owner) return Forbid();
        var ids = request.Sources ?? [];
        if (request.RequestId == Guid.Empty || (request.All ? ids.Length > 0 : ids.Length == 0) ||
            ids.Length != ids.Distinct().Count()) return BadRequest();
        var entries = await DiscoveryEntry.Load(db, registry.Sources, true, token);
        var selected = entries.Where(e => request.All ? e.Source.Approved : ids.Contains(e.Id)).ToArray();
        if (selected.Length == 0 || !request.All && selected.Length != ids.Length ||
            !selected.Any(e => e.Source.Approved) || selected.DistinctBy(e => e.Id).Count() != selected.Length)
            return BadRequest();
        if (request.Reviewed != null && !selected.Select(e => e.Id).ToHashSet().SetEquals(request.Reviewed))
            return Problem(statusCode: 409, detail: "The registry changed. Review the selection again.");
        var (run, created) = await history.Queue(new JobRun(request.RequestId.ToString("N"), "Discovery", "Manual",
            request.All ? "All" : "Selected", selected.Select(e => e.Id).ToArray(), directory.Me.Id, clock.GetUtcNow())
        {
            SourceVersions = selected.Where(e => e.Revision != null).ToDictionary(e => e.Id, e => e.Revision!.Version)
        }, token);
        if (created && !launcher.Start(run.Id))
            await history.Change(run.Id, r => r with { Status = "Failed", Reason = "Queue unavailable",
                EndedAt = clock.GetUtcNow() }, CancellationToken.None);
        return Accepted(new { run.Id, existing = !created });
    }

    [HttpGet("sources/{id}")]
    public async Task<IActionResult> Source(string id, CancellationToken token)
    {
        var data = await db.AdminDocuments.AsNoTracking().Where(d => d.Id == ManagedSources.Key)
            .Select(d => d.Data).SingleOrDefaultAsync(token);
        return Ok(ManagedSources.Decode(data).Where(s => s.Id == id));
    }

    private async Task<string?> Duplicate(SourceMapping mapping, string? id, CancellationToken token)
    {
        var url = new Uri(mapping.Url);
        if (All.Value.Sources.Concat(registry.Sources).FirstOrDefault(s => s.Url == url || s.Formerly == url)
            is { } builtIn) return RefreshEstimate.Id(builtIn);
        return (await ManagedSources.Read(db, token)).FirstOrDefault(s => s.Id != id && new Uri(s.Mapping.Url) == url)?.Id;
    }

    public record Edit(string? Id, int Version, SourceMapping Mapping, string Action, bool Permission);

    [HttpPost("preview")]
    public async Task<IActionResult> Preview(Edit request, CancellationToken token)
    {
        if (!Owner) return Forbid();
        if (!request.Mapping.Valid) return Problem(statusCode: 400, detail: "Use a public HTTPS URL and valid coordinates.");
        if (await Duplicate(request.Mapping, request.Id, token) is { } duplicate) return Conflict(new { duplicate });
        return Ok(await reader.Preview(request.Mapping, token));
    }

    [HttpPost("sources")]
    public async Task<IActionResult> Save(Edit edit, CancellationToken token)
    {
        if (!Owner) return Forbid();
        var row = await db.AdminDocuments.SingleOrDefaultAsync(d => d.Id == ManagedSources.Key, token);
        var revisions = ManagedSources.Decode(row?.Data);
        var previous = revisions.FirstOrDefault(s => s.Id == edit.Id);
        if (edit.Id != null && previous == null) return NotFound();
        if (edit.Version != (previous?.Version ?? 0)) return Conflict();
        var mapping = edit.Mapping;
        var enabled = false;
        var approved = false;
        switch (edit.Action)
        {
            case "draft": break;
            case "rollback" when revisions.FirstOrDefault(s => s.Id == edit.Id && s.Version < edit.Version) is { } prior:
                mapping = prior.Mapping;
                break;
            case "pause" or "resume" when previous is { Approved: true }:
                mapping = previous.Mapping;
                approved = true;
                enabled = edit.Action == "resume";
                break;
            case "approve" when edit.Permission && mapping.Ready:
                approved = enabled = true;
                break;
            default: return Problem(statusCode: 400, detail: "Complete the mapping and confirm permission before activation.");
        }
        if (!mapping.Valid) return BadRequest();
        if (await Duplicate(mapping, edit.Id, token) is { } duplicate) return Conflict(new { duplicate });
        if (enabled && (await reader.Preview(mapping, token)).Blocker is { } blocker)
            return Problem(statusCode: 400, detail: blocker);
        if (!await ManagedSources.Owner(db, directory.Me.Id, token)) return Forbid();
        var change = new SourceRevision(edit.Id ?? Guid.NewGuid().ToString("N"), edit.Version + 1, mapping,
            edit.Action, directory.Me.Id, clock.GetUtcNow(), approved, enabled);
        if (row == null)
        {
            row = new() { Id = ManagedSources.Key, Data = "[]" };
            db.Add(row);
        }
        row.Data = JsonSerializer.Serialize(revisions.Prepend(change));
        row.Version = Guid.NewGuid();
        // The directory transfers read changes in the same save as the source.
        await TransferPolicy.Stage(db, ManagedSources.Decode(row.Data), token);
        try { await db.SaveChangesAsync(token); }
        catch (DbUpdateException) { return Conflict(); }
        index.Invalidate();
        return Ok(change);
    }
}
