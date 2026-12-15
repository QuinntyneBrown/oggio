using MediatR;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Net.Http.Headers;
using Oggio.Application.Discovery;

namespace Oggio.Api.Controllers;

[ApiController]
public sealed class CalendarsController(IMediator bus, TimeProvider clock) : ControllerBase
{
    [HttpGet("api/featured")]
    public async Task<ActionResult<FeaturedEvent>> Featured(CancellationToken token)
    {
        var calendar = await bus.Send(new GetPublishedCalendar(), token);
        return calendar?.FeaturedAt(clock.GetUtcNow()) is { } pick ? Ok(pick) : NoContent();
    }

    [HttpGet("toronto-v1.json")]
    public Task<IActionResult> Toronto(CancellationToken token) => Download(null, token);

    [HttpGet("calendars/{city}-v1.json")]
    public async Task<IActionResult> Library(string city, CancellationToken token)
    {
        var library = PublicLibrary.Approved.SingleOrDefault(item => item.Key == city);
        return library == null ? NotFound() : await Download(library, token);
    }

    private async Task<IActionResult> Download(PublicLibrary? library, CancellationToken token)
    {
        var file = await bus.Send(new GetPublishedCalendar(library), token);
        var remaining = file?.RecheckAt - clock.GetUtcNow();
        if (file == null || remaining == null || remaining.Value <= TimeSpan.Zero)
        {
            Response.Headers.CacheControl = "no-store";
            Response.Headers.RetryAfter = "20";
            return Problem(statusCode: 503, detail: "The public calendar is unavailable.");
        }
        // Only the approved, public file can be reused by a browser or shared cache.
        // A shared cache checks back within a minute, so a refresh reaches everyone without a purge.
        // Neither cache may serve the file after its deadline.
        var shared = TimeSpan.FromMinutes(1);
        Response.GetTypedHeaders().CacheControl = new CacheControlHeaderValue
        {
            Public = true, MaxAge = remaining, SharedMaxAge = remaining < shared ? remaining : shared, MustRevalidate = true
        };
        // The compression middleware leaves an already encoded response alone.
        Response.Headers.Vary = "Accept-Encoding";
        var gzip = Request.GetTypedHeaders().AcceptEncoding.Any(x => x.Value == "gzip" && x.Quality is not 0);
        if (gzip) Response.Headers.ContentEncoding = "gzip";
        return File(gzip ? file.Gzip : file.Bytes, "application/json", fileDownloadName: null, lastModified: null,
            entityTag: new EntityTagHeaderValue('"' + file.Tag + '"', isWeak: true));
    }
}
