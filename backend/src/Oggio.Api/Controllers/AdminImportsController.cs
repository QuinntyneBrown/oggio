using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Oggio.Api.Admin;
using Oggio.Infrastructure;

namespace Oggio.Api.Controllers;

using System.Text.Json;

// Checking never publishes. Only owners can apply details to existing live events.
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

    [HttpPost("{id:length(32)}/details")]
    public async Task<IActionResult> Details(string id, [FromServices] AdminCatalogue catalogue, CancellationToken token)
    {
        if (await Find(id, token) is not { } run) return NotFound();
        if (!Owner || run.Destination != "live") return Forbid();
        if (run.Status != "Checked" || run.Rows == null || run.Length > ImportFile.ReadLimit) return Conflict();
        using var bytes = new MemoryStream(run.Length);
        await foreach (var part in db.ImportParts.AsNoTracking().Where(x => x.RunId == id).OrderBy(x => x.Start)
            .Select(x => x.Bytes).AsAsyncEnumerable().WithCancellation(token))
            bytes.Write(part);
        if (bytes.Length != run.Length) return Conflict();
        Dictionary<string, Dictionary<string, string>> updates;
        try { updates = ImportFile.Details(bytes.ToArray()); }
        catch (JsonException) { return BadRequest(); }
        await catalogue.Load(token);
        var published = (await catalogue.List(token)).Events.Where(x => x.Published).Select(x => x.Id).ToHashSet();
        var ids = updates.Keys.Where(published.Contains).ToArray();
        var known = (await db.EventDetails.Where(row => ids.Contains(row.EventId)).ToListAsync(token)).ToLookup(x => x.EventId);
        var added = 0;
        foreach (var eventId in ids)
        {
            var existing = known[eventId].ToArray();
            var version = Guid.NewGuid();
            var missing = updates[eventId].Where(x => existing.All(row => row.Key != x.Key)).ToArray();
            if (missing.Length == 0) continue;
            foreach (var row in existing) row.Version = version;
            foreach (var (key, value) in missing)
            {
                db.EventDetails.Add(new() { EventId = eventId, Key = key, Value = JsonSerializer.Serialize(value),
                    Version = version, History = JsonSerializer.Serialize(new { directory.Me.Id, At = clock.GetUtcNow(), Import = id }) + "\n" });
                added++;
            }
        }
        try { await db.SaveChangesAsync(token); }
        catch (DbUpdateException) { return Conflict(); }
        return Ok(new { added });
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
