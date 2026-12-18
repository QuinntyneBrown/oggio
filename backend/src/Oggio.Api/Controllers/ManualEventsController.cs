using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Oggio.Application;
using Oggio.Application.Events;
using Oggio.Domain;
using Oggio.Infrastructure;
using Oggio.Infrastructure.Discovery;

namespace Oggio.Api.Controllers;

[ApiController, Authorize, AdminWrites, Route("api/admin/manual-events")]
public sealed class ManualEventsController(FamilyDb db, AdminDirectory directory, Catalog catalog,
    IListings listings, TimeProvider clock, PublicEventIndex index, EventPages pages,
    EventDetailsCache details, GeneratedImages generated) : ControllerBase
{
    private const string Prefix = "manual-draft-";
    public record Draft(ManualEvent Fields, EventImage[] Photos, string? CoverId = null, string? Address = null);
    public record Caption(string Id, string Alt);
    public record Edit(ManualEvent Fields, Caption[]? Photos = null, string? CoverId = null);
    private static Draft Read(AdminDocument row) => JsonSerializer.Deserialize<Draft>(row.Data)!;

    [HttpGet]
    public async Task<object> Choices(CancellationToken token)
    {
        var rows = await db.AdminDocuments.AsNoTracking().Where(d => d.Id.StartsWith(Prefix)).ToListAsync(token);
        return new
        {
            drafts = rows.Select(row => (row.Id, Draft: Read(row))).Where(d => d.Draft.Address == null)
                .Select(d => new { id = d.Id[Prefix.Length..], d.Draft.Fields.Title }),
            areas = catalog.Places.Keys.Where(k => k.Length > 3).Order(),
            activities = catalog.Interests.Concat(catalog.ActivityKeywords.Keys).Distinct().Order()
        };
    }

    [HttpGet("lookup")]
    public async Task<ManualEvent> Lookup([FromQuery] string url, CancellationToken token)
    {
        var item = (await listings.Read(token)).FirstOrDefault(x => x.Url == url) ?? throw new KeyNotFoundException();
        var city = new Place(item.Latitude, item.Longitude, "").NearestCity(catalog) ?? "";
        var zone = TimeZoneInfo.FindSystemTimeZoneById(catalog.Places[city].Zone);
        var start = TimeZoneInfo.ConvertTime(item.Start, zone);
        return new(item.Title, item.Interests.FirstOrDefault() ?? "", item.Provider ?? "",
            Date: $"{start:yyyy-MM-dd}", Start: $"{start:HH:mm}", End: $"{TimeZoneInfo.ConvertTime(item.End, zone):HH:mm}",
            Venue: item.Venue, Area: city, MinAge: item.MinAge, MaxAge: item.MaxAge, Price: item.Price, Booking: url);
    }

    private async Task<AdminDocument> Row(Guid id, CancellationToken token, bool create = false)
    {
        var key = Prefix + id.ToString("N");
        if (await db.AdminDocuments.FindAsync([key], token) is { } row) return row;
        if (!create) throw new KeyNotFoundException();
        return db.AdminDocuments.Add(new() { Id = key, Data = JsonSerializer.Serialize(new Draft(new(), [])) }).Entity;
    }

    private async Task<Draft> Store(AdminDocument row, Draft draft, CancellationToken token)
    {
        row.Data = JsonSerializer.Serialize(draft);
        row.Version = Guid.NewGuid();
        await db.SaveChangesAsync(token);
        return draft;
    }

    [HttpGet("{id:guid}")]
    public async Task<Draft> Get(Guid id, CancellationToken token) => Read(await Row(id, token));

    [HttpGet("{id:guid}/images/{image:guid}")]
    public async Task<IActionResult> Photo(Guid id, Guid image, CancellationToken token)
    {
        if (!(await Get(id, token)).Photos.Any(p => p.Id == image.ToString("N"))) return NotFound();
        var photo = await db.AdminPhotos.FindAsync([image], token);
        return photo == null ? NotFound() : File(photo.Bytes, photo.ContentType);
    }

    [HttpPost("{id:guid}/images")]
    [RequestSizeLimit(PhotoUpload.MaximumBytes + 64 * 1024)]
    public async Task<EventImage> Upload(Guid id, IFormFile? file, CancellationToken token)
    {
        var (photo, image) = await PhotoUpload.Read(file, directory.Me.Name, clock.GetUtcNow(), token);
        db.AdminPhotos.Add(photo);
        return await Attach(id, image, token);
    }

    [HttpPost("{id:guid}/generated/{image:guid}")]
    public Task<ActionResult<EventImage>> Generate(Guid id, Guid image, CancellationToken token) =>
        AdminGeneratedImagesController.Answer(this, async () =>
            await Attach(id, generated.Image(await generated.Take(image.ToString("N"), "event", token)), token));

    private async Task<EventImage> Attach(Guid id, EventImage image, CancellationToken token)
    {
        var row = await Row(id, token, true);
        var draft = Read(row);
        if (draft.Address != null) throw new ArgumentException("This event is already published.");
        image = image with { Src = $"/api/admin/manual-events/{id:N}/images/{image.Id}" };
        await Store(row, draft with { Photos = [.. draft.Photos, image], CoverId = draft.CoverId ?? image.Id }, token);
        return image;
    }

    [HttpPut("{id:guid}")]
    public async Task<Draft> Save(Guid id, Edit request, CancellationToken token, [FromQuery] bool publish = false)
    {
        var row = await Row(id, token, true);
        var previous = Read(row);
        if (previous.Address != null) return previous;
        var available = previous.Photos.ToDictionary(p => p.Id);
        var photos = new List<EventImage>();
        foreach (var caption in request.Photos ?? [])
        {
            if (!available.Remove(caption.Id, out var photo) || caption.Alt.Length > 140)
                throw new ArgumentException("Check your photos and keep alt text to 140 characters.");
            photos.Add(photo with { Alt = caption.Alt.Trim() });
        }
        foreach (var removed in available.Values)
            db.AdminPhotos.Remove(new() { Id = Guid.Parse(removed.Id), ContentType = "", Bytes = [] });
        var draft = new Draft(request.Fields, [.. photos], request.CoverId);
        if (!publish) return await Store(row, draft, token);
        if (!photos.Any(p => p.Id == request.CoverId) || photos.Any(p => p.Alt.Length == 0))
            throw new ArgumentException("Choose a cover and describe every photo.");
        var address = await Publish(draft, token);
        var saved = await Store(row, draft with { Address = address, Photos = [.. photos.Select(p => p with { Src = "/api/admin/photos/" + p.Id })] }, token);
        index.Invalidate();
        details.Invalidate();
        pages.Invalidate();
        return saved;
    }

    // All changes below commit with the draft receipt in Store.
    private async Task<string> Publish(Draft draft, CancellationToken token)
    {
        var now = clock.GetUtcNow();
        var items = draft.Fields.Occurrences(catalog, now);
        var values = draft.Fields.Details();
        async Task<AdminDocument> Document(string key, string empty)
        {
            var row = await db.AdminDocuments.FindAsync([key], token) ??
                db.AdminDocuments.Add(new() { Id = key, Data = empty }).Entity;
            row.Version = Guid.NewGuid();
            return row;
        }

        var feed = await Document(FeedStore.ManualEvents, "[]");
        var saved = JsonSerializer.Deserialize<Listing[]>(feed.Data)!;
        var existing = saved.Concat((await listings.Upcoming(token)).Select(e => e.Item))
            .Select(Verification.Key).ToHashSet();
        if (items.Any(item => existing.Contains(Verification.Key(item))))
            throw new ArgumentException("This title, venue and start already exist. Open the existing event or correct the details.");
        feed.Data = JsonSerializer.Serialize(saved.Where(i => i.End > now - Verification.KeptFor).Concat(items));
        var row = await Document("catalogue", "{}");
        var catalogue = JsonSerializer.Deserialize<Catalogue>(row.Data)!;
        await Document(EventDetailStore.RevisionId, "{}");
        var images = draft.Photos.Select(p => p with { Src = "/api/admin/photos/" + p.Id }).ToArray();
        foreach (var item in items)
        {
            var entry = AdminEvent.From(item) with { Images = images, CoverId = draft.CoverId };
            catalogue.Edits[entry.Id] = entry;
            foreach (var (key, value) in values)
                db.EventDetails.Add(new() { EventId = entry.Id, Key = key, Value = value,
                    ChangedBy = directory.Me.Name, ChangedTicks = now.UtcTicks });
        }
        row.Data = JsonSerializer.Serialize(catalogue);
        var first = items[0];
        return "/e/" + EventAddress.Slug(first.Title, first.Venue, Verification.EventId(first));
    }
}
