using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Oggio.Infrastructure.Scores;
using Microsoft.EntityFrameworkCore;
using Oggio.Infrastructure;
using System.Text.Json;

namespace Oggio.Api.Controllers;

[ApiController, Authorize, AdminWrites, Route("api/admin")]
public sealed class AdminEventsController(AdminCatalogue catalogue, AdminDirectory directory,
    ScoreStore scores, TimeProvider clock) : ControllerBase
{
    [HttpGet("events")]
    public async Task<EventList> Events(CancellationToken token, [FromServices] FamilyDb db,
        [FromQuery] string? run = null, [FromQuery] string? source = null)
    {
        await catalogue.Load(token);
        var list = await catalogue.List(token);
        if (run != null)
        {
            var json = await db.AdminDocuments.AsNoTracking().Where(d => d.Id == "events-" + run)
                .Select(d => d.Data).SingleOrDefaultAsync(token);
            var selected = JsonSerializer.Deserialize<Dictionary<string, string[]>>(json ?? "{}")!
                .Where(pair => source == null || pair.Key == source).SelectMany(pair => pair.Value).ToHashSet();
            list = list with { Events = list.Events.Where(e => selected.Contains(e.Id)).ToArray() };
        }
        return await Scored(list, token);
    }

    public record Details(Dictionary<string, string> Fields, Guid Version, string? Title = null);

    [HttpGet("events/{eventId}/details")]
    public async Task<Details> ReadDetails(string eventId, [FromServices] FamilyDb db, CancellationToken token)
    {
        var item = await Event(eventId, token);
        var rows = await db.EventDetails.Where(x => x.EventId == eventId).ToListAsync(token);
        return new(EventFields.Fields(rows), rows.FirstOrDefault()?.Version ?? Guid.Empty, item.Title);
    }

    [HttpPut("events/{eventId}/details")]
    public async Task<IActionResult> UpdateDetails(string eventId, Details input, [FromServices] FamilyDb db, CancellationToken token)
    {
        var item = await Event(eventId, token);
        var rows = await db.EventDetails.Where(x => x.EventId == eventId).ToDictionaryAsync(x => x.Key, token);
        if ((rows.Values.FirstOrDefault()?.Version ?? Guid.Empty) != input.Version) return Conflict();
        var version = Guid.NewGuid();
        foreach (var (key, raw) in input.Fields)
        {
            var value = raw?.Trim() ?? "";
            if (!EventPage.Valid(key, value) && !(key == "status" && value == "")) return BadRequest();
            if (!rows.TryGetValue(key, out var row))
            {
                if (value.Length == 0) continue;
                row = new() { EventId = eventId, Key = key, Value = "\"\"" };
                db.EventDetails.Add(row);
                rows.Add(key, row);
            }
            var json = JsonSerializer.Serialize(value);
            if (row.Value != json)
                row.History += JsonSerializer.Serialize(new { directory.Me.Id, At = clock.GetUtcNow(), Previous = row.Value }) + "\n";
            row.Value = json;
        }
        foreach (var row in rows.Values) row.Version = version;
        try { await db.SaveChangesAsync(token); }
        catch (DbUpdateException) when (input.Version == Guid.Empty) { return Conflict(); }
        catch (DbUpdateConcurrencyException) { return Conflict(); }
        return Ok(new Details(EventFields.Fields(rows.Values), rows.Count == 0 ? Guid.Empty : version, item.Title));
    }

    public record SetHome(string? EventId);

    [HttpPut("home")]
    public async Task<EventList> Home(SetHome request, CancellationToken token)
    {
        await catalogue.Load(token);
        return await Scored(await catalogue.Publish(request.EventId ?? "", token), token);
    }

    [HttpGet("photos/{id:guid}")]
    public async Task<IActionResult> Photo(Guid id, CancellationToken token)
    {
        await catalogue.Load(token);
        var photo = await catalogue.Photo(id, false, token);
        return photo == null ? NotFound() : File(photo.Bytes, photo.ContentType);
    }

    [HttpPost("events/{eventId}/images")]
    [RequestSizeLimit(PhotoUpload.MaximumBytes + 64 * 1024)]
    public async Task<AdminEvent> Add(string eventId, IFormFile? file, CancellationToken token)
    {
        var item = await Event(eventId, token);
        var (photo, image) = await PhotoUpload.Read(file, directory.Me.Name, clock.GetUtcNow(), token);
        return await catalogue.Add(item, photo, image, token);
    }

    public record EditAlt(string? Alt);

    [HttpPut("events/{eventId}/images/{imageId}/alt")]
    public async Task<AdminEvent> Edit(string eventId, string imageId, EditAlt request, CancellationToken token)
    {
        var alt = request.Alt?.Trim();
        if (alt is not { Length: > 0 and <= 140 })
            throw new ArgumentException("Describe the image in 1 to 140 characters.");
        var item = await Event(eventId, token);
        var image = Image(item, imageId);
        var images = item.Images.Select(other => other.Id == image.Id ? image with { Alt = alt } : other).ToArray();
        return await catalogue.Save(item with { Images = images, CoverId = item.CoverId ?? imageId }, token);
    }

    [HttpPut("events/{eventId}/images/{imageId}/cover")]
    public async Task<AdminEvent> Cover(string eventId, string imageId, CancellationToken token)
    {
        var item = await Event(eventId, token);
        if (Image(item, imageId).Alt.Length == 0)
            throw new ArgumentException("Save the alt text before choosing this cover.");
        return await catalogue.Save(item with { CoverId = imageId }, token);
    }

    [HttpDelete("events/{eventId}/images/{imageId}")]
    public async Task<AdminEvent> Delete(string eventId, string imageId, CancellationToken token)
    {
        var item = await Event(eventId, token);
        return await catalogue.Delete(item, Image(item, imageId), directory.Me.Id, token);
    }

    [HttpPost("events/{eventId}/images/{imageId}/restore")]
    public async Task<AdminEvent> Restore(string eventId, string imageId, CancellationToken token) =>
        await catalogue.Restore(await Event(eventId, token), imageId, directory.Me.Id, token);

    private async Task<EventList> Scored(EventList list, CancellationToken token)
    {
        var all = await scores.ReadAll(token);
        return list with
        {
            Scores = list.Events.Where(e => all.ContainsKey(e.Id))
                .ToDictionary(e => e.Id, e => AdminScores.Listed(all[e.Id]))
        };
    }

    private async Task<AdminEvent> Event(string id, CancellationToken token)
    {
        await catalogue.Load(token);
        return await catalogue.Require(id, token);
    }

    private static EventImage Image(AdminEvent item, string id) =>
        item.Images.FirstOrDefault(image => image.Id == id) ?? throw new KeyNotFoundException();
}
