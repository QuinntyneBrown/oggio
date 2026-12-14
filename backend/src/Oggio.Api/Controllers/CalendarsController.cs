using MediatR;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Net.Http.Headers;
using Oggio.Application.Discovery;

namespace Oggio.Api.Controllers;

[ApiController]
[Route("toronto-v1.json")]
public sealed class CalendarsController(IMediator bus, TimeProvider clock) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Toronto(CancellationToken token)
    {
        var file = await bus.Send(new GetTorontoCalendar(), token);
        var remaining = file?.RecheckAt - clock.GetUtcNow();
        if (file == null || remaining == null || remaining.Value <= TimeSpan.Zero)
        {
            Response.Headers.CacheControl = "no-store";
            Response.Headers.RetryAfter = "20";
            return Problem(statusCode: 503, detail: "The city calendar is unavailable.");
        }
        // Only the approved, public file can be reused by a browser or shared cache.
        Response.GetTypedHeaders().CacheControl = new CacheControlHeaderValue { Public = true, MaxAge = remaining };
        return File(file.Bytes, "application/json", fileDownloadName: null, lastModified: null,
            entityTag: new EntityTagHeaderValue('"' + file.Tag + '"', isWeak: true));
    }
}
