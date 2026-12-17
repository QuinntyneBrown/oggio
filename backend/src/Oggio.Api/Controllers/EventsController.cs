using Oggio.Infrastructure.Images;
using Microsoft.Extensions.Caching.Memory;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Net.Http.Headers;
using Oggio.Application.Areas;
using Oggio.Application.Events;
using Oggio.Domain;

namespace Oggio.Api.Controllers;

/// <summary>Every stored event by area, for anyone (L2-282). No household or account is read.</summary>
[ApiController, Route("api/events")]
public sealed class EventsController(IMediator bus) : ControllerBase
{
    [HttpGet("areas")]
    public async Task<IActionResult> Areas(CancellationToken token) => Send(await bus.Send(new GetAreas(), token));

    [HttpGet]
    public async Task<IActionResult> Find([FromQuery] string? area, CancellationToken token) =>
        await bus.Send(new GetAreaEvents(area ?? ""), token) is { } file ? Send(file) : NotFound();

    /// <summary>One event's public facts by its short ID (L2-293). The same for every caller (L2-301).</summary>
    [HttpGet("{id}")]
    public async Task<IActionResult> One(string id, CancellationToken token)
    {
        if (EventAddress.Id(id) != id || await bus.Send(new GetEventPage(id), token) is not { } page) return NotFound();
        Response.GetTypedHeaders().CacheControl = new CacheControlHeaderValue { Public = true, MaxAge = TimeSpan.FromMinutes(1) };
        return File(page.Bytes, "application/json", fileDownloadName: null, lastModified: null,
            entityTag: new EntityTagHeaderValue('"' + page.Tag + '"', isWeak: true));
    }

    /// <summary>A photo of this event that has alt text. Any other photo stays private to Oggio Admin.</summary>
    [HttpGet("{id}/photos/{photo:guid}")]
    public async Task<IActionResult> Photo(string id, Guid photo, [FromServices] EventPages pages, [FromServices] Application.IListings listings,
        [FromServices] AdminCatalogue catalogue, [FromServices] IConfiguration config, [FromServices] IMemoryCache cache,
        CancellationToken token, [FromQuery] int? w = null)
    {
        if (EventAddress.Id(id) != id || !AdminServices.Configured(config) || await pages.Event(id, listings, token) is not { } found)
            return NotFound();
        await catalogue.Load(token);
        if (!catalogue.Described(Verification.EventId(found.Event.Item)).Any(image => image.Id == photo.ToString("N")) ||
            await catalogue.Photo(photo, false, token) is not { } stored) return NotFound();
        // A photo never changes once uploaded. It can be withdrawn, so a shared cache keeps it for an hour only.
        Response.GetTypedHeaders().CacheControl = new CacheControlHeaderValue { Public = true, MaxAge = TimeSpan.FromHours(1) };
        if (w != CardPicture.Width) return File(stored.Bytes, stored.ContentType);
        var key = (nameof(CardPicture), photo);
        if (!cache.TryGetValue(key, out byte[]? small))
        {
            await PhotoEncoder.Decoder.WaitAsync(token);
            try
            {
                if (!cache.TryGetValue(key, out small))
                    cache.Set(key, small = CardPicture.Render(stored.Bytes), new MemoryCacheEntryOptions { SlidingExpiration = TimeSpan.FromMinutes(30) });
            }
            finally { PhotoEncoder.Decoder.Release(); }
        }
        return small == null ? File(stored.Bytes, stored.ContentType) : File(small, "image/jpeg");
    }

    // These are the only answers under /api that a browser or shared cache may keep (L2-284).
    private FileContentResult Send(EventFile file)
    {
        Response.GetTypedHeaders().CacheControl = new CacheControlHeaderValue { Public = true, MaxAge = TimeSpan.FromMinutes(1) };
        Response.Headers.Vary = "Accept-Encoding";
        var gzip = Request.GetTypedHeaders().AcceptEncoding.Any(x => x.Value == "gzip" && x.Quality is not 0);
        if (gzip) Response.Headers.ContentEncoding = "gzip";
        return File(gzip ? file.Gzip : file.Bytes, "application/json", fileDownloadName: null, lastModified: null,
            entityTag: new EntityTagHeaderValue('"' + file.Tag + '"', isWeak: true));
    }
}
