using MediatR;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Net.Http.Headers;
using Oggio.Application.Areas;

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
