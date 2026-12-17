using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Oggio.Api.Admin;
using Oggio.Infrastructure;

namespace Oggio.Api.Controllers;

// L2-265 to L2-268, L2-274: Sources, Import events. Editors may import drafts only. Nothing here writes an event.
[ApiController, Authorize, AdminWrites, Route("api/admin/jobs/imports")]
public sealed class AdminImportsController(AdminDirectory directory, FamilyDb db, TimeProvider clock) : ControllerBase
{
    private bool Owner => directory.Me.Role == "Owner";

    [HttpGet("options")]
    public IActionResult Options() => Ok(new
    {
        live = Owner,
        fields = ImportFormat.Fields,
        example = ImportFormat.Example
    });

    [HttpGet("template")]
    public IActionResult Template() =>
        File(Encoding.UTF8.GetBytes(ImportFormat.Example), "application/json", ImportFormat.TemplateName);

    private const int PageSize = 6;

    /// <summary>L2-274: every admin's uploads, newest first. The words match a file name or an uploader.</summary>
    [HttpGet]
    public async Task<IActionResult> History(string? q, string? status, int page = 1, CancellationToken token = default)
    {
        var people = directory.List().ToDictionary(person => person.Id, person => person.Name);
        var found = db.ImportRuns.AsNoTracking();
        if (!string.IsNullOrEmpty(status))
        {
            var stored = status switch
            {
                "accepted" => "Checked", "cancelled" => "Cancelled", "unfinished" => "Uploading", _ => null
            };
            if (stored == null) return BadRequest();
            found = found.Where(x => x.Status == stored);
        }
        if (q?.Trim().ToLowerInvariant() is { Length: > 0 } words)
        {
            var uploaders = people.Where(x => x.Value.Contains(words, StringComparison.OrdinalIgnoreCase))
                .Select(x => x.Key).ToArray();
            found = found.Where(x => x.FileName.ToLower().Contains(words) || uploaders.Contains(x.Actor));
        }
        var total = await found.CountAsync(token);
        var number = Math.Clamp(page, 1, Math.Max(1, (total + PageSize - 1) / PageSize));
        var runs = await found.OrderByDescending(x => x.CreatedTicks).ThenByDescending(x => x.Id)
            .Skip((number - 1) * PageSize).Take(PageSize).ToListAsync(token);
        return Ok(new
        {
            total,
            number,
            items = runs.Select(x => new
            {
                x.Id, x.FileName, x.Length, By = people.GetValueOrDefault(x.Actor),
                At = new DateTimeOffset(x.CreatedTicks, TimeSpan.Zero), x.Status, x.Rows
            })
        });
    }

    public record Reservation(Guid RequestId, string FileName, int Length, string Destination);

    [HttpPost]
    public async Task<IActionResult> Reserve(Reservation request, CancellationToken token)
    {
        if (request.RequestId == Guid.Empty || request.Length < 0 || request.Destination is not ("drafts" or "live"))
            return BadRequest();
        if (request.Destination == "live" && !Owner) return Forbid();
        // L2-267: no file is turned away. A long name is shortened to fit.
        if (request.FileName.Length > 255) request = request with { FileName = request.FileName[^255..] };
        var actor = directory.Me.Id;
        var same = db.ImportRuns.AsNoTracking().Where(x => x.Actor == actor && x.RequestId == request.RequestId);
        if (await same.SingleOrDefaultAsync(token) is { } known)
            return known.FileName == request.FileName && known.Length == request.Length &&
                known.Destination == request.Destination ? Ok(View(known)) : Conflict();
        // L2-274: uploaded bytes last seven days.
        var expired = clock.GetUtcNow().AddDays(-7).UtcTicks;
        await db.ImportParts.Where(part => db.ImportRuns.Any(x => x.Id == part.RunId && x.CreatedTicks < expired))
            .ExecuteDeleteAsync(token);
        var run = new ImportRun
        {
            Id = Guid.NewGuid().ToString("N"), Actor = actor, RequestId = request.RequestId,
            FileName = request.FileName, Length = request.Length, Destination = request.Destination,
            Status = "Uploading", CreatedTicks = clock.GetUtcNow().UtcTicks, Version = Guid.NewGuid()
        };
        db.ImportRuns.Add(run);
        try { await db.SaveChangesAsync(token); }
        catch (DbUpdateException)
        {
            // The same reservation arrived twice at once. Answer with the one that was stored.
            db.ChangeTracker.Clear();
            return await same.SingleOrDefaultAsync(token) is { } stored ? Ok(View(stored)) : Conflict();
        }
        return Ok(View(run));
    }

