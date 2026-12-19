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
        HashSet<string>? selected = null;
        if (run != null)
        {
            var json = await db.AdminDocuments.AsNoTracking().Where(d => d.Id == "events-" + run)
                .Select(d => d.Data).SingleOrDefaultAsync(token);
            selected = JsonSerializer.Deserialize<Dictionary<string, string[]>>(json ?? "{}")!
                .Where(pair => source == null || pair.Key == source).SelectMany(pair => pair.Value).ToHashSet();
        }
        return await Scored(await catalogue.List(token, selected), token);
    }

    public record SetHome(string? EventId);

    [HttpPut("home")]
    public async Task<EventList> Home(SetHome request, CancellationToken token)
    {
        await catalogue.Load(token);
        return await Scored(await catalogue.Publish(request.EventId ?? "", token), token);
    }

    [HttpGet("photos/{id:guid}")]
    public async Task<IActionResult> Photo(Guid id, [FromServices] AdminCollections collections,
        [FromServices] GeneratedImages generated, [FromServices] AdminRestaurants restaurants, CancellationToken token)
    {
        await catalogue.Load(token);
        var photo = await catalogue.Photo(id, false, token) ?? await collections.Photo(id, token)
            ?? await generated.Photo(id, token) ?? await restaurants.Photo(id, token);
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

    /// <summary><c>Cover</c> makes the picture the event's cover, described if need be by its title (L2-410).</summary>
    public record UseGenerated(string? ImageId, bool? Cover = null);

    /// <summary>A generated draft joins the gallery as an upload does. Its photo is already stored (L2-364).</summary>
    [HttpPost("events/{eventId}/images/generated")]
    public Task<ActionResult<AdminEvent>> AddGenerated(string eventId, UseGenerated request,
        [FromServices] GeneratedImages generated, CancellationToken token) =>
        AdminGeneratedImagesController.Answer(this, async () =>
        {
            var item = await Event(eventId, token);
            var image = generated.Image(await generated.Take(request.ImageId, "event", token));
            // A cover needs alt text. Where the model's sentence did not fit, the title stands in.
            if (request.Cover == true && image.Alt.Length == 0)
            {
                var alt = "Illustration for " + item.Title;
                image = image with { Alt = alt.Length > 140 ? alt[..140].TrimEnd() : alt };
            }
            var cover = request.Cover == true ? image.Id : item.CoverId ?? (image.Alt.Length > 0 ? image.Id : null);
            return await catalogue.Save(item with { Images = [.. item.Images, image], CoverId = cover }, token);
        });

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
