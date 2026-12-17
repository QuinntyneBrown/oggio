using MediatR;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Net.Http.Headers;
using Oggio.Application.Recommendations;
using Oggio.Domain;

namespace Oggio.Api.Controllers;

/// <summary>Upcoming events like one event, for anyone (L2-344). A household gets its own (L2-322).</summary>
[ApiController, Route("api/events/{id}/recommendations")]
public sealed class EventRecommendationsController(IMediator bus) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Get(string id, [FromQuery] string? limit, CancellationToken token)
    {
        // One address has two kinds of answer, so a cache must never give one caller the other's (L2-323).
        Response.Headers.Vary = "Cookie";
        var household = BrowserSession.Current(HttpContext);
        if (household != null) Response.Headers.CacheControl = "private, no-store";
        if (EventAddress.Id(id) != id ||
            await bus.Send(new GetSimilarEvents(id, int.TryParse(limit, out var count) ? count : SimilarEvents.Most, household), token) is not { } answer)
            return NotFound();
        if (household != null) return File(answer.Bytes, "application/json");
        Response.GetTypedHeaders().CacheControl = new CacheControlHeaderValue { Public = true, MaxAge = SimilarEvents.AnswerFor };
        return File(answer.Bytes, "application/json", fileDownloadName: null, lastModified: null,
            entityTag: new EntityTagHeaderValue('"' + answer.Tag + '"', isWeak: true));
    }
}