    [HttpPut("{id:length(32)}/parts/{start:int:min(0)}")]
    public async Task<IActionResult> Part(string id, int start, CancellationToken token)
    {
        if (await Find(id, token) is not { } run) return NotFound();
        if (run.Status != "Uploading") return Conflict();
        using var buffer = new MemoryStream();
        await Request.Body.CopyToAsync(buffer, token);
        var bytes = buffer.ToArray();
        if (bytes.Length == 0 || start > run.Length - bytes.Length) return BadRequest();
        if (start < run.Received)
        {
            // A repeated part is fine when it says the same thing.
            var stored = await db.ImportParts.AsNoTracking()
                .SingleOrDefaultAsync(x => x.RunId == id && x.Start == start, token);
            return stored != null && stored.Bytes.AsSpan().SequenceEqual(bytes) ? Ok(View(run)) : Conflict();
        }
        if (start != run.Received) return Conflict();
        db.ImportParts.Add(new ImportPart { RunId = id, Start = start, Bytes = bytes });
        run.Received += bytes.Length;
        return await Save(run, token);
    }

    [HttpPost("{id:length(32)}/check")]
    public async Task<IActionResult> Check(string id, CancellationToken token)
    {
        if (await Find(id, token) is not { } run) return NotFound();
        if (run.Status == "Checked") return Ok(View(run));
        if (run.Status != "Uploading" || run.Received != run.Length) return Conflict();
        (run.Rows, run.Error) = (null, ImportFile.Unread);
        if (run.Length <= ImportFile.ReadLimit)
        {
            var parts = await db.ImportParts.AsNoTracking().Where(x => x.RunId == id).OrderBy(x => x.Start)
                .Select(x => x.Bytes).ToListAsync(token);
            var file = new byte[run.Length];
            var at = 0;
            foreach (var part in parts)
            {
                part.CopyTo(file, at);
                at += part.Length;
            }
            if (at != run.Length) return Conflict();
            (run.Rows, run.Error) = ImportFile.Read(file);
        }
        run.Status = "Checked";
        return await Save(run, token);
    }

    [HttpPost("{id:length(32)}/cancel")]
    public async Task<IActionResult> Cancel(string id, CancellationToken token)
    {
        var actor = directory.Me.Id;
        // One statement, so a part or a check that is under way cannot save over the cancellation.
        var changed = await db.ImportRuns.Where(x => x.Id == id && x.Actor == actor)
            .ExecuteUpdateAsync(set => set.SetProperty(x => x.Status, "Cancelled")
                .SetProperty(x => x.Rows, (int?)null).SetProperty(x => x.Version, Guid.NewGuid()), token);
        if (changed == 0) return NotFound();
        await db.ImportParts.Where(x => x.RunId == id).ExecuteDeleteAsync(token);
        return Ok(View((await Find(id, token))!));
    }

    /// <summary>An attempt belongs to the person who made it. Anyone else is told it does not exist.</summary>
    private Task<ImportRun?> Find(string id, CancellationToken token)
    {
        var actor = directory.Me.Id;
        return db.ImportRuns.SingleOrDefaultAsync(x => x.Id == id && x.Actor == actor, token);
    }

    private async Task<IActionResult> Save(ImportRun run, CancellationToken token)
    {
        run.Version = Guid.NewGuid();
        try { await db.SaveChangesAsync(token); }
        catch (DbUpdateException) { return Conflict(); }
        return Ok(View(run));
    }

    private static object View(ImportRun run) =>
        new { run.Id, run.Status, run.Received, run.Rows, Note = run.Error };
}
